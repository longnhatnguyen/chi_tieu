using System.Net;
using System.Text.Json;
using ChiTieu.Models;
using Microsoft.EntityFrameworkCore;
using WebPush;

namespace ChiTieu.Services;

/// <summary>Khoá VAPID (sinh 1 lần, lưu trong DataDir như jwt.key).</summary>
public class VapidKeys
{
    public string PublicKey { get; }
    public string PrivateKey { get; }

    public VapidKeys(string dataDir)
    {
        var path = Path.Combine(dataDir, "vapid.json");
        if (File.Exists(path))
        {
            var d = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path))!;
            PublicKey = d["publicKey"];
            PrivateKey = d["privateKey"];
        }
        else
        {
            var k = VapidHelper.GenerateVapidKeys();
            PublicKey = k.PublicKey;
            PrivateKey = k.PrivateKey;
            Directory.CreateDirectory(dataDir);
            File.WriteAllText(path, JsonSerializer.Serialize(new Dictionary<string, string> { ["publicKey"] = PublicKey, ["privateKey"] = PrivateKey }));
        }
    }
}

public class PushService(AppDbContext db, VapidKeys keys, ILogger<PushService> log, IHttpContextAccessor http, IConfiguration cfg)
{
    private static readonly WebPushClient Client = new();

    /// <summary>Gửi tới mọi thiết bị của các tài khoản KHÁC <paramref name="truTaiKhoanId"/>. Không bao giờ ném lỗi.</summary>
    public Task GuiNguoiKhacAsync(int truTaiKhoanId, string tieuDe, string noiDung, string url) =>
        GuiAsync(db.PushSubs.Where(x => x.TaiKhoanId != truTaiKhoanId), tieuDe, noiDung, url);

    /// <summary>Gửi tới các thiết bị của chính tài khoản (dùng cho "Gửi thử").</summary>
    public Task GuiChoAsync(int taiKhoanId, string tieuDe, string noiDung, string url) =>
        GuiAsync(db.PushSubs.Where(x => x.TaiKhoanId == taiKhoanId), tieuDe, noiDung, url);

    private async Task GuiAsync(IQueryable<PushSub> q, string tieuDe, string noiDung, string url)
    {
        try
        {
            var subs = await q.ToListAsync();
            if (subs.Count == 0) return;
            var payload = JsonSerializer.Serialize(new { title = tieuDe, body = noiDung, url });
            // Apple (web.push.apple.com) từ chối subject không hợp lệ (vd mailto:...@x.local) => dùng URL thật của site.
            var req = http.HttpContext?.Request;
            var subject = cfg["VapidSubject"] ?? (req != null ? $"https://{req.Host}" : "mailto:noreply@example.com");
            var vapid = new VapidDetails(subject, keys.PublicKey, keys.PrivateKey);
            var hong = new List<PushSub>();
            await Task.WhenAll(subs.Select(async s =>
            {
                try
                {
                    await Client.SendNotificationAsync(new PushSubscription(s.Endpoint, s.P256dh, s.Auth), payload, vapid);
                }
                catch (WebPushException ex) when (ex.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
                {
                    lock (hong) hong.Add(s); // thiết bị đã gỡ app/tắt quyền
                }
                catch (Exception ex)
                {
                    log.LogWarning(ex, "Gửi push thất bại tới sub {Id} ({Host})", s.Id, new Uri(s.Endpoint).Host);
                }
            }));
            if (hong.Count > 0)
            {
                db.PushSubs.RemoveRange(hong);
                await db.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Gửi push thất bại");
        }
    }
}
