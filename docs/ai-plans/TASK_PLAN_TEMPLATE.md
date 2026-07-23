---
task_id: TASK-YYYYMMDD-NNN
title: "<Tên outcome, không chỉ tên kỹ thuật>"
status: DRAFT
owner: antigravity
created: YYYY-MM-DD
updated: YYYY-MM-DD
implementation_branch: ""
related_issue: ""
---

# <Tên task>

> Sao chép file này thành `YYYY-MM-DD-<slug>.md`. Không dùng chính template làm plan.
> Xóa hướng dẫn placeholder sau khi điền. Với phần bắt buộc không áp dụng, ghi `N/A`
> và lý do.

## 1. Executive summary

### Problem / opportunity

<Hiện trạng, pain point hoặc cơ hội. Nêu evidence, không chỉ nêu giải pháp mong muốn.>

### User outcome

<Sau khi hoàn tất, ai có thể làm gì tốt hơn và giá trị quan sát được là gì?>

### Proposed direction

<Tóm tắt phương án được đề xuất và lý do chọn so với phương án đáng cân nhắc khác.>

## 2. Context và evidence

### User-provided context

- <Yêu cầu, constraint, ví dụ, screenshot/log/dataset do người dùng cung cấp>

### Repository evidence reviewed

| File/symbol/test | Quan sát có liên quan | Ảnh hưởng tới plan |
| --- | --- | --- |
| `<path hoặc symbol>` | <Dữ kiện xác nhận từ code/test/docs> | <Quyết định/ràng buộc> |

### Current behavior

<Luồng hiện tại, dữ liệu đi qua đâu, điểm gây lỗi/thiếu capability.>

## 3. Scope

### In scope

- <Outcome hoặc thay đổi được phép>

### Out of scope

- <Phần cố ý không làm; nêu nơi sẽ xử lý nếu cần>

### Non-goals

- <Điều dễ bị hiểu nhầm là mục tiêu nhưng không phải>

## 4. Requirements

| ID | Priority | Requirement | Nguồn/decision |
| --- | --- | --- | --- |
| REQ-001 | Must | <Hành vi cụ thể, không viết chi tiết implementation> | <User/guide/code/decision> |

### Business invariants phải giữ

- <Chọn đúng invariant liên quan từ AI_PROJECT_GUIDE; không sao chép vô điều kiện>

### Constraints

- <Compatibility, local-only, performance, memory, platform, dependency, deadline...>

## 5. UX specification

> Bắt buộc cho thay đổi UI; nếu không có UI, ghi `N/A — <lý do>`.

### Entry point và happy path

1. <Người dùng bắt đầu ở đâu>
2. <Các hành động/phản hồi chính>
3. <Kết quả cuối>

### UI states

| State | Trigger | Nội dung/interaction | Recovery/next action |
| --- | --- | --- | --- |
| Initial |  |  |  |
| Loading/progress |  |  |  |
| Empty |  |  |  |
| Validation error |  |  |  |
| Runtime/persistence error |  |  |  |
| Success |  |  |  |
| Cancelled |  |  |  |

### Responsive, accessibility và visual consistency

- <Keyboard/focus, contrast, scrolling, resize, DataGrid, toast, localization...>

## 6. Technical design

### Chosen design

<Mô tả data/control flow end-to-end và boundary của từng layer.>

### Layer impact

| Layer | Thay đổi dự kiến | Contract/invariant |
| --- | --- | --- |
| Domain |  |  |
| Application |  |  |
| Infrastructure |  |  |
| Desktop |  |  |

### Data flow

```text
<Input> -> <validation> -> <domain/application> -> <transaction/storage> -> <query/UI>
```

### Persistence, migration và compatibility

> Ghi `N/A — không thay schema/persisted shape` nếu không áp dụng.

- Schema/entity/index:
- Migration/backfill:
- Backup/rollback:
- Compatibility với database cũ:
- Transaction/cancellation:

### Error handling và observability

- Validation/failure modes:
- User-facing message/toast:
- Logging (không log secret/PII/raw data không cần thiết):
- Recovery/retry:

### Security, privacy và performance

- Trust boundary/input validation:
- Sensitive data:
- Expected size/complexity:
- Async/cancellation/memory considerations:

### Alternatives considered

| Phương án | Ưu điểm | Nhược điểm/rủi ro | Kết luận |
| --- | --- | --- | --- |
| A — chosen |  |  | Chọn |
| B |  |  | Không chọn vì... |

## 7. File và symbol change map

| Action | File/symbol dự kiến | Thay đổi | Requirement |
| --- | --- | --- | --- |
| Modify/Add/Delete | `<path>::<symbol>` | <Trách nhiệm cụ thể> | REQ-001 |

Không bịa file/symbol để tạo cảm giác chi tiết. Nếu tên mới chỉ là đề xuất, đánh dấu
`proposed`.

## 8. Implementation sequence

1. [ ] <Bước nhỏ, có điểm kiểm tra>
2. [ ] <Bước phụ thuộc bước 1>
3. [ ] <Test/docs/cleanup có liên quan>

