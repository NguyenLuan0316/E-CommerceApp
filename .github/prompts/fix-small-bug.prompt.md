---
name: fix-small-bug
description: Sửa một bug nhỏ đã có phạm vi rõ, test regression và bàn giao lại plan
argument-hint: "plan=<đường-dẫn-hoặc-N/A> bug=<mô-tả> expected=<kỳ-vọng> actual=<thực-tế> repro=<cách-tái-hiện>"
agent: agent
---

Bạn đang xử lý một bug nhỏ theo vai trò GitHub Copilot của repository.

Plan hoặc task liên quan: ${input:planFile:Đường dẫn plan trong docs/ai-plans hoặc N/A}

Mô tả bug: ${input:bug:Mô tả ngắn gọn}

Expected behavior: ${input:expected:Hành vi mong muốn}

Actual behavior: ${input:actual:Hành vi thực tế}

Cách tái hiện: ${input:repro:Các bước, test, log hoặc dữ liệu tái hiện}

Thực hiện theo thứ tự:

1. Đọc `.github/copilot-instructions.md`, `docs/AI_PROJECT_GUIDE.md`,
   `docs/AI_COLLABORATION_WORKFLOW.md` và plan được chỉ định.
2. Kiểm tra Git status và xác nhận không có AI khác đang ghi workspace.
3. Áp dụng “small-task gate” trong Copilot instructions. Nếu task không đạt đủ điều
   kiện, dừng mà không sửa file và đề xuất bàn giao cho Codex/Antigravity.
4. Tạo test thất bại hoặc bằng chứng tái hiện trước khi sửa.
5. Xác định nguyên nhân gốc, thực hiện patch nhỏ nhất và thêm regression coverage.
6. Chạy targeted test rồi các lệnh verification bắt buộc phù hợp.
7. Nếu có plan, cập nhật defect, acceptance checklist và Handoff log.
8. Báo nguyên nhân, diff scope, test result, rủi ro và phần còn lại.

Không đổi business rule, schema/migration, dependency, public contract, kiến trúc hoặc
mở rộng feature trong prompt này.
