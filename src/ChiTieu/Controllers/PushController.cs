using ChiTieu.Models;
using ChiTieu.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChiTieu.Controllers;

public record PushSubDto(string Endpoint, string P256dh, string Auth);

/// <summary>Đăng ký / huỷ thông báo đẩy cho thiết bị hiện tại (gọi bằng fetch từ trang Tài khoản).</summary>
public class PushController(AppDbContext db, VapidKeys keys, PushService push) : Controller
{
    private int UserId => int.Parse(User.FindFirst("sub")!.Value);

    [HttpGet]
    public IActionResult PublicKey() => Content(keys.PublicKey);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Subscribe([FromBody] PushSubDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Endpoint) || !dto.Endpoint.StartsWith("https://")
            || string.IsNullOrWhiteSpace(dto.P256dh) || string.IsNullOrWhiteSpace(dto.Auth))
        {
            return BadRequest();
        }
        var cu = await db.PushSubs.FirstOrDefaultAsync(x => x.Endpoint == dto.Endpoint);
        if (cu == null)
        {
            db.PushSubs.Add(new PushSub { TaiKhoanId = UserId, Endpoint = dto.Endpoint, P256dh = dto.P256dh, Auth = dto.Auth });
        }
        else
        {
            cu.TaiKhoanId = UserId;
            cu.P256dh = dto.P256dh;
            cu.Auth = dto.Auth;
        }
        await db.SaveChangesAsync();
        return Ok();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unsubscribe([FromBody] PushSubDto dto)
    {
        await db.PushSubs.Where(x => x.Endpoint == dto.Endpoint && x.TaiKhoanId == UserId).ExecuteDeleteAsync();
        return Ok();
    }

    /// <summary>Gửi thử tới chính các thiết bị của mình.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Test()
    {
        var cuaMinh = await db.PushSubs.CountAsync(x => x.TaiKhoanId == UserId);
        if (cuaMinh == 0) return BadRequest("Thiết bị chưa bật thông báo");
        await push.GuiChoAsync(UserId, "Sổ chi tiêu", "Thông báo đã hoạt động 🎉", "/");
        return Ok();
    }
}
