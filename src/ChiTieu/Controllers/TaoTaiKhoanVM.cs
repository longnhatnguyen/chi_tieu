using System.ComponentModel.DataAnnotations;

namespace ChiTieu.Controllers;

public class TaoTaiKhoanVM
{
	[Required(ErrorMessage = "Nhập tên đăng nhập")]
	[StringLength(50)]
	[RegularExpression("^[a-zA-Z0-9_.-]+$", ErrorMessage = "Chỉ dùng chữ không dấu, số, . _ -")]
	[Display(Name = "Tên đăng nhập")]
	public string TenDangNhap { get; set; } = "";

	[StringLength(100)]
	[Display(Name = "Họ tên")]
	public string? HoTen { get; set; }

	[Required(ErrorMessage = "Nhập mật khẩu")]
	[StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
	[DataType(DataType.Password)]
	[Display(Name = "Mật khẩu")]
	public string MatKhau { get; set; } = "";

	[Compare("MatKhau", ErrorMessage = "Mật khẩu nhập lại không khớp")]
	[DataType(DataType.Password)]
	[Display(Name = "Nhập lại mật khẩu")]
	public string NhapLai { get; set; } = "";
}
