using ChiTieu.Models;
using ChiTieu.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChiTieu.Controllers;

public class AccountController(AppDbContext db, TokenService tokens) : Controller
{
    private static readonly PasswordHasher<TaiKhoan> Hasher = new();

    private int UserId => int.Parse(User.FindFirst("sub")!.Value);

    [AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl)
    {
        if (!await db.TaiKhoans.AnyAsync())
        {
            return RedirectToAction("Setup");
        }
        if (User.Identity?.IsAuthenticated ?? false)
        {
            return LocalRedirect(SafeUrl(returnUrl));
        }
        return View(new LoginVM { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginVM vm)
    {
        if (!ModelState.IsValid)
        {
            return View(vm);
        }
        var ten = vm.TenDangNhap.Trim().ToLowerInvariant();
        var u = await db.TaiKhoans.FirstOrDefaultAsync(x => x.TenDangNhap == ten);
        if (u == null || Hasher.VerifyHashedPassword(u, u.MatKhauHash, vm.MatKhau) == PasswordVerificationResult.Failed)
        {
            await Task.Delay(700);
            ModelState.AddModelError("", "Sai tên đăng nhập hoặc mật khẩu");
            return View(vm);
        }
        await tokens.DangNhapAsync(HttpContext, u, vm.GhiNho);
        return LocalRedirect(SafeUrl(vm.ReturnUrl));
    }

    [AllowAnonymous]
    public async Task<IActionResult> Setup()
    {
        if (await db.TaiKhoans.AnyAsync())
        {
            return RedirectToAction("Login");
        }
        return View(new TaoTaiKhoanVM());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Setup(TaoTaiKhoanVM vm)
    {
        if (await db.TaiKhoans.AnyAsync())
        {
            return RedirectToAction("Login");
        }
        if (!ModelState.IsValid)
        {
            return View(vm);
        }
        var u = await TaoAsync(vm);
        await tokens.DangNhapAsync(HttpContext, u, ghiNho: true);
        return RedirectToAction("Index", "GiaoDich");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await tokens.DangXuatAsync(HttpContext);
        return RedirectToAction("Login");
    }

    public IActionResult DoiMatKhau() => View(new DoiMatKhauVM());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiMatKhau(DoiMatKhauVM vm)
    {
        if (!ModelState.IsValid)
        {
            return View(vm);
        }
        var u = await db.TaiKhoans.FindAsync(UserId);
        if (u == null)
        {
            return RedirectToAction("Login");
        }
        if (Hasher.VerifyHashedPassword(u, u.MatKhauHash, vm.MatKhauCu) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("MatKhauCu", "Mật khẩu hiện tại không đúng");
            return View(vm);
        }
        u.MatKhauHash = Hasher.HashPassword(u, vm.MatKhauMoi);
        await db.SaveChangesAsync();
        await tokens.ThuHoiTatCaAsync(u.Id);
        await tokens.DangNhapAsync(HttpContext, u, ghiNho: true);
        TempData["Msg"] = "Đã đổi mật khẩu. Các thiết bị khác đã bị đăng xuất.";
        return RedirectToAction("Index", "TaiKhoan");
    }

    internal async Task<TaiKhoan> TaoAsync(TaoTaiKhoanVM vm)
    {
        var u = new TaiKhoan
        {
            TenDangNhap = vm.TenDangNhap.Trim().ToLowerInvariant(),
            HoTen = vm.HoTen?.Trim()
        };
        u.MatKhauHash = Hasher.HashPassword(u, vm.MatKhau);
        db.TaiKhoans.Add(u);
        await db.SaveChangesAsync();
        return u;
    }

    private string SafeUrl(string? url)
        => string.IsNullOrEmpty(url) || !Url.IsLocalUrl(url) ? "/" : url;
}
