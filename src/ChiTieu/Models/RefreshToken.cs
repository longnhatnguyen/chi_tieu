using System;

namespace ChiTieu.Models;

public class RefreshToken
{
	public int Id { get; set; }

	public int TaiKhoanId { get; set; }

	public TaiKhoan? TaiKhoan { get; set; }

	public string TokenHash { get; set; } = "";

	public bool GhiNho { get; set; }

	public DateTime TaoLuc { get; set; }

	public DateTime HetHan { get; set; }

	public DateTime? ThuHoiLuc { get; set; }

	public string? UserAgent { get; set; }
}
