using ChiTieu.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChiTieu.Controllers;

public class DanhMucController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var list = await db.DanhMucs
            .Where(x => x.Loai != LoaiGiaoDich.Chuyen)
            .OrderBy(x => x.Loai).ThenBy(x => x.Ten)
            .Select(x => new { DanhMuc = x, SoGD = x.GiaoDichs.Count })
            .ToListAsync();
        ViewBag.SoGD = list.ToDictionary(x => x.DanhMuc.Id, x => x.SoGD);
        return View(list.Select(x => x.DanhMuc).ToList());
    }

    public IActionResult Create() => View("Form", new DanhMuc());

    public async Task<IActionResult> Edit(int id)
    {
        var dm = await db.DanhMucs.FindAsync(id);
        if (dm == null || dm.Loai == LoaiGiaoDich.Chuyen)
        {
            return NotFound();
        }
        return View("Form", dm);
    }

    // Danh mục hệ thống "Chuyển ví" (Loai = Chuyen) không được sửa/xoá, và không danh mục nào được đổi thành Chuyen.
    private Task<bool> LaDanhMucHeThong(int id) =>
        db.DanhMucs.AnyAsync(x => x.Id == id && x.Loai == LoaiGiaoDich.Chuyen);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(DanhMuc dm)
    {
        ModelState.Remove("GiaoDichs");
        if (dm.Loai != LoaiGiaoDich.Chi && dm.Loai != LoaiGiaoDich.Thu)
        {
            ModelState.AddModelError("Loai", "Loại không hợp lệ");
        }
        if (dm.Id != 0 && await LaDanhMucHeThong(dm.Id))
        {
            return NotFound();
        }
        if (!ModelState.IsValid)
        {
            return View("Form", dm);
        }
        if (dm.Id == 0)
        {
            db.DanhMucs.Add(dm);
        }
        else
        {
            db.DanhMucs.Update(dm);
            // Keep the transaction type in sync with the category type.
            await db.GiaoDichs
                .Where(x => x.DanhMucId == dm.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Loai, dm.Loai));
        }
        await db.SaveChangesAsync();
        TempData["Msg"] = "Đã lưu danh mục";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (await LaDanhMucHeThong(id))
        {
            TempData["Err"] = "Không thể xoá danh mục hệ thống";
        }
        else if (await db.GiaoDichs.AnyAsync(x => x.DanhMucId == id))
        {
            TempData["Err"] = "Danh mục đang có giao dịch, không thể xoá";
        }
        else
        {
            var dm = await db.DanhMucs.FindAsync(id);
            if (dm != null)
            {
                db.DanhMucs.Remove(dm);
                await db.SaveChangesAsync();
                TempData["Msg"] = "Đã xoá";
            }
        }
        return RedirectToAction("Index");
    }
}
