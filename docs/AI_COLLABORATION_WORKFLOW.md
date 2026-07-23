# Quy trình phối hợp Antigravity, Codex và GitHub Copilot

## 1. Kết luận và mục tiêu

Phân vai “Antigravity lên ý tưởng/plan, Codex triển khai, Copilot sửa việc nhỏ” là hợp
lý. Nó phát huy thế mạnh của từng công cụ và giảm việc một AI vừa tự đặt yêu cầu vừa tự
chứng minh code của mình. Điều kiện để quy trình an toàn là:

- một file plan là nguồn sự thật duy nhất;
- chỉ một AI được ghi workspace tại một thời điểm;
- có cổng duyệt của người dùng trước khi code;
- scope của Copilot bị giới hạn rõ;
- mọi bàn giao đều có trạng thái và bằng chứng test.

Chat của từng công cụ chỉ là ngữ cảnh tạm thời. Quyết định có ảnh hưởng tới code phải
được ghi vào plan; không dựa vào việc công cụ sau “nhớ” cuộc trò chuyện của công cụ
trước.

## 2. Nguồn sự thật và thứ tự ưu tiên

Khi có mâu thuẫn, áp dụng theo thứ tự:

1. Yêu cầu mới nhất, rõ ràng của người dùng.
2. Plan đã được duyệt trong `docs/ai-plans/`.
3. `AGENTS.md`, `GEMINI.md`, `.github/copilot-instructions.md` và project skill.
4. `docs/AI_PROJECT_GUIDE.md` cùng tài liệu domain.
5. Code và test hiện có.

Không âm thầm chọn một phía khi mâu thuẫn ảnh hưởng nghiệp vụ, dữ liệu hoặc acceptance
criteria. Ghi mâu thuẫn vào plan và hỏi người dùng.

## 3. Phân vai

| Tác nhân | Trách nhiệm chính | Được ghi | Không làm mặc định |
| --- | --- | --- | --- |
| Antigravity | Khám phá ý tưởng, đọc code/test, so sánh phương án, viết requirement và implementation plan | Plan hiện tại trong `docs/ai-plans/` | Không code, không migration, không đổi dependency, không tự duyệt plan |
| Người dùng | Chọn phương án, giải quyết câu hỏi blocking, duyệt scope và acceptance criteria | Trạng thái/quyết định trong plan | Không cần chuyển context thủ công ngoài việc đưa đường dẫn plan |
| Codex | Triển khai plan đã duyệt, viết test, đồng bộ docs, chạy verification | Code, test, docs và plan hiện tại | Không tự mở rộng feature hoặc thay đổi quyết định đã duyệt |
| GitHub Copilot | Sửa bug nhỏ/tác vụ cơ học hẹp, thêm regression test | Patch nhỏ, test/docs trực tiếp và defect log trong plan | Không thiết kế feature, đổi business rule/schema/kiến trúc |

## 4. Khi nào dùng công cụ nào

### Dùng Antigravity trước

Dùng Antigravity khi có một trong các dấu hiệu:

- feature mới hoặc UX mới;
- yêu cầu còn mơ hồ, có nhiều phương án;
- thay đổi KPI, import, persistence, migration hoặc nhiều layer;
- refactor kiến trúc;
- cần đánh giá rủi ro, scope và acceptance criteria trước khi code.

### Giao thẳng Codex

Có thể giao thẳng Codex khi:

- plan đã ở `READY_FOR_CODEX`;
- thay đổi kỹ thuật đã rõ nhưng vẫn cần triển khai/test nhiều file;
- người dùng chủ động yêu cầu Codex điều tra và sửa một lỗi không phù hợp “small-task
  gate”.

### Giao Copilot

Chỉ giao Copilot khi tất cả điều sau đúng:

- expected/actual behavior và repro rõ;
- hành vi đúng đã có trong plan/test/tài liệu;
- thay đổi chỉ giải quyết một nguyên nhân hẹp;
- thường không quá 1–3 file production, ngoài test/tài liệu trực tiếp;
- không có migration/schema, dependency, public contract, business rule, KPI/import
  semantics, bảo mật, packaging hay luồng UX lớn.

Nếu đang sửa mà phát hiện vượt gate, Copilot phải dừng và bàn giao Codex. Không chia một
feature lớn thành nhiều “bug nhỏ” để né bước planning.

## 5. Vòng đời một plan

