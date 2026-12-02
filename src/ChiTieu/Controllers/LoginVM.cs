using System.ComponentModel.DataAnnotations;

namespace ChiTieu.Controllers;

public class LoginVM
{
	[Required(ErrorMessage = "Nhập tên đăng nhập")]
	[Display(Name = "Tên đăng nhập")]
	public string TenDangNhap { get; set; } = "";

	[Required(ErrorMessage = "Nhập mật khẩu")]
	[DataType(DataType.Password)]
	[Display(Name = "Mật khẩu")]
	public string MatKhau { get; set; } = "";

	[Display(Name = "Ghi nhớ đăng nhập (30 ngày)")]
	public bool GhiNho { get; set; } = true;

	public string? ReturnUrl { get; set; }
}
