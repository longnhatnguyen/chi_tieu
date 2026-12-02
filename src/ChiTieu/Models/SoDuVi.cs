using Microsoft.EntityFrameworkCore;

namespace ChiTieu.Models;

public static class SoDuVi
{
    /// <summary>
    /// Số dư từng ví = thu vào - chi ra - chuyển đi + chuyển đến.
    /// Chỉ tính giao dịch có chọn ví, trong khoảng [tuNgay, denNgay) nếu có.
    /// </summary>
    public static async Task<List<(ViTien Vi, decimal SoDu)>> TinhAsync(AppDbContext db, DateTime? tuNgay = null, DateTime? denNgay = null)
    {
        var vis = await db.ViTiens.OrderBy(x => x.Id).ToListAsync();
        var q = db.GiaoDichs.Where(x => x.ViTienId != null || x.ViTienDenId != null);
        if (tuNgay.HasValue)
        {
            q = q.Where(x => x.Ngay >= tuNgay.Value);
        }
        if (denNgay.HasValue)
        {
            q = q.Where(x => x.Ngay < denNgay.Value);
        }
        var gds = await q.Select(x => new { x.Loai, x.ViTienId, x.ViTienDenId, x.SoTien }).ToListAsync();
        return vis.Select(v => (v,
                gds.Where(x => x.ViTienId == v.Id).Sum(x => x.Loai == LoaiGiaoDich.Thu ? x.SoTien : -x.SoTien)
                + gds.Where(x => x.ViTienDenId == v.Id && x.Loai == LoaiGiaoDich.Chuyen).Sum(x => x.SoTien)))
            .ToList();
    }

    /// <summary>
    /// Quỹ tạm ứng trong tháng: chỉ các ví được chuyển tiền đến trong [tuNgay, denNgay).
    /// Còn lại = đã ứng (chuyển đến) - đã chi - chuyển đi. Không tính khoản thu.
    /// </summary>
    public static async Task<List<(ViTien Vi, decimal DaUng, decimal DaChi, decimal ConLai)>> TinhQuyAsync(AppDbContext db, DateTime tuNgay, DateTime denNgay)
    {
        var gds = await db.GiaoDichs
            .Where(x => x.Ngay >= tuNgay && x.Ngay < denNgay && x.Loai != LoaiGiaoDich.Thu)
            .Select(x => new { x.Loai, x.ViTienId, x.ViTienDenId, x.SoTien })
            .ToListAsync();
        var idQuy = gds.Where(x => x.Loai == LoaiGiaoDich.Chuyen && x.ViTienDenId != null).Select(x => x.ViTienDenId!.Value).Distinct().ToList();
        var vis = await db.ViTiens.Where(x => idQuy.Contains(x.Id) && !x.LaTietKiem).OrderBy(x => x.Id).ToListAsync();
        return vis.Select(v =>
        {
            var daUng = gds.Where(x => x.Loai == LoaiGiaoDich.Chuyen && x.ViTienDenId == v.Id).Sum(x => x.SoTien);
            var daChi = gds.Where(x => x.Loai == LoaiGiaoDich.Chi && x.ViTienId == v.Id).Sum(x => x.SoTien);
            var chuyenDi = gds.Where(x => x.Loai == LoaiGiaoDich.Chuyen && x.ViTienId == v.Id).Sum(x => x.SoTien);
            return (v, daUng, daChi, daUng - daChi - chuyenDi);
        }).ToList();
    }
}
