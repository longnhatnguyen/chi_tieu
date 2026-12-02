using System.Globalization;
using ChiTieu.Models;
using ChiTieu.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var vi = new CultureInfo("vi-VN");
CultureInfo.DefaultThreadCurrentCulture = vi;
CultureInfo.DefaultThreadCurrentUICulture = vi;

var builder = WebApplication.CreateBuilder(args);

var dataDir = builder.Configuration["DataDir"] ?? builder.Environment.ContentRootPath;
var authKey = new AuthKey(dataDir);

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=chitieu.db"));
builder.Services.AddSingleton(authKey);
builder.Services.AddScoped<TokenService>();
builder.Services.AddSingleton(new VapidKeys(dataDir));
builder.Services.AddScoped<PushService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(dataDir, "keys")))
    .SetApplicationName("ChiTieu");

builder.Services.AddAuthentication("Bearer").AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = TokenService.ValidationParams(authKey.Key);
    o.Events = new()
    {
        OnMessageReceived = ctx =>
        {
            ctx.Token = ctx.HttpContext.Items[TokenService.AtCookie] as string
                ?? ctx.Request.Cookies[TokenService.AtCookie];
            return Task.CompletedTask;
        },
        OnChallenge = ctx =>
        {
            ctx.HandleResponse();
            var returnUrl = ctx.Request.PathBase + ctx.Request.Path + ctx.Request.QueryString;
            ctx.Response.Redirect("/Account/Login?returnUrl=" + Uri.EscapeDataString(returnUrl));
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization(o =>
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownNetworks.Clear();
    o.KnownProxies.Clear();
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    db.NangCapSchema();
    if (!db.TaiKhoans.Any())
    {
        var admin = new TaiKhoan { TenDangNhap = "admin", HoTen = "Quản trị" };
        // Chỉ chạy khi DB chưa có tài khoản nào. Mật khẩu lấy từ cấu hình/biến môi trường AdminPassword;
        // không có thì sinh ngẫu nhiên và in ra log (không để mật khẩu trong source).
        var matKhau = builder.Configuration["AdminPassword"];
        if (string.IsNullOrWhiteSpace(matKhau))
        {
            matKhau = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(12));
            app.Logger.LogWarning("Tạo tài khoản admin với mật khẩu ngẫu nhiên: {MatKhau} (đổi ngay sau khi đăng nhập)", matKhau);
        }
        admin.MatKhauHash = new PasswordHasher<TaiKhoan>().HashPassword(admin, matKhau);
        db.TaiKhoans.Add(admin);
        db.SaveChanges();
    }
}

app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseStaticFiles();

// Silently refresh the access token from the refresh-token cookie when it is missing or about to expire.
app.Use(async (ctx, next) =>
{
    if (!TokenService.AccessConHan(ctx.Request.Cookies[TokenService.AtCookie]))
    {
        var rt = ctx.Request.Cookies[TokenService.RtCookie];
        if (!string.IsNullOrEmpty(rt))
        {
            var svc = ctx.RequestServices.GetRequiredService<TokenService>();
            var at = await svc.LamMoiAsync(ctx, rt);
            if (at != null)
            {
                ctx.Items[TokenService.AtCookie] = at;
            }
        }
    }
    await next();
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=GiaoDich}/{action=Index}/{id?}");
app.Run();
