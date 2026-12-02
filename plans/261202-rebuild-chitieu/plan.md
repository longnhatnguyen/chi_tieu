# Dựng lại Sổ chi tiêu theo site thật (chitieu.duckdns.org)

Nguồn đối chiếu: HTML đã lưu khi đăng nhập site thật (scratchpad/live/*.html). CSS site thật trùng 100% với `wwwroot/css/site.css` local, nên code local là bản đầu của chính dự án này.

| # | Phase | Nội dung | Trạng thái |
|---|---|---|---|
| 1 | Giao dịch | `/` danh sách + lọc (loại/danh mục/người/sắp xếp), tổng +/-; `/GiaoDich/Create`, `Edit/{id}`, `Save`, `Delete`; `ExportCsv` | Chờ duyệt |
| 2 | Thống kê | `/Home?thang=&nam=`: thẻ Thu/Chi/Số dư, chi theo danh mục (%), biểu đồ theo ngày (Chart.js 4.4.1), gần đây | Chờ duyệt |
| 3 | Cấu hình | `/DanhMuc` (Create/Edit/Delete, đếm GD), `/ThanhVien` + `/ViTien` (Save/Delete inline) | Chờ duyệt |
| 4 | Tài khoản | `/TaiKhoan`: thêm/xoá user, vai trò Quản trị, đếm thiết bị, thu hồi phiên (`ThuHoi/{id}`) — cần thêm cột vai trò cho `NguoiDung` | Chờ duyệt |
| 5 | Kiểm tra | Unit test cho từng controller, build 0 warning, review độc lập, so sánh giao diện với site thật | Chờ duyệt |

Mỗi phase: viết test → code → `dotnet test`. Markup/class/field name bám đúng HTML site thật.

## Rủi ro dữ liệu (quan trọng nhất)
App dùng `EnsureCreated`. Nếu DB thật trên server có schema khác bản dựng lại, deploy code mới đè lên sẽ lỗi hoặc thiếu cột. Cần file `.db` thật (hoặc dump schema `sqlite3 x.db .schema`) để khớp tên bảng/cột trước khi deploy. Không bao giờ deploy khi chưa backup DB.

## Nếu plan này sai, khả năng cao nhất ở đâu?
Ở nghiệp vụ không thấy được qua HTML: quy tắc validate, logic xoá danh mục đang có giao dịch, cách tính "thiết bị đang đăng nhập", format CSV. Sẽ đoán hợp lý và ghi rõ chỗ đoán để bạn kiểm tra.
