using ChiTieu.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChiTieu.Controllers;

/// <summary>Bảng thu, chi 12 tháng của một năm. Không tính chuyển ví (tạm ứng, tiết kiệm).</summary>
public class PhanTichController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index(int? nam)
    {
        var n = nam ?? DateTime.Today.Year;
        var dauNam = new DateTime(n, 1, 1);
        var trongNam = await db.GiaoDichs
            .Where(x => x.Ngay >= dauNam && x.Ngay < dauNam.AddYears(1) && x.Loai != LoaiGiaoDich.Chuyen)
            .Select(x => new { x.Ngay, x.Loai, x.SoTien })
            .ToListAsync();
        ViewBag.Nam = n;
        return View(Enumerable.Range(1, 12)
            .Select(m => (Thang: m,
                Thu: trongNam.Where(x => x.Ngay.Month == m && x.Loai == LoaiGiaoDich.Thu).Sum(x => x.SoTien),
                Chi: trongNam.Where(x => x.Ngay.Month == m && x.Loai == LoaiGiaoDich.Chi).Sum(x => x.SoTien)))
            .ToList());
    }
}
