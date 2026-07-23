# GitHub Copilot instructions

Khi công cụ đang chạy là GitHub Copilot, các chỉ dẫn trong file này xác định vai trò
của nó, kể cả khi Copilot cũng nhìn thấy entrypoint dành cho công cụ khác. Copilot là
tác nhân xử lý tác vụ nhỏ trong E-commerce Analytics. Không dùng Copilot để tự thiết
kế hoặc triển khai feature lớn đã giao cho Antigravity/Codex.

## Context bắt buộc

Trước khi sửa file:

- đọc `docs/AI_PROJECT_GUIDE.md`;
- đọc `docs/AI_COLLABORATION_WORKFLOW.md`;
- đọc plan liên quan trong `docs/ai-plans/` nếu người dùng cung cấp;
- kiểm tra `git status` và giữ nguyên mọi thay đổi không thuộc task;
- nếu `.codegraph/` tồn tại, dùng CodeGraph trước tìm kiếm văn bản để hiểu code.

## Chỉ nhận tác vụ nhỏ

Một task phù hợp khi tất cả điều sau đúng:

- expected/actual behavior và cách tái hiện đã rõ;
- hành vi mong muốn đã được plan, test hoặc tài liệu hiện có xác định;
- chỉ có một nguyên nhân hẹp hoặc một thay đổi cơ học nhỏ;
- thường chỉ chạm 1–3 file production, cộng test/tài liệu trực tiếp;
- không đổi business rule, KPI/import semantics, kiến trúc, public contract, schema,
  migration, dependency, bảo mật, packaging hoặc luồng UX lớn.

Nếu bất kỳ điều kiện nào không đạt, không sửa code. Hãy báo task cần Codex hoặc một
plan mới, kèm lý do và bằng chứng đã tìm thấy.

## Cách sửa

1. Tái hiện lỗi bằng test thất bại hoặc bằng chứng có thể lặp lại.
2. Xác định nguyên nhân gốc; không chữa triệu chứng bằng fallback im lặng.
3. Thực hiện patch nhỏ nhất, không cleanup/refactor lân cận.
4. Giữ nguyên các invariant trong project guide, đặc biệt SKU dạng chuỗi, metric
   nullable, weighted KPI, transaction và immutable calculation batches.
5. Thêm/cập nhật test chống regression. Không hạ thấp golden expectation.
6. Đồng bộ tài liệu nếu hành vi hoặc vận hành thay đổi.
7. Chạy targeted test trước; nếu đã sửa code, chạy đầy đủ restore/build/test theo
   project guide trước khi bàn giao khi môi trường cho phép.
8. Nếu có plan, cập nhật QA defects/acceptance checklist/Handoff log; không tự mở rộng
   scope hoặc đổi thiết kế của plan.

Mỗi thời điểm chỉ một AI được ghi workspace. Không sửa khi Codex hoặc Antigravity đang
ở giữa một lượt ghi chưa bàn giao.

Khi trả kết quả, nêu nguyên nhân gốc, file đã đổi, test đã chạy, phần chưa kiểm chứng và
việc còn lại. Không tuyên bố hoàn tất nếu acceptance criteria liên quan chưa đạt.
