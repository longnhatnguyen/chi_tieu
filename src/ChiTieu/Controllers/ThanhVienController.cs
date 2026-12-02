using ChiTieu.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChiTieu.Controllers;

public class ThanhVienController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var list = await db.ThanhViens.OrderBy(x => x.Id).ToListAsync();
        ViewBag.SoGD = await db.GiaoDichs
            .Where(x => x.ThanhVienId != null)
            .GroupBy(x => x.ThanhVienId!.Value)
            .ToDictionaryAsync(g => g.Key, g => g.Count());
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ThanhVien tv)
    {
        if (!ModelState.IsValid)
        {
            TempData["Err"] = "Nhập tên thành viên";
            return RedirectToAction("Index");
        }
        if (tv.Id == 0)
        {
            db.ThanhViens.Add(tv);
        }
        else
        {
            db.ThanhViens.Update(tv);
        }
        await db.SaveChangesAsync();
        TempData["Msg"] = "Đã lưu thành viên";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await db.GiaoDichs
            .Where(x => x.ThanhVienId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ThanhVienId, (int?)null));
        await db.ThanhViens.Where(x => x.Id == id).ExecuteDeleteAsync();
        TempData["Msg"] = "Đã xoá thành viên";
        return RedirectToAction("Index");
    }
}
