---
name: ecommerce-analytics-maintenance
description: Maintain and extend the Ecommerce Analytics .NET/Avalonia repository safely. Use for changes to Excel report processing, product catalog import, KPI calculations, SQLite/EF Core persistence, dashboard/product/history UI, tests, packaging, or project documentation in this repository.
---

# Ecommerce Analytics Maintenance

## Start every task

1. Work from the repository root.
2. Read `docs/AI_PROJECT_GUIDE.md` completely before changing files.
3. If `.codegraph/` exists, use CodeGraph before text search when locating or understanding code.
4. Read only the relevant domain documents: `docs/EXCEL_IMPORT_RULES.md`, `docs/KPI_DEFINITIONS.md`, `docs/ARCHITECTURE.md`, or `docs/PACKAGING.md`.
5. Preserve unrelated user changes and use `apply_patch` for manual edits.

## Preserve business invariants

- Treat product/SKU codes as strings and preserve leading zeroes.
- Use only a valid source sheet, preferring `Sản Phẩm Hiệu Quả Tốt`; treat only rows with blank or `-` variant code as canonical.
- Preserve every workbook column in `RawImportRow.RawColumnsJson`.
- Keep missing metrics nullable; never silently convert missing values to zero. Recalculate rate KPIs from aggregated numerators and denominators.
- Process every submission from `Nhập và xử lý dữ liệu`, including identical file hashes and periods. Create a new batch/raw history each time, mark the previous completed same-period batch `Replaced`, and make the newest snapshot set effective.
- Treat every processing submission as an immutable calculation batch. Persist its own KPI summary and frozen product-calculation details; never recompute historical batches from current product selection.
- Default the dashboard to the latest successful batch. History and dashboard must read the same stored summary/detail for a selected batch; keep raw JSON in a separate technical-data area.
- Keep product-catalog import separate: upsert by product code and preserve display name, note, calculation selection, and archive state for existing products.
- Run database writes in a transaction and preserve cancellation/rollback behavior.

## Maintain the UI contract

- Keep the dark dashboard design coherent with `App.axaml`: navy surfaces, purple primary actions, high-contrast text, visible hover/active states, consistent cards/forms/DataGrids.
- Show import analysis, progress, percentage, errors, and completion on the import page without navigating away automatically.
- Keep `✓ Chọn tất cả` in the calculation-column header of the product table. Apply bulk selection only to the currently filtered/visible products; do not alter archive flags.
- Verify important UI changes in the running Release application, not only by compiling XAML.
- Keep every page responsive and vertically scrollable. Do not constrain the main content with a fixed `MaxWidth`; allow horizontal scrolling only inside data tables when necessary.
- Route save success/failure through the shared bottom-right toast stack. Add success only after persistence completes and never show success for a failed save.

## Synchronize documentation

Update documentation in the same task as a material code change:

- Append a dated entry to `docs/CHANGELOG.md` for behavior, UI, schema, operations, or verification changes.
- Update `README.md` when user-facing setup or workflow changes.
- Update `docs/EXCEL_IMPORT_RULES.md` for workbook/import behavior.
- Update `docs/KPI_DEFINITIONS.md` for metric semantics or formulas.
- Update `docs/ARCHITECTURE.md` for dependencies, boundaries, persistence, or data flow.
- Update `docs/PACKAGING.md` for build/publish/distribution changes.
- Update `docs/IMPLEMENTATION_PLAN.md` when a phase or planned capability changes state.

Before handoff, search for obsolete statements that contradict the implemented behavior. Do not leave documentation describing duplicate-file blocking for the report-processing screen.

## Verify before handoff

Run in this order:

```powershell
dotnet restore EcommerceAnalytics.slnx
dotnet build EcommerceAnalytics.slnx -c Release --no-restore
dotnet test EcommerceAnalytics.slnx -c Release --no-build
```

Do not weaken golden expectations to make an importer change pass. Report build warnings/errors, test totals, direct UI checks, and any unverified platform-specific packaging step.
