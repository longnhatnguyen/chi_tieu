using System.ComponentModel.DataAnnotations;

namespace ChiTieu.Controllers;

public class DoiMatKhauVM
{
	[Required(ErrorMessage = "Nhập mật khẩu hiện tại")]
	[DataType(DataType.Password)]
	[Display(Name = "Mật khẩu hiện tại")]
	public string MatKhauCu { get; set; } = "";

	[Required(ErrorMessage = "Nhập mật khẩu mới")]
	[StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
	[DataType(DataType.Password)]
	[Display(Name = "Mật khẩu mới")]
	public string MatKhauMoi { get; set; } = "";

	[Compare("MatKhauMoi", ErrorMessage = "Mật khẩu nhập lại không khớp")]
	[DataType(DataType.Password)]
	[Display(Name = "Nhập lại mật khẩu mới")]
	public string NhapLai { get; set; } = "";
}