| Trạng thái | Chủ sở hữu | Ý nghĩa |
| --- | --- | --- |
| `DRAFT` | `antigravity` | Đang nghiên cứu và viết |
| `AWAITING_APPROVAL` | `user` | Plan đủ nội dung, chờ người dùng duyệt/chỉnh |
| `READY_FOR_CODEX` | `codex` | Người dùng đã duyệt cho triển khai |
| `IN_PROGRESS` | `codex` | Codex đang là writer duy nhất |
| `BLOCKED` | `user` hoặc tác nhân được nêu | Có câu hỏi/quyền hạn/phụ thuộc chặn tiến độ |
| `READY_FOR_QA` | `user` | Code và automated checks xong, chờ QA còn lại |
| `PATCH_REQUESTED` | `copilot` hoặc `codex` | QA phát hiện defect cần patch |
| `VERIFIED` | `user`/`codex` | Mọi acceptance criteria có bằng chứng đạt |
| `CLOSED` | `user` | Task được chấp nhận và kết thúc |

Chỉ người dùng chuyển `AWAITING_APPROVAL` sang `READY_FOR_CODEX`. AI được cập nhật các
trạng thái thực thi sau khi có bằng chứng tương ứng. `BLOCKED` phải ghi rõ câu hỏi,
người cần trả lời và ảnh hưởng.

## 6. Quy trình chuẩn từ ý tưởng đến hoàn tất

### Bước A — Antigravity tạo plan

1. Bảo đảm không có Codex/Copilot đang sửa workspace.
2. Trong Antigravity, gọi workflow:

   ```text
   /create-implementation-plan
   Ý tưởng: <mô tả mục tiêu, vấn đề, constraint và ví dụ>
   ```

3. Antigravity đọc code/test/docs, tạo
   `docs/ai-plans/YYYY-MM-DD-<slug>.md` từ template.
4. Antigravity để trạng thái `AWAITING_APPROVAL` và liệt kê quyết định cần duyệt.

### Bước B — Người dùng duyệt

Kiểm tra tối thiểu: outcome, in/out scope, UI behavior, dữ liệu/migration, acceptance
criteria, test plan và open questions. Sau khi đồng ý, đổi trạng thái thành
`READY_FOR_CODEX`, hoặc yêu cầu Antigravity cập nhật rồi duyệt lại.

Prompt gợi ý:

```text
Đọc plan docs/ai-plans/<file>.md. Tôi duyệt phương án <...> và các assumption <...>.
Hãy cập nhật plan thành READY_FOR_CODEX, không code.
```

### Bước C — Codex triển khai

Mở Codex tại đúng repository và dùng:

```text
Triển khai đầy đủ plan docs/ai-plans/<file>.md.
Tuân thủ AGENTS.md và project skill, giữ nguyên thay đổi không liên quan.
Cập nhật progress/deviation/handoff trong plan, chạy toàn bộ verification bắt buộc.
Không dừng khi còn một bước an toàn, trong scope có thể hoàn tất.
```

Codex chuyển plan sang `IN_PROGRESS`, code/test/docs, ghi deviation, chạy kiểm chứng và
bàn giao ở `READY_FOR_QA` hoặc `VERIFIED`.

### Bước D — QA và patch nhỏ bằng Copilot

Nếu QA thấy bug, ghi vào mục `QA defects` của plan với expected, actual, repro và bằng
chứng. Nếu đạt small-task gate, chạy trong Copilot Chat:

```text
/fix-small-bug plan=docs/ai-plans/<file>.md
bug=<mô tả> expected=<kỳ vọng> actual=<thực tế> repro=<các bước/log/test>
```

Copilot phải tạo regression evidence, sửa tối thiểu, chạy test và bàn giao lại. Nếu lỗi
liên quan thiết kế hoặc lan nhiều layer, chuyển cho Codex; nếu làm đổi requirement,
quay lại Antigravity để sửa/tạo plan và duyệt lại.

### Bước E — Đóng task

Chỉ chuyển `VERIFIED` khi tất cả acceptance criteria có evidence. Người dùng chuyển
`CLOSED` sau khi chấp nhận kết quả. Plan được giữ lại làm decision/audit record, không
xóa sau khi merge.

## 7. Quy tắc Git và chống sửa chồng

- Mỗi task nên dùng một branch riêng.
- Trước mỗi bàn giao: lưu hết file, chạy `git status --short`, ghi file đang thay đổi
  và test result vào Handoff log.
- Không mở Antigravity, Codex và Copilot ở agent mode cùng lúc trên cùng working tree.
- Công cụ nhận bàn giao phải đọc Git status trước; thay đổi không thuộc task được xem là
  của người dùng và không được revert/format lại.
- Nên tạo commit checkpoint sau plan được duyệt và sau implementation đã verified. AI
  không tự commit/push nếu người dùng chưa yêu cầu.
- Không dùng chat làm nơi duy nhất lưu quyết định; cập nhật plan trước khi đổi công cụ.

Nếu cần thực sự chạy song song, dùng các Git worktree/branch tách biệt và một người hợp
nhất thay đổi. Quy trình mặc định của repository không giả định mô hình song song đó.

