using System.Diagnostics;
using ChiTieu.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChiTieu.Controllers;

public class HomeController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index(int? thang, int? nam)
    {
        var t = thang ?? DateTime.Today.Month;
        var n = nam ?? DateTime.Today.Year;
        var tu = new DateTime(n, t, 1);
        var den = tu.AddMonths(1);
        var list = await db.GiaoDichs
            .Include(x => x.DanhMuc)
            .Include(x => x.ThanhVien)
            .Include(x => x.ViTien)
            .Include(x => x.ViTienDen)
            .Where(x => x.Ngay >= tu && x.Ngay < den)
            .ToListAsync();

        var vm = new DashboardVM
        {
            Thang = t,
            Nam = n,
            TongThu = list.Where(x => x.Loai == LoaiGiaoDich.Thu).Sum(x => x.SoTien),
            TongChi = list.Where(x => x.Loai == LoaiGiaoDich.Chi).Sum(x => x.SoTien),
            ChiTheoDanhMuc = list
                .Where(x => x.Loai == LoaiGiaoDich.Chi)
                .GroupBy(x => x.DanhMuc)
                .Select(g => (g.Key!.Ten, g.Key.Mau, Tien: g.Sum(x => x.SoTien)))
                .OrderByDescending(x => x.Tien)
                .ToList(),
            TheoNgay = Enumerable.Range(1, DateTime.DaysInMonth(n, t))
                .Select(d => (d,
                    list.Where(x => x.Ngay.Day == d && x.Loai == LoaiGiaoDich.Thu).Sum(x => x.SoTien),
                    list.Where(x => x.Ngay.Day == d && x.Loai == LoaiGiaoDich.Chi).Sum(x => x.SoTien)))
                .ToList(),
            GanDay = list
                .OrderByDescending(x => x.Ngay).ThenByDescending(x => x.Id)
                .Take(8)
                .ToList(),
            QuyUng = await SoDuVi.TinhQuyAsync(db, tu, den)
        };
        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [AllowAnonymous]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