Mỗi bước cần nêu kết quả quan sát được. Tránh các bước mơ hồ như “implement backend”.

## 9. Acceptance criteria

| ID | Requirement | Given / When / Then hoặc kết quả đo được | Evidence dự kiến |
| --- | --- | --- | --- |
| AC-001 | REQ-001 | Given ..., when ..., then ... | `<test>` / UI check / query |

## 10. Verification plan

### Automated tests

| Test level | Scenario | Expected assertion | AC |
| --- | --- | --- | --- |
| Unit | Happy path |  | AC-001 |
| Unit | Boundary/null/invalid |  |  |
| Integration | Persistence/transaction/rollback |  |  |
| Golden/regression | Sample workbook/output |  |  |

### Manual/UI verification

| Environment/viewport | Steps | Expected | AC |
| --- | --- | --- | --- |
| Release, `<size/DPI>` |  |  |  |

### Required repository commands

```powershell
dotnet restore EcommerceAnalytics.slnx
dotnet build EcommerceAnalytics.slnx -c Release --no-restore
dotnet test EcommerceAnalytics.slnx -c Release --no-build
```

### Verification evidence

> Codex/Copilot điền sau khi chạy, không điền dự đoán trong giai đoạn planning.

| Command/check | Result | Date/agent | Notes |
| --- | --- | --- | --- |
|  |  |  |  |

## 11. Documentation synchronization

- [ ] `docs/CHANGELOG.md` — <lý do cập nhật hoặc N/A>
- [ ] `README.md` — <lý do cập nhật hoặc N/A>
- [ ] `docs/EXCEL_IMPORT_RULES.md` — <lý do hoặc N/A>
- [ ] `docs/KPI_DEFINITIONS.md` — <lý do hoặc N/A>
- [ ] `docs/ARCHITECTURE.md` — <lý do hoặc N/A>
- [ ] `docs/PACKAGING.md` — <lý do hoặc N/A>
- [ ] `docs/IMPLEMENTATION_PLAN.md` — <lý do hoặc N/A>
- [ ] Tìm statement cũ mâu thuẫn với hành vi mới.

## 12. Risks, assumptions và decisions

### Risks

| Risk | Likelihood/impact | Mitigation | Detection/rollback |
| --- | --- | --- | --- |
|  |  |  |  |

### Assumptions

| ID | Assumption | Cách xác nhận | Nếu sai thì ảnh hưởng gì |
| --- | --- | --- | --- |
| ASM-001 |  |  |  |

### Decisions

| ID | Decision | Owner/date | Rationale |
| --- | --- | --- | --- |
| DEC-001 |  |  |  |

### Open questions

| ID | Blocking? | Question | Owner | Resolution |
| --- | --- | --- | --- | --- |
| Q-001 | Yes/No |  | user |  |

## 13. Copilot eligibility boundary

### Có thể giao Copilot sau QA

- <Ví dụ patch hẹp đã có expected/repro; hoặc `None identified`>

### Bắt buộc quay lại Codex/Antigravity

- <Schema/business rule/cross-layer/design decisions cụ thể của task này>

## 14. QA defects

| ID | Status | Expected | Actual | Repro/evidence | Owner | Resolution/test |
| --- | --- | --- | --- | --- | --- | --- |
| BUG-001 | Open/Fixed/Verified |  |  |  | copilot/codex |  |

## 15. Implementation deviations

| ID | Planned | Actual | Lý do | Approval/impact |
| --- | --- | --- | --- | --- |
| DEV-001 |  |  |  |  |

## 16. Implementation report

> Codex điền khi bàn giao.

- Summary:
- Files changed:
- Tests added/updated:
- Data/migration impact:
- Docs updated:
- Unverified items:
- Follow-up:

## 17. Acceptance checklist

- [ ] AC-001 — <evidence link/name>
- [ ] Tất cả requirement Must có acceptance criterion.
- [ ] Không có open question blocking.
- [ ] Không có QA defect Open.
- [ ] Definition of Done trong workflow cộng tác đã đạt.

## 18. Handoff log

| Timestamp | From | To | Status | Summary | Git status/files | Verification | Next action |
| --- | --- | --- | --- | --- | --- | --- | --- |
| YYYY-MM-DD HH:mm TZ | antigravity | user | AWAITING_APPROVAL | <Nội dung cần duyệt> | Plan only | Planning self-review | User review |

## 19. Planning self-review

- [ ] Đã đọc code, test và tài liệu liên quan; Evidence không dựa trên suy đoán.
- [ ] In scope/Out of scope và non-goals không mâu thuẫn.
- [ ] Requirement, file map, implementation steps, tests và AC truy vết được.
- [ ] UI states và data/migration được mô tả hoặc có `N/A` hợp lý.
- [ ] Rủi ro, rollback, cancellation và compatibility đã được xem xét.
- [ ] Mọi câu hỏi blocking đều được giải quyết trước `READY_FOR_CODEX`.
- [ ] Plan kết thúc ở `AWAITING_APPROVAL`; Antigravity không tự duyệt.
