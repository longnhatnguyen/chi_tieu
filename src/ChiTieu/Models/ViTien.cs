using System.ComponentModel.DataAnnotations;

namespace ChiTieu.Models;

public class ViTien
{
	public int Id { get; set; }

	[Required(ErrorMessage = "Nhập tên")]
	[StringLength(100)]
	[Display(Name = "Tên ví")]
	public string Ten { get; set; } = "";

	/// <summary>Quỹ tiết kiệm (hiện ở tab Tiết kiệm, không tính là quỹ tạm ứng).</summary>
	public bool LaTietKiem { get; set; }

	[Display(Name = "Mục tiêu (K)")]
	[Range(0, 1000000000.0)]
	public decimal? MucTieu { get; set; }
}
