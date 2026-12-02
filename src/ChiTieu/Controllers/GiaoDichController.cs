using System.Text;
using ChiTieu.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ChiTieu.Controllers;

public class GiaoDichController(AppDbContext db, ChiTieu.Services.PushService push) : Controller
{
    private IQueryable<GiaoDich> Loc(DateTime? tu, DateTime? den, int? danhMucId, LoaiGiaoDich? loai, string? q, int? thanhVienId, int? viTienId = null, string? sapXep = null)
    {
        var query = db.GiaoDichs
            .Include(x => x.DanhMuc)
            .Include(x => x.ThanhVien)
            .Include(x => x.ViTien)
            .Include(x => x.ViTienDen)
            .AsQueryable();
        if (thanhVienId.HasValue)
        {
            query = query.Where(x => x.ThanhVienId == thanhVienId);
        }
        if (viTienId.HasValue)
        {
            query = query.Where(x => x.ViTienId == viTienId || x.ViTienDenId == viTienId);
        }
        if (tu.HasValue)
        {
            query = query.Where(x => x.Ngay >= tu.Value);
        }
        if (den.HasValue)
        {
            query = query.Where(x => x.Ngay <= den.Value);
        }
        if (danhMucId.HasValue)
        {
            query = query.Where(x => x.DanhMucId == danhMucId);
        }
        if (loai.HasValue)
        {
            query = query.Where(x => x.Loai == loai);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(x => x.GhiChu != null && x.GhiChu.Contains(q));
        }
        return sapXep switch
        {
            "nhieu" => query.OrderByDescending(x => x.SoTien).ThenByDescending(x => x.Ngay),
            "it" => query.OrderBy(x => x.SoTien).ThenByDescending(x => x.Ngay),
            "cu" => query.OrderBy(x => x.Ngay).ThenBy(x => x.Id),
            _ => query.OrderByDescending(x => x.Ngay).ThenByDescending(x => x.Id),
        };
    }

    public async Task<IActionResult> Index(DateTime? tu, DateTime? den, int? danhMucId, LoaiGiaoDich? loai, string? q, int? thanhVienId, int? viTienId = null, string? sapXep = null)
    {
        ViewBag.SapXep = sapXep;
        ViewBag.ThanhViens = new SelectList(await db.ThanhViens.OrderBy(x => x.Ten).ToListAsync(), "Id", "Ten", thanhVienId);
        ViewBag.ViTiens = new SelectList(await db.ViTiens.OrderBy(x => x.Ten).ToListAsync(), "Id", "Ten", viTienId);
        tu ??= new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        den ??= tu.Value.AddMonths(1).AddDays(-1);
        ViewBag.Tu = tu;
        ViewBag.Den = den;
        ViewBag.Loai = loai;
        ViewBag.Q = q;
        ViewBag.DanhMucs = new SelectList(await db.DanhMucs.OrderBy(x => x.Ten).ToListAsync(), "Id", "Ten", danhMucId);
        return View(await Loc(tu, den, danhMucId, loai, q, thanhVienId, viTienId, sapXep).ToListAsync());
    }

