using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ChiTieu.Models;

public class DanhMuc
{
	public int Id { get; set; }

	[Required(ErrorMessage = "Nhập tên danh mục")]
	[StringLength(100)]
	[Display(Name = "Tên danh mục")]
	public string Ten { get; set; } = "";

	[Display(Name = "Loại")]
	public LoaiGiaoDich Loai { get; set; }

	[Display(Name = "Màu")]
	[StringLength(20)]
	public string Mau { get; set; } = "#6c757d";

	public List<GiaoDich> GiaoDichs { get; set; } = new List<GiaoDich>();
}
