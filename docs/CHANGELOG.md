# Changelog

## 23/07/2026 — Độ rộng cột DataGrid và phân trang

### Giao diện

- Mở rộng cột số liệu/trạng thái để hiển thị trọn tiêu đề và giá trị; cột tên sản phẩm, tên tệp và raw JSON co giãn lấp đầy khoảng trống còn lại.
- Loại bỏ 2 cột `Tên hiển thị` và `Ghi chú` không cần thiết ở màn Quản lý sản phẩm, dành toàn bộ chiều rộng cho cột `Tên sản phẩm`.
- Bảo đảm cả 7 DataGrid cuộn ngang độc lập khi tổng độ rộng cột vượt viewport.
- Thêm thanh phân trang dark-theme cho Dashboard, Sản phẩm, Lịch sử, chi tiết batch và dữ liệu raw, gồm trang đầu/trước/sau/cuối, khoảng dòng và lựa chọn 20/50/100/Tất cả.
- `✓ Chọn tất cả` và bỏ chọn hàng loạt trên màn Sản phẩm chỉ tác động các dòng của trang lọc đang hiển thị.

### Kiểm chứng

- Bổ sung unit test cho slice trang, đổi số dòng/trang, reset về trang 1 khi lọc và bulk selection theo trang.
- Restore đạt; Release build đạt 0 warning, 0 error; full test suite đạt 31/31 test.
- Kiểm tra trực tiếp bản Release ở 1366×768 và 1920×1080: cuộn ngang hiển thị đầy đủ cột, chuyển trang 1→2 đúng dòng 21–40 và chọn 50 dòng/trang reset về trang 1.

## 23/07/2026 — Quy trình phối hợp Antigravity, Codex và GitHub Copilot

- Thêm workflow dùng plan Markdown làm nguồn sự thật duy nhất: Antigravity nghiên cứu
  và tạo plan, người dùng duyệt, Codex triển khai/kiểm chứng, Copilot chỉ patch bug nhỏ.
- Thêm workspace rule/workflow cho Antigravity, Codex contract trong `AGENTS.md`,
  repository instructions và prompt `/fix-small-bug` cho GitHub Copilot.
- Thêm template plan có requirement/acceptance traceability, data/UI/test/docs,
  trạng thái, defect/deviation và Handoff log; bổ sung quy tắc một writer tại một thời
  điểm để tránh sửa chồng workspace.
- Verification: UTF-8/link Markdown hợp lệ; restore thành công; Release build đạt
  0 warning, 0 error; full test suite đạt 28/28 test.

## 23/07/2026 — Calculation batch bất biến, lịch sử KPI, responsive và toast

### Dữ liệu và KPI theo batch

- Thêm `BatchCalculationSummary` và `BatchProductCalculationDetail`; mỗi lần xử lý lưu độc lập tập sản phẩm được chọn, metric nullable và tổng weighted KPI tại thời điểm xử lý.
- Giữ snapshot của mọi batch bằng unique index `(ImportBatchId, ProductId)`; batch cùng kỳ cũ chuyển `Replaced` nhưng không còn bị xóa snapshot/kết quả tính toán.
- Thêm migration `AddImmutableCalculationBatches`, setting tự chọn sản phẩm mới và backfill batch legacy sau khi backup database.
- Tổng quan mặc định đọc batch thành công mới nhất; Tổng quan và Lịch sử dùng chung query summary/detail nên KPI của cùng batch luôn khớp.

### Giao diện

- Bỏ `MaxWidth` cố định của vùng nội dung, thu sidebar/padding, cho phép mọi màn hình cuộn dọc và chỉ cho DataGrid cuộn ngang khi cần.
- Thêm bộ chọn batch và thông tin file/kỳ/thời gian trên Tổng quan; Lịch sử có KPI cards, bảng detail nghiệp vụ và khu “Dữ liệu kỹ thuật” riêng cho raw JSON.
- Thêm toast stack dùng chung ở góc dưới phải. Toast thành công xuất hiện sau khi lưu hoàn tất, tự ẩn sau khoảng 4 giây; lỗi hiển thị toast lỗi và không phát success.

### Kiểm chứng tự động

- Bổ sung test xử lý cùng file hai lần, summary/detail riêng, lịch sử bất biến sau đổi lựa chọn, latest/history KPI khớp, weighted rate, migration backfill và toast save success/failure.
- `dotnet build EcommerceAnalytics.slnx -c Release --no-restore`: 0 warning, 0 error.
- `dotnet test EcommerceAnalytics.slnx -c Release --no-build`: 28/28 test pass.

### Kiểm chứng UI Release

- Resize/chụp trực tiếp tại 1100×700, 1366×768 và 1920×1080 (DPI 125%); KPI cards/batch selector co giãn hết viewport và trang không tràn ngang.
- Duyệt đủ Tổng quan, Nhập dữ liệu, Sản phẩm, So sánh, Lịch sử và Cài đặt ở 1100×700; cuộn tới phần cuối, truy cập được toàn bộ nút thao tác. Chỉ các DataGrid rộng có thanh cuộn ngang riêng.
- Xác nhận hàng ngày So sánh tự xuống dòng; toast “Đã lưu cài đặt” xuất hiện góc dưới phải sau khi lưu và tự biến mất sau khoảng 4 giây.

## 23/07/2026 — Import lặp, dark dashboard và chọn tất cả sản phẩm

### Nghiệp vụ xử lý Excel

- Cho phép xử lý lại file có cùng SHA-256 hoặc cùng kỳ dữ liệu; giao diện không còn tùy chọn chặn file trùng.
- Mỗi lần xử lý tạo batch và raw history riêng. Batch đang hiệu lực trước đó của cùng shop/kỳ chuyển `Replaced`; cơ chế snapshot hiệu lực của phase này đã được thay bởi summary/detail bất biến ở mục mới hơn phía trên.
- Giữ transaction và rollback toàn bộ khi lỗi/hủy; không thay đổi quy tắc chọn sheet, canonical row hoặc kiểu dữ liệu KPI.
- Bổ sung trạng thái tiến trình, phần trăm và thông báo kết quả ngay tại màn nhập; không tự chuyển trang sau khi hoàn tất.

### Danh mục sản phẩm

- Hỗ trợ nhập danh mục từ báo cáo mẫu hoặc workbook tối giản có hai cột mã/tên sản phẩm.
- Hiển thị đủ 117 sản phẩm từ file mẫu và giữ cấu hình hiện có khi upsert.
- Đưa nút `✓ Chọn tất cả` vào header cột dùng tính toán; thao tác áp dụng trên tập sản phẩm đang lọc/hiển thị. Giữ nút bỏ chọn tất cả và lưu thay đổi.

### Giao diện

- Chuyển ứng dụng sang dark dashboard: sidebar, top bar, KPI cards, form, nút và DataGrid dùng chung hệ màu/tương tác.
- Cải thiện trạng thái hover/active của menu, độ tương phản chữ và bố cục responsive trong vùng nội dung.
- Thu gọn độ rộng cột dashboard để tên sản phẩm và KPI chính hiển thị trong viewport.

### Kiểm chứng

- Xử lý lại trực tiếp file `parentskudetail.20260722_20260722.xlsx`: thành công 117 sản phẩm cho ngày 22/07/2026.
- Xác nhận nút chọn tất cả bật toàn bộ checkbox dùng tính toán đang hiển thị mà không thay đổi checkbox lưu trữ.
- `dotnet build EcommerceAnalytics.slnx -c Release --no-restore`: 0 warning, 0 error.
- `dotnet test EcommerceAnalytics.slnx -c Release --no-build`: 23/23 test pass.
