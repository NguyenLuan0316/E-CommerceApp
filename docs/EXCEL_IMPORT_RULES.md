# Quy tắc nhập Excel

- Chỉ `.xlsx`; giới hạn mặc định 50 MB và 200.000 dòng/sheet.
- Tập header bắt buộc và alias tập trung tại `ExcelHeaders`.
- Sheet `Sản Phẩm Hiệu Quả Tốt` được ưu tiên nếu hợp lệ; khi có nhiều ứng viên, preview cho chọn lại.
- Dòng canonical có mã phân loại rỗng hoặc `-`; variant chỉ lưu raw.
- Mã giữ dạng string và số 0 đầu. `-`/rỗng ở trường số thành `null`.
- VND bỏ dấu phân tách hàng nghìn và parse `decimal`; lượt parse `long`; `4,15%` thành `0.0415`.
- Pattern ngày là `*.yyyyMMdd_yyyyMMdd.xlsx`; nếu không khớp, UI buộc chọn ngày.
- Mọi sheet, dòng và cột được lưu JSON. Không thực thi macro và không yêu cầu Excel cài trên máy.
- Hash SHA-256 dùng để nhận diện và truy vết nội dung file, không dùng để chặn người dùng xử lý lại.
- Mỗi lần bấm `Xử lý dữ liệu` luôn tạo batch và raw history mới, kể cả khi hash file đã tồn tại.
- Với cùng shop và cùng kỳ, transaction chuyển batch `Completed` trước đó sang `Replaced` rồi ghi snapshot nguồn mới theo `ImportBatchId`; không xóa snapshot, summary, detail hoặc raw history của batch cũ.
- Tại thời điểm xử lý, hệ thống chụp tập sản phẩm đang được chọn (kể cả sản phẩm thiếu dữ liệu) vào `BatchProductCalculationDetail` và lưu tổng tại `BatchCalculationSummary`. Thay đổi lựa chọn/tên sản phẩm sau đó không sửa lịch sử.
- Không hiển thị tùy chọn skip/replace ở màn nhập và xử lý dữ liệu; batch thành công mới nhất là mặc định trên Tổng quan nhưng từng batch cũ vẫn có thể chọn lại.

## Import danh mục sản phẩm

- Thực hiện tại màn hình `Sản phẩm` bằng nút `Nhập danh mục từ Excel`.
- Nhận file báo cáo đầy đủ hoặc file `.xlsx` tối giản chỉ cần hai cột `Mã sản phẩm` và `Sản phẩm`; các alias hiện có như `Mã SP`, `Tên sản phẩm`, `Product ID`, `Product Name` cũng được chấp nhận.
- Nếu có nhiều sheet hợp lệ, ưu tiên `Sản Phẩm Hiệu Quả Tốt`; nếu có cột mã phân loại thì chỉ lấy dòng cha có mã phân loại rỗng hoặc `-`.
- Upsert theo mã sản phẩm trong cửa hàng: thêm mã mới, cập nhật tên nhập của mã đã có, không tạo bản ghi trùng.
- Khi cập nhật, giữ nguyên tên hiển thị, ghi chú, lựa chọn dùng tính toán và trạng thái lưu trữ. Sản phẩm mới chỉ tự bật dùng tính toán nếu tùy chọn tương ứng trong Cài đặt đang bật.
- Toàn bộ thao tác ghi chạy trong transaction; lỗi hoặc hủy sẽ rollback.
- Chống trùng ở chức năng danh mục vẫn áp dụng theo mã sản phẩm vì đây là thao tác upsert danh mục, độc lập với nghiệp vụ xử lý báo cáo ở màn `Nhập và xử lý dữ liệu`.
