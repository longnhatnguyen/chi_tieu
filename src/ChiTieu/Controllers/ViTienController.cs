using ChiTieu.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChiTieu.Controllers;

public class ViTienController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var list = await db.ViTiens.OrderBy(x => x.Id).ToListAsync();
        ViewBag.SoGD = await db.GiaoDichs
            .Where(x => x.ViTienId != null)
            .GroupBy(x => x.ViTienId!.Value)
            .ToDictionaryAsync(g => g.Key, g => g.Count());
        // cộng cả giao dịch chuyển đến (ví quỹ chỉ nhận tiền vẫn hiện số GD)
        foreach (var (k, n) in await db.GiaoDichs.Where(x => x.ViTienDenId != null)
                     .GroupBy(x => x.ViTienDenId!.Value).ToDictionaryAsync(g => g.Key, g => g.Count()))
        {
            ViewBag.SoGD[k] = ((Dictionary<int, int>)ViewBag.SoGD).GetValueOrDefault(k) + n;
        }
        ViewBag.SoDu = (await SoDuVi.TinhAsync(db)).ToDictionary(x => x.Vi.Id, x => x.SoDu);
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ViTien tv)
    {
        if (!ModelState.IsValid)
        {
            TempData["Err"] = "Nhập tên ví tiền";
            return RedirectToAction("Index");
        }
        if (tv.Id == 0)
        {
            db.ViTiens.Add(tv);
        }
        else
        {
            var cu = await db.ViTiens.FindAsync(tv.Id);
            if (cu == null) return NotFound();
            cu.Ten = tv.Ten;
        }
        await db.SaveChangesAsync();
        TempData["Msg"] = "Đã lưu ví tiền";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await db.GiaoDichs
            .Where(x => x.ViTienId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ViTienId, (int?)null));
        await db.GiaoDichs
            .Where(x => x.ViTienDenId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ViTienDenId, (int?)null));
        await db.ViTiens.Where(x => x.Id == id).ExecuteDeleteAsync();
        TempData["Msg"] = "Đã xoá ví tiền";
        return RedirectToAction("Index");
    }
}
