using Microsoft.EntityFrameworkCore;

namespace ChiTieu.Models;

public class AppDbContext : DbContext
{
	public DbSet<DanhMuc> DanhMucs => Set<DanhMuc>();

	public DbSet<GiaoDich> GiaoDichs => Set<GiaoDich>();

	public DbSet<ThanhVien> ThanhViens => Set<ThanhVien>();

	public DbSet<ViTien> ViTiens => Set<ViTien>();

	public DbSet<TaiKhoan> TaiKhoans => Set<TaiKhoan>();

	public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

	public DbSet<PushSub> PushSubs => Set<PushSub>();

	public AppDbContext(DbContextOptions<AppDbContext> options)
		: base(options)
	{
	}

	public void NangCapSchema()
	{
		Database.ExecuteSqlRaw("CREATE TABLE IF NOT EXISTS ThanhViens (Id INTEGER PRIMARY KEY AUTOINCREMENT, Ten TEXT NOT NULL);\nINSERT INTO ThanhViens (Id, Ten) SELECT 1, 'Nhật' WHERE NOT EXISTS (SELECT 1 FROM ThanhViens);\nINSERT INTO ThanhViens (Id, Ten) SELECT 2, 'Nhàn' WHERE (SELECT COUNT(*) FROM ThanhViens) = 1;");
		if (Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_table_info('GiaoDichs') WHERE name = 'ThanhVienId'").Single() <= 0)
		{
			Database.ExecuteSqlRaw("ALTER TABLE GiaoDichs ADD COLUMN ThanhVienId INTEGER NULL REFERENCES ThanhViens(Id) ON DELETE SET NULL;\nUPDATE GiaoDichs SET ThanhVienId = (Id % 2) + 1;");
		}
		Database.ExecuteSqlRaw("CREATE TABLE IF NOT EXISTS ViTiens (Id INTEGER PRIMARY KEY AUTOINCREMENT, Ten TEXT NOT NULL);\nINSERT INTO ViTiens (Id, Ten) SELECT 1, 'Ngân hàng' WHERE NOT EXISTS (SELECT 1 FROM ViTiens);\nINSERT INTO ViTiens (Id, Ten) SELECT 2, 'Tiền mặt' WHERE (SELECT COUNT(*) FROM ViTiens) = 1;");
		if (Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_table_info('GiaoDichs') WHERE name = 'ViTienId'").Single() == 0)
		{
			Database.ExecuteSqlRaw("ALTER TABLE GiaoDichs ADD COLUMN ViTienId INTEGER NULL REFERENCES ViTiens(Id) ON DELETE SET NULL;");
		}
		Database.ExecuteSqlRaw("CREATE TABLE IF NOT EXISTS TaiKhoans (Id INTEGER PRIMARY KEY AUTOINCREMENT, TenDangNhap TEXT NOT NULL,\n    MatKhauHash TEXT NOT NULL, HoTen TEXT NULL);\nCREATE UNIQUE INDEX IF NOT EXISTS IX_TaiKhoans_TenDangNhap ON TaiKhoans (TenDangNhap);\nCREATE TABLE IF NOT EXISTS RefreshTokens (Id INTEGER PRIMARY KEY AUTOINCREMENT,\n    TaiKhoanId INTEGER NOT NULL REFERENCES TaiKhoans(Id) ON DELETE CASCADE,\n    TokenHash TEXT NOT NULL, GhiNho INTEGER NOT NULL, TaoLuc TEXT NOT NULL, HetHan TEXT NOT NULL,\n    ThuHoiLuc TEXT NULL, UserAgent TEXT NULL);\nCREATE INDEX IF NOT EXISTS IX_RefreshTokens_TokenHash ON RefreshTokens (TokenHash);");
		// Chuyển tiền giữa các ví (tạm ứng quỹ): thêm cột ví nhận + danh mục hệ thống Loai = 2
		if (Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_table_info('GiaoDichs') WHERE name = 'ViTienDenId'").Single() == 0)
		{
			Database.ExecuteSqlRaw("ALTER TABLE GiaoDichs ADD COLUMN ViTienDenId INTEGER NULL REFERENCES ViTiens(Id) ON DELETE SET NULL;");
		}
		// Thông báo đẩy (Web Push)
		Database.ExecuteSqlRaw("CREATE TABLE IF NOT EXISTS PushSubs (Id INTEGER PRIMARY KEY AUTOINCREMENT, TaiKhoanId INTEGER NOT NULL REFERENCES TaiKhoans(Id) ON DELETE CASCADE, Endpoint TEXT NOT NULL, P256dh TEXT NOT NULL, Auth TEXT NOT NULL, TaoLuc TEXT NOT NULL);");
		Database.ExecuteSqlRaw("CREATE UNIQUE INDEX IF NOT EXISTS IX_PushSubs_Endpoint ON PushSubs (Endpoint);");
		// Quỹ tiết kiệm: đánh dấu ví + mục tiêu
		if (Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_table_info('ViTiens') WHERE name = 'LaTietKiem'").Single() == 0)
		{
			Database.ExecuteSqlRaw("ALTER TABLE ViTiens ADD COLUMN LaTietKiem INTEGER NOT NULL DEFAULT 0;");
		}
		if (Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_table_info('ViTiens') WHERE name = 'MucTieu'").Single() == 0)
		{
			Database.ExecuteSqlRaw("ALTER TABLE ViTiens ADD COLUMN MucTieu REAL NULL;");
		}
		Database.ExecuteSqlRaw("INSERT INTO DanhMucs (Ten, Loai, Mau) SELECT 'Chuyển ví', 2, '#6c757d' WHERE NOT EXISTS (SELECT 1 FROM DanhMucs WHERE Loai = 2);");
	}

	protected override void OnModelCreating(ModelBuilder b)
	{
		b.Entity<GiaoDich>().Property(x => x.SoTien).HasConversion<double>();
		b.Entity<ViTien>().Property(x => x.MucTieu).HasConversion<double?>();
		b.Entity<GiaoDich>().HasOne(x => x.DanhMuc).WithMany(x => x.GiaoDichs)
			.HasForeignKey(x => x.DanhMucId)
			.OnDelete(DeleteBehavior.Restrict);
		b.Entity<GiaoDich>().HasOne(x => x.ThanhVien).WithMany()
			.HasForeignKey(x => x.ThanhVienId)
			.OnDelete(DeleteBehavior.SetNull);
		b.Entity<TaiKhoan>().HasIndex(x => x.TenDangNhap).IsUnique();
		b.Entity<RefreshToken>().HasIndex(x => x.TokenHash);
		b.Entity<PushSub>().HasIndex(x => x.Endpoint).IsUnique();
		b.Entity<PushSub>().HasOne<TaiKhoan>().WithMany().HasForeignKey(x => x.TaiKhoanId).OnDelete(DeleteBehavior.Cascade);
		b.Entity<RefreshToken>().HasOne(x => x.TaiKhoan).WithMany()
			.HasForeignKey(x => x.TaiKhoanId)
			.OnDelete(DeleteBehavior.Cascade);
		b.Entity<GiaoDich>().HasOne(x => x.ViTienDen).WithMany()
			.HasForeignKey(x => x.ViTienDenId)
			.OnDelete(DeleteBehavior.SetNull);
		b.Entity<GiaoDich>().HasOne(x => x.ViTien).WithMany()
			.HasForeignKey(x => x.ViTienId)
			.OnDelete(DeleteBehavior.SetNull);
		b.Entity<DanhMuc>().HasData(new DanhMuc
		{
			Id = 1,
			Ten = "Ăn uống",
			Loai = LoaiGiaoDich.Chi,
			Mau = "#e74c3c"
		}, new DanhMuc
		{
			Id = 2,
			Ten = "Đi lại",
			Loai = LoaiGiaoDich.Chi,
			Mau = "#3498db"
		}, new DanhMuc
		{
			Id = 3,
			Ten = "Nhà cửa",
			Loai = LoaiGiaoDich.Chi,
			Mau = "#9b59b6"
		}, new DanhMuc
		{
			Id = 4,
			Ten = "Mua sắm",
			Loai = LoaiGiaoDich.Chi,
			Mau = "#f39c12"
		}, new DanhMuc
		{
			Id = 5,
			Ten = "Giải trí",
			Loai = LoaiGiaoDich.Chi,
			Mau = "#1abc9c"
		}, new DanhMuc
		{
			Id = 6,
			Ten = "Lương",
			Loai = LoaiGiaoDich.Thu,
			Mau = "#27ae60"
		}, new DanhMuc
		{
			Id = 7,
			Ten = "Thu khác",
			Loai = LoaiGiaoDich.Thu,
			Mau = "#2ecc71"
		});
	}
}
