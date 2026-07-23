using ClosedXML.Excel;
using EcommerceAnalytics.Application;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EcommerceAnalytics.Infrastructure;

public sealed partial class ClosedXmlWorkbookAnalyzer : IWorkbookAnalyzer
{
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");
    private const string PreferredSheet = "Sản Phẩm Hiệu Quả Tốt";

    public async Task<WorkbookPreview> AnalyzeAsync(string filePath, ImportOptions options, IProgress<ImportProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        if (!string.Equals(Path.GetExtension(filePath), ".xlsx", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Chỉ chấp nhận file .xlsx.");
        var info = new FileInfo(filePath);
        if (!info.Exists) throw new FileNotFoundException("Không tìm thấy file Excel.", filePath);
        if (info.Length > options.MaximumFileBytes) throw new InvalidDataException($"File vượt giới hạn {options.MaximumFileBytes:N0} byte.");

        return await Task.Run(async () =>
        {
            progress?.Report(new(5, "Đang kiểm tra file và tính mã SHA-256..."));
            var hash = await ComputeHashAsync(filePath, cancellationToken);
            using var workbook = new XLWorkbook(filePath);
            var sheets = new List<SheetPreview>();
            var allRows = new List<ParsedRawRow>();
            var candidates = new List<string>();
            var warnings = new List<string>();
            var totalSheets = workbook.Worksheets.Count;
            var sheetIndex = 0;

            foreach (var worksheet in workbook.Worksheets)
            {
                cancellationToken.ThrowIfCancellationRequested();
                sheetIndex++;
                var used = worksheet.RangeUsed();
                if (used is null)
                {
                    sheets.Add(new(worksheet.Name, 0, 0, false, 0, 0));
                    continue;
                }

                var headers = used.FirstRow().Cells().Select(CellText).ToList();
                var headerMap = ExcelHeaders.Map(headers);
                var hasRequired = ExcelHeaders.Required.All(headerMap.ContainsKey);
                if (hasRequired) candidates.Add(worksheet.Name);
                var dataRowCount = used.RowCount() - 1;
                if (dataRowCount > options.MaximumRowsPerSheet)
                    throw new InvalidDataException($"Sheet '{worksheet.Name}' vượt giới hạn {options.MaximumRowsPerSheet:N0} dòng.");

                var canonical = 0;
                var variants = 0;
                foreach (var row in used.RowsUsed().Skip(1))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var raw = new Dictionary<string, string?>(StringComparer.Ordinal);
                    for (var i = 0; i < headers.Count; i++)
                        raw[UniqueHeader(headers[i], i, raw)] = CellText(row.Cell(i + 1));

                    string? Get(string key) => headerMap.TryGetValue(key, out var index) ? CellText(row.Cell(index + 1)) : null;
                    var productCode = ExcelValueParser.Identifier(Get(ExcelHeaders.ProductCode));
                    var variant = ExcelValueParser.Identifier(Get(ExcelHeaders.VariantCode));
                    var isCanonical = hasRequired && variant is null;
                    if (isCanonical) canonical++; else if (hasRequired) variants++;

                    try
                    {
                        allRows.Add(new ParsedRawRow(
                            worksheet.Name,
                            row.RowNumber(),
                            productCode,
                            Get(ExcelHeaders.ProductName)?.Trim(),
                            variant,
                            isCanonical,
                            JsonSerializer.Serialize(raw),
                            hasRequired ? ExcelValueParser.Vnd(Get(ExcelHeaders.Revenue)) : null,
                            hasRequired ? ExcelValueParser.Integer(Get(ExcelHeaders.Views)) : null,
                            hasRequired ? ExcelValueParser.Integer(Get(ExcelHeaders.Clicks)) : null,
                            hasRequired ? ExcelValueParser.Integer(Get(ExcelHeaders.Orders)) : null));
                    }
                    catch (FormatException ex)
                    {
                        throw new InvalidDataException($"Sheet '{worksheet.Name}', dòng {row.RowNumber()}: {ex.Message}", ex);
                    }
                }
                sheets.Add(new(worksheet.Name, dataRowCount, headers.Count, hasRequired, canonical, variants));
                progress?.Report(new(10 + (sheetIndex * 70 / Math.Max(1, totalSheets)), $"Đã đọc sheet {worksheet.Name}"));
            }

            if (candidates.Count == 0) throw new InvalidDataException("Không có sheet nào chứa đủ tập header KPI bắt buộc.");
            var source = candidates.FirstOrDefault(x => string.Equals(x, PreferredSheet, StringComparison.OrdinalIgnoreCase)) ?? candidates[0];
            var sourceCodes = allRows.Where(x => x.SheetName == source && !string.IsNullOrWhiteSpace(x.ProductCode)).GroupBy(x => x.ProductCode!, StringComparer.Ordinal);
            foreach (var group in sourceCodes.Where(x => !x.Any(r => r.IsCanonicalProductRow)))
                warnings.Add($"Sản phẩm {group.Key} không có dòng tổng và sẽ bị loại khỏi KPI.");

            var dates = ParseDates(info.Name);
            progress?.Report(new(100, "Phân tích hoàn tất."));
            return new WorkbookPreview
            {
                FilePath = info.FullName,
                FileName = info.Name,
                FileHashSha256 = hash,
                PeriodStart = dates.Start,
                PeriodEnd = dates.End,
                Sheets = sheets,
                AllRows = allRows,
                CandidateSourceSheets = candidates,
                SourceSheetName = source,
                Warnings = warnings
            };
        }, cancellationToken);
    }

    private static string CellText(IXLCell cell) => cell.GetFormattedString(Vietnamese).Trim();

    private static string UniqueHeader(string header, int index, IReadOnlyDictionary<string, string?> existing)
    {
        var candidate = string.IsNullOrWhiteSpace(header) ? $"Column{index + 1}" : header.Trim();
        return existing.ContainsKey(candidate) ? $"{candidate}#{index + 1}" : candidate;
    }

    private static async Task<string> ComputeHashAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
        var bytes = await SHA256.HashDataAsync(stream, cancellationToken);
        return Convert.ToHexString(bytes);
    }

    public static (DateOnly? Start, DateOnly? End) ParseDates(string fileName)
    {
        var match = DateRangeRegex().Match(fileName);
        if (!match.Success) return (null, null);
        return DateOnly.TryParseExact(match.Groups[1].Value, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start)
            && DateOnly.TryParseExact(match.Groups[2].Value, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var end)
            ? (start, end) : (null, null);
    }

    [GeneratedRegex(@"\.(\d{8})_(\d{8})\.xlsx$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DateRangeRegex();
}
