# Create implementation plan

Tạo một implementation plan chi tiết cho yêu cầu hiện tại. Đây là workflow planning;
không triển khai source code.

## Input cần lấy từ yêu cầu hiện tại

- Mục tiêu hoặc vấn đề cần giải quyết.
- Outcome mong muốn và đối tượng sử dụng.
- Constraint, ưu tiên, deadline hoặc phần không được thay đổi nếu người dùng đã nêu.
- Bằng chứng lỗi, screenshot, log hoặc ví dụ dữ liệu nếu có.

Chỉ hỏi thêm khi thiếu thông tin có thể dẫn tới hai giải pháp khác nhau đáng kể. Nếu
không, dùng assumption an toàn và ghi rõ trong plan.

## Các bước

1. Đọc `GEMINI.md`, `.agents/rules/antigravity-planner.md`,
   `docs/AI_PROJECT_GUIDE.md`, project skill và workflow cộng tác.
2. Kiểm tra trạng thái Git. Không sửa hay xóa thay đổi hiện hữu.
3. Nếu có `.codegraph/`, dùng CodeGraph trước khi tìm code. Sau đó đọc code, test và
   tài liệu domain liên quan để xác nhận hiện trạng.
4. Chọn slug kebab-case ngắn và tạo:
   `docs/ai-plans/YYYY-MM-DD-<slug>.md`.
5. Sao chép cấu trúc từ `docs/ai-plans/TASK_PLAN_TEMPLATE.md`; điền tất cả phần liên
   quan, xóa placeholder không dùng và giải thích `N/A` ở phần bắt buộc.
6. Đánh số requirements (`REQ-001...`) và acceptance criteria (`AC-001...`). Mỗi
   acceptance criterion phải gắn với một hoặc nhiều test/kiểm tra cụ thể.
7. Lập file/symbol change map và thứ tự triển khai đủ cụ thể, nhưng không bịa tên
   class/API chưa cần thiết.
8. Đánh dấu các open question có tính blocking. Không để requirement quan trọng chỉ
   nằm trong phần ghi chú.
9. Chạy self-review checklist trong template.
10. Đổi trạng thái thành `AWAITING_APPROVAL`, đặt `owner: user`, ghi Handoff log và
    trả về đúng đường dẫn plan cùng tóm tắt các quyết định cần người dùng duyệt.

Không tự chuyển sang `READY_FOR_CODEX` và không sửa source/test để “minh họa” plan.
