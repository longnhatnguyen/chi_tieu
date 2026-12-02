using ChiTieu.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChiTieu.Controllers;

/// <summary>
/// Quỹ tiết kiệm = ví có LaTietKiem. Gửi tiết kiệm = chuyển ví vào quỹ, rút = chuyển ra; không tính là thu/chi.
/// </summary>
public class TietKiemController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index(int? thang, int? nam)
    {
        var t = thang is >= 1 and <= 12 ? thang.Value : DateTime.Today.Month;
        var n = nam ?? DateTime.Today.Year;
        var tu = new DateTime(n, t, 1);
        var den = tu.AddMonths(1);

        var soDu = await SoDuVi.TinhAsync(db);
        var quy = soDu.Where(x => x.Vi.LaTietKiem).ToList();
        var ids = quy.Select(x => x.Vi.Id).ToList();

        var trongThang = await db.GiaoDichs
            .Include(x => x.DanhMuc).Include(x => x.ThanhVien).Include(x => x.ViTien).Include(x => x.ViTienDen)
            .Where(x => x.Ngay >= tu && x.Ngay < den
                        && ((x.ViTienDenId != null && ids.Contains(x.ViTienDenId.Value))
                            || (x.ViTienId != null && ids.Contains(x.ViTienId.Value))))
            .OrderByDescending(x => x.Ngay).ThenByDescending(x => x.Id)
            .ToListAsync();

        bool VaoQuy(GiaoDich x) => x.Loai == LoaiGiaoDich.Thu && ids.Contains(x.ViTienId ?? 0)
            || x.Loai == LoaiGiaoDich.Chuyen && ids.Contains(x.ViTienDenId ?? 0) && !ids.Contains(x.ViTienId ?? 0);
        bool RaQuy(GiaoDich x) => x.Loai == LoaiGiaoDich.Chi && ids.Contains(x.ViTienId ?? 0)
            || x.Loai == LoaiGiaoDich.Chuyen && ids.Contains(x.ViTienId ?? 0) && !ids.Contains(x.ViTienDenId ?? 0);

        ViewBag.Thang = t;
        ViewBag.Nam = n;
        ViewBag.Quy = quy;
        ViewBag.Gui = trongThang.Where(VaoQuy).Sum(x => x.SoTien);
        ViewBag.Rut = trongThang.Where(RaQuy).Sum(x => x.SoTien);
        ViewBag.ViNguon = await db.ViTiens.Where(x => !x.LaTietKiem).OrderBy(x => x.Id).Select(x => x.Id).FirstOrDefaultAsync();
        return View(trongThang);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ViTien vi)
    {
        if (!ModelState.IsValid)
        {
            TempData["Err"] = "Nhập tên quỹ (mục tiêu phải ≥ 0)";
            return RedirectToAction("Index");
        }
        if (vi.Id == 0)
        {
            db.ViTiens.Add(new ViTien { Ten = vi.Ten, MucTieu = vi.MucTieu, LaTietKiem = true });
        }
        else
        {
            var cu = await db.ViTiens.FirstOrDefaultAsync(x => x.Id == vi.Id && x.LaTietKiem);
            if (cu == null) return NotFound();
            cu.Ten = vi.Ten;
            cu.MucTieu = vi.MucTieu;
        }
        await db.SaveChangesAsync();
        TempData["Msg"] = "Đã lưu quỹ tiết kiệm";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        // Không xoá quỹ đang có giao dịch, tránh tiền "biến mất" khỏi số dư ví bên kia.
        if (await db.GiaoDichs.AnyAsync(x => x.ViTienId == id || x.ViTienDenId == id))
        {
            TempData["Err"] = "Quỹ đang có giao dịch, không thể xoá";
        }
        else
        {
            await db.ViTiens.Where(x => x.Id == id && x.LaTietKiem).ExecuteDeleteAsync();
            TempData["Msg"] = "Đã xoá quỹ";
        }
        return RedirectToAction("Index");
    }
}
