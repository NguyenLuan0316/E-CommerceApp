# Kiến trúc

Luồng chính: Avalonia View → `MainWindowViewModel` → application contract → ClosedXML/EF Core → SQLite. Domain giữ phép tính KPI và chọn ngày so sánh để có thể unit test độc lập.

`ClosedXmlWorkbookAnalyzer` chỉ phân tích và tạo preview, chưa ghi DB. Nó chuẩn hóa header qua `ExcelHeaders`, giữ header gốc trong JSON, nhận diện mọi sheet ứng viên và parse ngày từ tên file. `ImportProcessor` validate lại preview, lưu batch/raw/product/snapshot nguồn, `BatchCalculationSummary` và `BatchProductCalculationDetail` trong một transaction. Detail đóng băng mã/tên/metric của đúng tập sản phẩm được chọn tại thời điểm xử lý, gồm cả sản phẩm thiếu dữ liệu (`HasData=false`).

SQLite bật WAL theo mặc định của provider khi có ghi đồng thời. Các quan hệ không cascade từ Shop/Product để tránh xóa lịch sử ngoài ý muốn; raw row, snapshot, summary và detail cascade theo batch. Snapshot unique theo `(ImportBatchId, ProductId)`, vì nhiều lần xử lý cùng shop/kỳ phải cùng tồn tại. Giá trị tiền dùng `decimal` và converter chuỗi nhằm không mất chính xác trong SQLite. Migration `AddImmutableCalculationBatches` thêm hai bảng calculation, nới index snapshot theo ngày và thêm setting tự chọn sản phẩm; initializer backup trước migration rồi backfill batch cũ từ snapshot/tập chọn tại thời điểm nâng cấp.

`AnalyticsQueries.GetLatestSuccessfulBatchAsync` chọn batch thành công mới nhất cho Tổng quan; `GetBatchResultAsync` trả cùng một summary/detail cho Tổng quan và Lịch sử. Raw JSON chỉ được truy vấn theo yêu cầu trong khu vực “Dữ liệu kỹ thuật”. UI dùng `ToastService` dùng chung; helper `NotifySuccessAfterAsync` chỉ thêm toast thành công sau khi thao tác lưu đã hoàn tất.

`DataGridPager<T>` ở tầng Desktop giữ nguồn dữ liệu đã lọc và xuất `PagedItems` cho DataGrid theo lựa chọn 20/50/100/Tất cả. Tìm kiếm hoặc đổi bộ lọc thay nguồn và đưa pager về trang 1; điều hướng trang chỉ thay collection hiển thị trong bộ nhớ, không đổi query/persistence. Vì bảng Sản phẩm bind vào `PagedItems`, thao tác chọn/bỏ chọn hàng loạt chỉ tác động trang hiện tại, trong khi lệnh lưu vẫn duyệt toàn bộ danh mục. Cột tên/mô tả dùng độ rộng co giãn có `MinWidth`; các cột số liệu dùng độ rộng đủ nội dung và DataGrid tự cuộn ngang khi cần.

Logging dùng Serilog rolling theo ngày. UI chỉ hiển thị thông báo ngắn có error code; stack trace ở log. Global handlers ghi lỗi không quan sát được.