    public async Task<IActionResult> ExportCsv(DateTime? tu, DateTime? den, int? danhMucId, LoaiGiaoDich? loai, string? q, int? thanhVienId, int? viTienId = null, string? sapXep = null)
    {
        var data = await Loc(tu, den, danhMucId, loai, q, thanhVienId, viTienId, sapXep).ToListAsync();
        var sb = new StringBuilder("Ngay,Loai,DanhMuc,NguoiThuChi,SoTien(K),GhiChu\n");
        foreach (var x in data)
        {
            sb.AppendLine($"{x.Ngay:yyyy-MM-dd},{x.Loai},\"{x.DanhMuc?.Ten}\",\"{x.ThanhVien?.Ten}\",{x.SoTien:0.###}K,\"{x.GhiChu?.Replace("\"", "\"\"")}\"");
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"giaodich_{DateTime.Now:yyyyMMddHHmm}.csv");
    }

    private async Task NapDanhMuc(int? chon = null)
    {
        ViewBag.DanhMucs = await db.DanhMucs.OrderBy(x => x.Loai).ThenBy(x => x.Ten).ToListAsync();
        ViewBag.ThanhViens = await db.ThanhViens.OrderBy(x => x.Id).ToListAsync();
        ViewBag.ViTiens = await db.ViTiens.OrderBy(x => x.Id).ToListAsync();
        ViewBag.ChonDanhMuc = chon;
    }

    public async Task<IActionResult> Create(LoaiGiaoDich loai = LoaiGiaoDich.Chi, int? tuVi = null, int? denVi = null, string? ghiChu = null)
    {
        await NapDanhMuc();
        return View("Form", new GiaoDich { Loai = loai, ViTienId = tuVi, ViTienDenId = denVi, GhiChu = ghiChu });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var gd = await db.GiaoDichs.FindAsync(id);
        if (gd == null)
        {
            return NotFound();
        }
        await NapDanhMuc(gd.DanhMucId);
        return View("Form", gd);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(GiaoDich gd)
    {
        var dm = await db.DanhMucs.FindAsync(gd.DanhMucId);
        if (dm == null)
        {
            ModelState.AddModelError("DanhMucId", "Chọn danh mục");
        }
        else
        {
            gd.Loai = dm.Loai;
        }
        if (gd.Loai == LoaiGiaoDich.Chuyen)
        {
            if (gd.ViTienId == null) ModelState.AddModelError("ViTienId", "Chọn ví chuyển đi");
            if (gd.ViTienDenId == null) ModelState.AddModelError("ViTienDenId", "Chọn ví nhận");
            else if (gd.ViTienDenId == gd.ViTienId) ModelState.AddModelError("ViTienDenId", "Ví nhận phải khác ví chuyển đi");
        }
        else
        {
            gd.ViTienDenId = null;
        }
        if (!ModelState.IsValid)
        {
            await NapDanhMuc(gd.DanhMucId);
            return View("Form", gd);
        }
        var moi = gd.Id == 0;
        if (moi)
        {
            db.GiaoDichs.Add(gd);
        }
        else
        {
            db.GiaoDichs.Update(gd);
        }
        await db.SaveChangesAsync();
        if (moi)
        {
            await BaoNguoiKhacAsync(gd, dm!);
        }
        TempData["Msg"] = "Đã lưu giao dịch";
        return RedirectToAction("Index");
    }

    // Thông báo cho tài khoản còn lại: "Nhàn vừa thêm: -35K Ăn vặt · Coco matcha"
    private async Task BaoNguoiKhacAsync(GiaoDich gd, DanhMuc dm)
    {
        var sub = User.FindFirst("sub")?.Value;
        if (!int.TryParse(sub, out var uid)) return;
        var ai = User.FindFirst("hoten")?.Value ?? User.Identity?.Name ?? "Ai đó";
        string noiDung;
        if (gd.Loai == LoaiGiaoDich.Chuyen)
        {
            var ten = await db.ViTiens.Where(x => x.Id == gd.ViTienId || x.Id == gd.ViTienDenId).ToDictionaryAsync(x => x.Id, x => x.Ten);
            noiDung = $"⇄ {gd.SoTien.ToK()} {ten.GetValueOrDefault(gd.ViTienId ?? 0)} → {ten.GetValueOrDefault(gd.ViTienDenId ?? 0)}";
        }
        else
        {
            noiDung = $"{(gd.Loai == LoaiGiaoDich.Thu ? "+" : "-")}{gd.SoTien.ToK()} {dm.Ten}";
        }
        if (!string.IsNullOrWhiteSpace(gd.GhiChu)) noiDung += $" · {gd.GhiChu}";
        await push.GuiNguoiKhacAsync(uid, $"{ai} vừa thêm giao dịch", noiDung, $"/GiaoDich/Edit/{gd.Id}");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var gd = await db.GiaoDichs.FindAsync(id);
        if (gd != null)
        {
            db.GiaoDichs.Remove(gd);
            await db.SaveChangesAsync();
            TempData["Msg"] = "Đã xoá";
        }
        return RedirectToAction("Index");
    }
}
