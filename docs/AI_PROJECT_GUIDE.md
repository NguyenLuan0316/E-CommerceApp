# AI Project Guide

## Mục tiêu và bất biến nghiệp vụ

Ứng dụng Avalonia chạy local để nhập báo cáo hiệu quả sản phẩm Shopee, quản lý tập sản phẩm được tính, tổng hợp KPI và so sánh ngày. Nguồn KPI chỉ là sheet có đủ header bắt buộc; ưu tiên `Sản Phẩm Hiệu Quả Tốt`. Chỉ dòng có `Mã phân loại hàng` rỗng hoặc `-` là dòng canonical. Không cộng các sheet khác, không cộng dòng phân loại và không đổi dữ liệu thiếu thành 0.

Mọi cột Excel của mọi sheet phải được giữ trong `RawImportRow.RawColumnsJson`. Mã sản phẩm/SKU là chuỗi. Tiền là `decimal`, lượt là `long?`, phần trăm chỉ dùng để validation/preview; KPI tỷ lệ luôn được tính lại từ tổng tử số và mẫu số.

Một lần bấm `Xử lý dữ liệu` là một calculation batch bất biến. Batch lưu summary và detail của đúng tập sản phẩm được chọn tại thời điểm xử lý; thay đổi `Product.IsIncludedInCalculation`, tên hoặc trạng thái archive sau này không được làm đổi lịch sử. Tổng quan mặc định dùng batch thành công mới nhất và Lịch sử phải trả đúng cùng KPI/detail của batch được chọn.

## Kiến trúc

- `Domain`: entity và phép tính thuần, không phụ thuộc EF/UI.
- `Application`: DTO, contract và formatting hiển thị.
- `Infrastructure`: ClosedXML, EF Core SQLite, transaction, query và storage path.
- `Desktop`: Avalonia XAML + CommunityToolkit.Mvvm + DI/Hosting.

Không thêm HTTP server, MediatR/CQRS, EF InMemory provider, Native AOT hay trimming. Package version chỉ khai báo trong `Directory.Packages.props`.

## Dữ liệu và an toàn import

Chỉ nhận `.xlsx`, kiểm tra dung lượng/số dòng, hash SHA-256, đọc bất đồng bộ và hỗ trợ cancellation. Hash phục vụ nhận diện/truy vết, không được dùng để chặn thao tác tại màn `Nhập và xử lý dữ liệu`. Mọi lần xử lý phải tạo batch/raw/snapshot/summary/detail mới. `ImportProcessor` luôn dùng transaction; batch cũ cùng kỳ chuyển `Replaced` nhưng dữ liệu của nó không bị xóa. Unique index bảo vệ mã sản phẩm trong shop và snapshot/detail theo batch/sản phẩm.

Phân biệt hai nghiệp vụ: xử lý báo cáo luôn cho phép cùng file/cùng kỳ; nhập danh mục sản phẩm vẫn upsert theo mã và không tạo sản phẩm trùng. Màn xử lý phải hiển thị tiến trình/kết quả tại chỗ. Bảng sản phẩm phải có thao tác chọn tất cả ngay trong header cột dùng tính toán và chỉ tác động danh sách đang hiển thị.

Mọi màn hình phải co giãn theo chiều rộng, không đặt `MaxWidth` làm bỏ phí viewport, và phải cuộn dọc tới mọi nút thao tác. Chỉ DataGrid được cuộn ngang khi cần. Bảng nghiệp vụ chỉ hiển thị trường tính KPI; raw JSON thuộc khu vực kỹ thuật riêng. Mọi thao tác lưu phải dùng toast chung: thành công chỉ xuất hiện sau khi persistence hoàn tất, lỗi không được kèm toast thành công.

Migration nằm trong `Infrastructure/Migrations` và được apply khi app khởi động. Trước migration quan trọng phải gọi backup. Database/log đặt trong `LocalApplicationData/EcommerceAnalytics` (hoặc ApplicationData fallback).

## Kiểm chứng bắt buộc

Chạy theo thứ tự:

```text
dotnet restore EcommerceAnalytics.slnx
dotnet build EcommerceAnalytics.slnx -c Release --no-restore
dotnet test EcommerceAnalytics.slnx -c Release --no-build
```

Không sửa kỳ vọng golden để hợp thức hóa importer. File mẫu phải trả về 7 sheet, 334 dòng nguồn, 117 canonical, 217 variant và đúng KPI ghi trong `docs/KPI_DEFINITIONS.md`.

## Đồng bộ tài liệu

Sau mỗi thay đổi có ảnh hưởng hành vi, UI, dữ liệu hoặc quy trình vận hành:

- cập nhật `docs/CHANGELOG.md` với ngày, phạm vi và kết quả kiểm chứng;
- cập nhật `README.md` nếu luồng sử dụng thay đổi;
- cập nhật `docs/EXCEL_IMPORT_RULES.md`, `docs/KPI_DEFINITIONS.md` hoặc `docs/ARCHITECTURE.md` khi quy tắc tương ứng thay đổi;
- cập nhật `docs/IMPLEMENTATION_PLAN.md` khi hoàn tất một hạng mục/phase;
- không bàn giao khi tài liệu còn mô tả hành vi cũ hoặc mâu thuẫn với mã nguồn.
