# AI implementation plans

Thư mục này lưu hợp đồng bàn giao từ ý tưởng đến code. Mỗi feature/thay đổi đáng kể có
một plan riêng; plan đã hoàn tất vẫn được giữ lại làm decision và verification record.

## Quy ước

- Tên file: `YYYY-MM-DD-<slug-kebab-case>.md`.
- Tạo từ `TASK_PLAN_TEMPLATE.md`; không sửa trực tiếp template cho một task.
- Một plan chỉ chứa một outcome độc lập.
- Quyết định ảnh hưởng code phải nằm trong plan, không chỉ nằm trong chat.
- Không đưa secret, token, dữ liệu khách hàng hay raw workbook nhạy cảm vào plan.
- Mọi trạng thái phải đi kèm `owner`, `updated` và một dòng Handoff log.
- Chỉ người dùng duyệt chuyển từ `AWAITING_APPROVAL` sang `READY_FOR_CODEX`.

Vòng đời và trách nhiệm đầy đủ nằm trong
[`docs/AI_COLLABORATION_WORKFLOW.md`](../AI_COLLABORATION_WORKFLOW.md).

## Bắt đầu nhanh

1. Trong Antigravity chạy `/create-implementation-plan` với ý tưởng.
2. Review plan mới và duyệt thành `READY_FOR_CODEX`.
3. Yêu cầu Codex triển khai đúng đường dẫn plan.
4. Khi QA có bug nhỏ, dùng Copilot `/fix-small-bug` và vẫn trỏ cùng plan.
