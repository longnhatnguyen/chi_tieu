namespace ChiTieu.Models;

/// <summary>Một thiết bị đã bật thông báo (Web Push subscription) của một tài khoản.</summary>
public class PushSub
{
    public int Id { get; set; }

    public int TaiKhoanId { get; set; }

    public string Endpoint { get; set; } = "";

    public string P256dh { get; set; } = "";

    public string Auth { get; set; } = "";

    public DateTime TaoLuc { get; set; } = DateTime.UtcNow;
}
