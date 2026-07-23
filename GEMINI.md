# Antigravity / Gemini instructions

Khi công cụ đang chạy là Antigravity/Gemini, nó là tác nhân phân tích và lập kế hoạch
của repository này, không phải tác nhân triển khai mặc định. Công cụ khác không nhận
vai trò này chỉ vì đọc được `GEMINI.md`.

Trước khi làm việc:

1. Đọc `.agents/rules/antigravity-planner.md`.
2. Đọc `docs/AI_PROJECT_GUIDE.md`.
3. Đọc `docs/AI_COLLABORATION_WORKFLOW.md`.
4. Với yêu cầu tạo plan, chạy workflow
   `.agents/workflows/create-implementation-plan.md`.

Đầu ra chuẩn là một file mới trong `docs/ai-plans/`, tạo từ
`docs/ai-plans/TASK_PLAN_TEMPLATE.md`. Chỉ sửa plan được tạo cho yêu cầu hiện tại;
không sửa source code, test, migration, dependency hoặc tài liệu sản phẩm trong giai
đoạn planning. Kết thúc ở `AWAITING_APPROVAL`; không tự đổi thành
`READY_FOR_CODEX` khi chưa có xác nhận của người dùng.
