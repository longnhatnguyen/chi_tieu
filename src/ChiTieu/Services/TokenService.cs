using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ChiTieu.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ChiTieu.Services;

public class TokenService(AppDbContext db, AuthKey authKey)
{
    public const string AtCookie = "ct_at";
    public const string RtCookie = "ct_rt";
    public const string Issuer = "ChiTieu";

    public static readonly TimeSpan AccessLife = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan RefreshLife = TimeSpan.FromDays(30);

    /// <summary>A rotated refresh token stays usable this long (parallel requests racing a refresh).</summary>
    private static readonly TimeSpan Grace = TimeSpan.FromSeconds(60);

    /// <summary>Revocation timestamp placed before the grace window so the token is rejected immediately.</summary>
    private static DateTime ThuHoiNgay => DateTime.UtcNow - Grace - TimeSpan.FromMinutes(1);

    public static TokenValidationParameters ValidationParams(SymmetricSecurityKey key) => new()
    {
        ValidateIssuer = true,
        ValidIssuer = Issuer,
        ValidateAudience = true,
        ValidAudience = Issuer,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = key,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = "name"
    };

    public string CreateAccessToken(TaiKhoan u)
    {
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Issuer,
            Expires = DateTime.UtcNow.Add(AccessLife),
            SigningCredentials = new SigningCredentials(authKey.Key, SecurityAlgorithms.HmacSha256),
            Subject = new ClaimsIdentity(new[]
            {
                new Claim("sub", u.Id.ToString()),
                new Claim("name", u.TenDangNhap),
                new Claim("hoten", u.HoTen ?? u.TenDangNhap),
                new Claim("jti", Guid.NewGuid().ToString("N"))
            })
        });
    }

    /// <summary>True when the access token exists and is valid for at least 30 more seconds (signature not checked).</summary>
    public static bool AccessConHan(string? at)
    {
        if (string.IsNullOrEmpty(at))
        {
            return false;
        }
        try
        {
            return new JsonWebTokenHandler().ReadJsonWebToken(at).ValidTo > DateTime.UtcNow.AddSeconds(30);
        }
        catch
        {
            return false;
        }
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public async Task DangNhapAsync(HttpContext ctx, TaiKhoan u, bool ghiNho)
    {
        var now = DateTime.UtcNow;
        // Housekeeping: drop this user's expired tokens and ones revoked more than a day ago.
        await db.RefreshTokens
            .Where(x => x.TaiKhoanId == u.Id && (x.HetHan < now || x.ThuHoiLuc < now.AddDays(-1)))
            .ExecuteDeleteAsync();
        var rt = await TaoRefreshAsync(ctx, u.Id, ghiNho);
        GhiCookie(ctx, CreateAccessToken(u), rt, ghiNho);
    }

    private async Task<string> TaoRefreshAsync(HttpContext ctx, int userId, bool ghiNho)
    {
        var token = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        var ua = ctx.Request.Headers.UserAgent.ToString();
        db.RefreshTokens.Add(new RefreshToken
        {
            TaiKhoanId = userId,
            TokenHash = Hash(token),
            GhiNho = ghiNho,
            TaoLuc = DateTime.UtcNow,
            HetHan = DateTime.UtcNow.Add(RefreshLife),
            UserAgent = string.IsNullOrEmpty(ua) ? null : ua[..Math.Min(ua.Length, 300)]
        });
        await db.SaveChangesAsync();
        return token;
    }

    public async Task<string?> LamMoiAsync(HttpContext ctx, string refreshToken)
    {
        var now = DateTime.UtcNow;
        var hash = Hash(refreshToken);
        var cu = await db.RefreshTokens
            .Include(x => x.TaiKhoan)
            .FirstOrDefaultAsync(x => x.TokenHash == hash);
        if (cu?.TaiKhoan == null || cu.HetHan < now || (cu.ThuHoiLuc.HasValue && cu.ThuHoiLuc < now - Grace))
        {
            XoaCookie(ctx);
            return null;
        }
        // Rotate: mark the old token revoked (persisted by the SaveChanges inside TaoRefreshAsync).
        cu.ThuHoiLuc ??= now;
        var moi = await TaoRefreshAsync(ctx, cu.TaiKhoanId, cu.GhiNho);
        var at = CreateAccessToken(cu.TaiKhoan);
        GhiCookie(ctx, at, moi, cu.GhiNho);
        return at;
    }

    public async Task DangXuatAsync(HttpContext ctx)
    {
        var rt = ctx.Request.Cookies[RtCookie];
        if (rt != null)
        {
            var hash = Hash(rt);
            await db.RefreshTokens
                .Where(x => x.TokenHash == hash)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.ThuHoiLuc, ThuHoiNgay));
        }
        XoaCookie(ctx);
    }

    public Task ThuHoiTatCaAsync(int userId)
    {
        return db.RefreshTokens
            .Where(x => x.TaiKhoanId == userId && x.ThuHoiLuc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ThuHoiLuc, ThuHoiNgay));
    }

    private static CookieOptions Opt(HttpContext ctx, DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = ctx.Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        Path = "/",
        Expires = expires,
        IsEssential = true
    };

    private static void GhiCookie(HttpContext ctx, string at, string rt, bool ghiNho)
    {
        DateTimeOffset? exp = ghiNho ? DateTimeOffset.UtcNow.Add(RefreshLife) : null;
        ctx.Response.Cookies.Append(AtCookie, at, Opt(ctx, exp));
        ctx.Response.Cookies.Append(RtCookie, rt, Opt(ctx, exp));
    }

    private static void XoaCookie(HttpContext ctx)
    {
        ctx.Response.Cookies.Delete(AtCookie, Opt(ctx, null));
        ctx.Response.Cookies.Delete(RtCookie, Opt(ctx, null));
    }
}
