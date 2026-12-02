using System.ComponentModel.DataAnnotations;

namespace ChiTieu.Models;

public class TaiKhoan
{
	public int Id { get; set; }

	[Required(ErrorMessage = "Nhập tên đăng nhập")]
	[StringLength(50)]
	[Display(Name = "Tên đăng nhập")]
	public string TenDangNhap { get; set; } = "";

	public string MatKhauHash { get; set; } = "";

	[StringLength(100)]
	[Display(Name = "Họ tên")]
	public string? HoTen { get; set; }
}
