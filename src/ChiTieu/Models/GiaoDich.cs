using System;
using System.ComponentModel.DataAnnotations;

namespace ChiTieu.Models;

public class GiaoDich
{
	public int Id { get; set; }

	[Display(Name = "Ngày")]
	[DataType(DataType.Date)]
	public DateTime Ngay { get; set; } = DateTime.Today;

	[Required]
	[Range(0.001, 1000000000.0, ErrorMessage = "Số tiền phải > 0")]
	[Display(Name = "Số tiền (K)")]
	public decimal SoTien { get; set; }

	[Display(Name = "Loại")]
	public LoaiGiaoDich Loai { get; set; }

	[Display(Name = "Danh mục")]
	[Range(1, int.MaxValue, ErrorMessage = "Chọn danh mục")]
	public int DanhMucId { get; set; }

	public DanhMuc? DanhMuc { get; set; }

	[Display(Name = "Ghi chú")]
	[StringLength(500)]
	public string? GhiChu { get; set; }

	[Display(Name = "Người thu/chi")]
	public int? ThanhVienId { get; set; }

	public ThanhVien? ThanhVien { get; set; }

	[Display(Name = "Ví tiền")]
	public int? ViTienId { get; set; }

	public ViTien? ViTien { get; set; }

	[Display(Name = "Đến ví")]
	public int? ViTienDenId { get; set; }

	public ViTien? ViTienDen { get; set; }
}
