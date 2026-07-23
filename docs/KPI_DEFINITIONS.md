# Định nghĩa KPI

Mỗi calculation batch chụp đúng tập sản phẩm có `IsIncludedInCalculation=true` và chưa archive tại thời điểm người dùng bấm `Xử lý dữ liệu`. Tập này được đóng băng trong `BatchProductCalculationDetail`; truy vấn Tổng quan/Lịch sử không đọc lại cờ lựa chọn hiện tại.

- Doanh số = `SUM(RevenueOrdered)`
- Lượt xem = `SUM(ProductViews)`
- Lượt nhấp = `SUM(ProductClicks)`
- CTR = tổng lượt nhấp / tổng lượt xem
- Đơn hàng = `SUM(OrdersPlaced)`
- Chuyển đổi = tổng đơn / tổng lượt nhấp

Mẫu số 0 cho kết quả `null` và UI hiển thị `—`. Không làm tròn trong domain/database. Tỷ lệ so sánh dùng chênh lệch điểm phần trăm.

`BatchCalculationSummary` lưu doanh số, lượt xem, lượt nhấp, đơn hàng và ba số lượng phủ dữ liệu. CTR và chuyển đổi luôn được dựng từ tổng tử số/tổng mẫu số đã lưu, tuyệt đối không lấy trung bình tỷ lệ từng dòng. Sản phẩm được chọn nhưng không có canonical row vẫn có detail với metric `null`, `HasData=false` và được tính vào “thiếu dữ liệu”.

Golden ngày 22/07/2026: 272.564.346 VND; 770.770 lượt xem; 27.948 lượt nhấp; CTR 3,63%; 1.948 đơn; chuyển đổi 6,97%.

Rule so sánh ưu tiên `ExactDate > DoubleDate > DayOfMonth > DefaultPreviousDay`. Ngày 15, 25 và ngày kép so với cùng ngày tháng trước; ngày thường so với ngày liền trước.
