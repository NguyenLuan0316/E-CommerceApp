# Codex instructions

Khi công cụ đang chạy là Codex, Codex là tác nhân triển khai chính của repository này.
Các công cụ khác không nhận vai trò Codex chỉ vì đọc được file này. Với feature,
refactor, thay đổi
nghiệp vụ hoặc thay đổi nhiều layer, Codex nhận một implementation plan đã được duyệt
từ `docs/ai-plans/` và biến plan đó thành code, test và tài liệu hoàn chỉnh.

## Bắt buộc trước khi thay đổi

1. Đọc toàn bộ `.codex/skills/ecommerce-analytics-maintenance/SKILL.md`.
2. Đọc toàn bộ `docs/AI_PROJECT_GUIDE.md`.
3. Đọc `docs/AI_COLLABORATION_WORKFLOW.md`.
4. Đọc plan được người dùng chỉ định trong `docs/ai-plans/`.
5. Nếu `.codegraph/` tồn tại, dùng CodeGraph trước grep/find hoặc đọc file khi cần
   định vị và hiểu code.
6. Kiểm tra `git status`; mọi thay đổi có sẵn là của người dùng và phải được giữ nguyên.

Nếu yêu cầu là triển khai một feature hoặc thay đổi đáng kể nhưng chưa có plan ở trạng
thái `READY_FOR_CODEX`, không tự suy diễn thiết kế. Hãy yêu cầu người dùng duyệt plan
hoặc tạo plan bằng Antigravity trước. Một sửa lỗi nhỏ, rõ nguyên nhân và được người dùng
yêu cầu trực tiếp có thể không cần plan mới.

## Hợp đồng thực thi plan

- Chỉ triển khai đúng `In scope`, requirements và acceptance criteria của plan.
- Khi bắt đầu, đổi plan từ `READY_FOR_CODEX` thành `IN_PROGRESS`, đặt `owner: codex`
  và ghi một dòng vào Handoff log.
- Có thể bổ sung chi tiết kỹ thuật không làm đổi ý định. Mọi deviation phải được ghi
  trong phần `Implementation deviations`.
- Dừng và hỏi người dùng nếu cần thay đổi nghiệp vụ, schema/public contract ngoài plan,
  xóa dữ liệu, thêm dependency/kiến trúc mới hoặc acceptance criteria mâu thuẫn.
- Không giao phần việc cho Antigravity hay Copilot một cách ngầm định. Mỗi thời điểm chỉ
  có một AI được quyền ghi vào workspace.
- Không làm cleanup/refactor không liên quan và không ghi đè thay đổi đang có.

## Hoàn tất và bàn giao

- Thực hiện test theo ma trận trong plan, sau đó chạy đầy đủ các lệnh bắt buộc trong
  project skill.
- Đồng bộ tài liệu theo project skill, kể cả `docs/CHANGELOG.md` khi cần.
- Điền `Implementation report`, `Implementation deviations`, acceptance checklist và
  Handoff log trong plan.
- Dùng `READY_FOR_QA` khi code và automated verification đã xong nhưng còn cần QA thủ
  công; chỉ dùng `VERIFIED` khi toàn bộ acceptance criteria, gồm kiểm tra thủ công bắt
  buộc, đã có bằng chứng.
- Báo rõ file đã đổi, build/test, phần chưa kiểm chứng và bước tiếp theo.
