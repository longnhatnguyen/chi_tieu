using System.Collections.Generic;

namespace ChiTieu.Models;

public class DashboardVM
{
	public int Thang { get; set; }

	public int Nam { get; set; }

	public decimal TongThu { get; set; }

	public decimal TongChi { get; set; }

	public decimal SoDu => TongThu - TongChi;

	public List<(string Ten, string Mau, decimal Tien)> ChiTheoDanhMuc { get; set; } = new List<(string, string, decimal)>();

	public List<(int Ngay, decimal Thu, decimal Chi)> TheoNgay { get; set; } = new List<(int, decimal, decimal)>();

	public List<(ViTien Vi, decimal DaUng, decimal DaChi, decimal ConLai)> QuyUng { get; set; } = new List<(ViTien, decimal, decimal, decimal)>();

	public List<GiaoDich> GanDay { get; set; } = new List<GiaoDich>();
}
