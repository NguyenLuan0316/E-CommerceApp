# E-commerce Analytics

## Phối hợp AI trong workspace

Repository phân vai Antigravity để phân tích/tạo plan, Codex để triển khai plan đã duyệt
và GitHub Copilot cho bug nhỏ có phạm vi rõ. Bắt đầu tại
[quy trình phối hợp AI](docs/AI_COLLABORATION_WORKFLOW.md) và tạo từng plan trong
[`docs/ai-plans/`](docs/ai-plans/README.md). Không chạy nhiều AI agent cùng ghi trên
một working tree.

Ứng dụng desktop tiếng Việt chạy hoàn toàn local trên Windows/macOS để nhập báo cáo `.xlsx`, quản lý sản phẩm được tính, xem KPI và so sánh ngày thường/ngày sale.

## Công nghệ và kiến trúc

.NET 10, Avalonia 12 Fluent XAML, CommunityToolkit.Mvvm, Generic Host/DI, EF Core 10 + SQLite, ClosedXML, Serilog và xUnit. Solution chia `Domain`, `Application`, `Infrastructure`, `Desktop`; xem [kiến trúc](docs/ARCHITECTURE.md) và [AI guide](docs/AI_PROJECT_GUIDE.md).

## Chạy development

Yêu cầu .NET 10 SDK:

```powershell
dotnet tool restore
dotnet restore EcommerceAnalytics.slnx
dotnet run --project src/EcommerceAnalytics.Desktop
```

Database, WAL, backup và log ở `%LOCALAPPDATA%\EcommerceAnalytics` trên Windows; trên macOS dùng thư mục ApplicationData tương ứng. Migration tự apply khi khởi động.

## Import và cấu hình sản phẩm

Đặt file mẫu tại `samples/parentskudetail.20260722_20260722.xlsx`. Mở menu “Nhập và xử lý dữ liệu”, kéo thả/chọn file, kiểm tra ngày/sheet/cảnh báo rồi bấm “Xử lý dữ liệu”. Mọi lần bấm xử lý đều được thực hiện, kể cả khi nội dung file đã từng được nhập. Mỗi lần xử lý tạo một calculation batch riêng với raw history, snapshot nguồn, KPI summary và product detail bất biến; batch trước cùng kỳ chuyển sang `Replaced` nhưng toàn bộ kết quả lịch sử vẫn đọc được.

Ở menu “Sản phẩm”, có thể nhập danh mục từ file báo cáo mẫu hoặc file `.xlsx` tối giản gồm `Mã sản phẩm` và `Sản phẩm`; hệ thống upsert theo mã và giữ nguyên cấu hình của sản phẩm đã có. Nút `✓ Chọn tất cả` nằm ngay trong tiêu đề cột đầu tiên của bảng và áp dụng cho danh sách đang hiển thị; có thể bỏ chọn hàng loạt, tìm/lọc, sửa tên hiển thị/ghi chú hoặc archive rồi lưu. Dashboard không coi sản phẩm thiếu snapshot là 0. Chi tiết quy tắc ở [Excel import](docs/EXCEL_IMPORT_RULES.md), [KPI](docs/KPI_DEFINITIONS.md) và [changelog](docs/CHANGELOG.md).

## Giao diện

Ứng dụng dùng dashboard tối, tận dụng toàn bộ chiều rộng và cho phép cuộn dọc mọi màn hình. Các bảng dữ liệu chính hiển thị 20 dòng/trang theo mặc định, cho phép chọn 20/50/100/Tất cả và có nút tới trang đầu, trước, sau, cuối; cột tên co giãn theo viewport, còn bảng tự cuộn ngang khi tổng độ rộng cột vượt khung. Tổng quan mặc định mở batch thành công mới nhất và cho phép chọn lại từng lần xử lý; Lịch sử hiển thị đúng KPI/detail đã đóng băng, còn raw JSON nằm riêng trong “Dữ liệu kỹ thuật”. Các thao tác lưu hiển thị toast xếp hàng ở góc dưới phải; toast thành công tự ẩn sau khoảng 4 giây. Màn nhập hiển thị tiến trình, phần trăm và kết quả ngay tại chỗ; sau khi xử lý không tự chuyển trang.

## Test

```powershell
dotnet build EcommerceAnalytics.slnx -c Release
dotnet test EcommerceAnalytics.slnx -c Release --no-build
```

Golden test đọc file thật và xác nhận 7 sheet, 117 dòng cha, 217 variant cùng 6 KPI mục tiêu. Integration test dùng SQLite in-memory thực, không dùng EF InMemory.

## Publish

- Windows: `powershell -ExecutionPolicy Bypass -File scripts/build-windows.ps1`
- macOS: `./scripts/build-macos.sh`

Xem [hướng dẫn packaging](docs/PACKAGING.md). macOS codesign/notarization cần máy macOS và Apple Developer certificate.

## Giới hạn MVP và hướng phát triển

MVP phân tích một marketplace mặc định nhưng schema hỗ trợ nhiều shop. Chưa có đồng bộ API marketplace/cloud, biểu đồ xu hướng dài hạn, installer có chữ ký hoặc notarization tự động. Các bước tiếp theo phù hợp là rule editor nâng cao, export dashboard, phân quyền file database và incremental import cho workbook rất lớn.
