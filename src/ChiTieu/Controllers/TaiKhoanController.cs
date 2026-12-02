using ChiTieu.Models;
using ChiTieu.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChiTieu.Controllers;

public class TaiKhoanController(AppDbContext db, TokenService tokens) : Controller
{
    private int UserId => int.Parse(User.FindFirst("sub")!.Value);

    public async Task<IActionResult> Index()
    {
        ViewBag.UserId = UserId;
        var now = DateTime.UtcNow;
        ViewBag.SoPhien = await db.RefreshTokens
            .Where(x => x.ThuHoiLuc == null && x.HetHan > now)
            .GroupBy(x => x.TaiKhoanId)
            .ToDictionaryAsync(g => g.Key, g => g.Count());
        return View(await db.TaiKhoans.OrderBy(x => x.Id).ToListAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TaoTaiKhoanVM vm)
    {
        if (!ModelState.IsValid)
        {
            TempData["Err"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction("Index");
        }
        var ten = vm.TenDangNhap.Trim().ToLowerInvariant();
        if (await db.TaiKhoans.AnyAsync(x => x.TenDangNhap == ten))
        {
            TempData["Err"] = "Tên đăng nhập đã tồn tại";
            return RedirectToAction("Index");
        }
        var u = new TaiKhoan
        {
            TenDangNhap = ten,
            HoTen = vm.HoTen?.Trim()
        };
        u.MatKhauHash = new PasswordHasher<TaiKhoan>().HashPassword(u, vm.MatKhau);
        db.TaiKhoans.Add(u);
        await db.SaveChangesAsync();
        TempData["Msg"] = "Đã tạo tài khoản " + ten;
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ThuHoi(int id)
    {
        await tokens.ThuHoiTatCaAsync(id);
        if (id == UserId)
        {
            await tokens.DangXuatAsync(HttpContext);
            return RedirectToAction("Login", "Account");
        }
        TempData["Msg"] = "Đã đăng xuất tài khoản khỏi mọi thiết bị (có hiệu lực trong tối đa 15 phút)";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (id == UserId)
        {
            TempData["Err"] = "Không thể xoá tài khoản đang đăng nhập";
            return RedirectToAction("Index");
        }
        await db.RefreshTokens.Where(x => x.TaiKhoanId == id).ExecuteDeleteAsync();
        await db.TaiKhoans.Where(x => x.Id == id).ExecuteDeleteAsync();
        TempData["Msg"] = "Đã xoá tài khoản";
        return RedirectToAction("Index");
    }
}