## 8. Definition of Ready cho Codex

Một plan chỉ sẵn sàng khi:

- [ ] Outcome và phạm vi không mơ hồ.
- [ ] Requirement và acceptance criteria được đánh số.
- [ ] Business invariant liên quan đã được nêu.
- [ ] Phương án kỹ thuật và file/symbol map có căn cứ từ repository.
- [ ] Data migration/rollback và UI states đã được xử lý hoặc ghi `N/A` có lý do.
- [ ] Test matrix bao phủ happy path, boundary và failure/cancellation liên quan.
- [ ] Open question blocking đã được giải quyết.
- [ ] Người dùng đã duyệt và trạng thái là `READY_FOR_CODEX`.

## 9. Definition of Done

Một task chỉ hoàn tất khi:

- [ ] Code bám scope và deviation đã được ghi.
- [ ] Test regression/acceptance đã được thêm và chạy.
- [ ] Restore, Release build và full test suite đạt theo project guide.
- [ ] UI Release đã kiểm tra trực tiếp nếu thay đổi UI quan trọng.
- [ ] README/changelog/domain docs/implementation plan được đồng bộ khi liên quan.
- [ ] Không có statement cũ mâu thuẫn với hành vi mới.
- [ ] Mọi acceptance criteria có evidence hoặc được ghi rõ chưa kiểm chứng.
- [ ] Git diff không chứa cleanup hay thay đổi ngoài scope.
- [ ] Plan có implementation report và Handoff log cuối.

## 10. Xử lý thay đổi scope và lỗi

- **Chi tiết kỹ thuật nhỏ không đổi outcome:** Codex ghi deviation và tiếp tục.
- **Đổi UX, business rule, schema/public contract hoặc acceptance:** dừng, trả plan về
  `BLOCKED`, để người dùng quyết định; cần thiết thì Antigravity cập nhật plan.
- **Bug nhỏ sau QA:** `PATCH_REQUESTED` cho Copilot.
- **Bug phức tạp hoặc root cause chưa rõ:** giao Codex điều tra/sửa.
- **Feature mới phát hiện trong lúc làm:** tạo plan mới; không nhét vào task hiện tại.
- **Test cũ sai do requirement đã duyệt thay đổi:** cập nhật test kèm giải thích; không
  hạ golden expectation để hợp thức hóa importer.

## 11. Các anti-pattern cần tránh

- Cho cả ba AI cùng sửa một working tree.
- Gửi lại toàn bộ ý tưởng qua chat nhưng không trỏ đúng file plan.
- Duyệt plan khi vẫn còn câu hỏi blocking.
- Để Antigravity viết code “mẫu” rồi Codex phải đoán phần nào cần giữ.
- Giao Copilot refactor/migration/feature bằng cách gọi đó là “bug nhỏ”.
- Chỉ chạy targeted test rồi tuyên bố toàn bộ task đạt.
- Để AI tự commit/push/merge ngoài yêu cầu của người dùng.

## 12. Cấu trúc file tích hợp

```text
GEMINI.md                                  Antigravity entrypoint
.agents/rules/antigravity-planner.md       Workspace planning rule
.agents/workflows/create-implementation-plan.md
                                            Slash workflow tạo plan
AGENTS.md                                  Codex implementation contract
.github/copilot-instructions.md            Copilot small-task boundary
.github/prompts/fix-small-bug.prompt.md     Slash prompt sửa bug nhỏ
docs/ai-plans/TASK_PLAN_TEMPLATE.md         Template nguồn
docs/ai-plans/YYYY-MM-DD-<slug>.md          Plan theo từng task
```

Các file entrypoint nên ngắn và trỏ về tài liệu này. Logic quy trình chi tiết được giữ
tập trung ở đây để tránh ba bộ hướng dẫn dần mâu thuẫn nhau.

## 13. Tương thích công cụ

- Antigravity dùng workspace Rules và Workflows trong `.agents/rules/` và
  `.agents/workflows/`. `GEMINI.md` là entrypoint bổ sung để công cụ Gemini có cùng
  định hướng khi mở repository.
- `.github/copilot-instructions.md` là chỉ dẫn Copilot toàn repository.
- Prompt `.github/prompts/fix-small-bug.prompt.md` dùng được trên các IDE hỗ trợ
  Copilot prompt files. Nếu `/fix-small-bug` không xuất hiện trên surface đang dùng,
  copy nội dung input ở Bước D vào Copilot Chat; repository instructions vẫn áp dụng.
- Các file phải tồn tại trong clone/working tree mà công cụ đang mở. Nếu bị `.gitignore`
  loại khỏi commit, chúng chỉ có hiệu lực trên máy hiện tại và không tự đi theo repo.
