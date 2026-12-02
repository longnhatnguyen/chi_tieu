using System.ComponentModel.DataAnnotations;

namespace ChiTieu.Models;

public class ThanhVien
{
	public int Id { get; set; }

	[Required(ErrorMessage = "Nhập tên")]
	[StringLength(100)]
	[Display(Name = "Tên")]
	public string Ten { get; set; } = "";
}
