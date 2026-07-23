# Implementation Plan

- [x] Phase 1 — phân tích repo/file thật; kiến trúc, entity, index, migration, parser tests và golden test.
- [x] Phase 2 — preview ClosedXML, typed parser, validation, SHA-256, raw JSON toàn workbook, transaction/idempotency/replace.
- [x] Phase 3 — quản lý sản phẩm, bật/tắt hàng loạt, soft archive và weighted KPI.
- [x] Phase 4 — Avalonia Fluent dashboard, 6 KPI card, bảng chi tiết, search/sort/virtualization và UI states.
- [x] Phase 5 — ComparisonRule mặc định, đề xuất ngày sale, aggregate theo tập giao và chênh lệch điểm phần trăm.
- [x] Phase 6 — Serilog rolling, import history, backup service, error code và global exception logging.
- [x] Phase 7 — publish scripts Windows/macOS, CI, README/tài liệu và final verification.
- [x] Phase 8 — import lại file trùng theo mô hình batch history + latest snapshot, phản hồi tiến trình tại chỗ, dark dashboard chuyên nghiệp và chọn tất cả ngay trong header bảng sản phẩm.
- [x] Phase 9 — calculation batch bất biến với summary/detail và migration backfill; Tổng quan/Lịch sử theo batch; responsive/scroll toàn ứng dụng; toast dùng chung cho thao tác lưu.
- [x] Phase 10 — chuẩn hóa độ rộng cột cho 7 DataGrid và phân trang in-memory 20/50/100/Tất cả cho các bảng dữ liệu chính; bulk selection Sản phẩm giới hạn ở trang lọc đang hiển thị.

File mẫu thực tế đã được xác nhận: 7 sheet; source 334 dòng/36 cột; 117 canonical; 217 variant; golden KPI pass.

Trạng thái kiểm chứng ngày 23/07/2026: import lại cùng file tạo batch độc lập; batch/raw/snapshot/summary/detail cũ được giữ; migration backfill đọc được dữ liệu legacy; phân trang/độ rộng DataGrid đạt UI Release ở 1366×768 và 1920×1080; 31/31 test pass; Release build 0 warning, 0 error.
