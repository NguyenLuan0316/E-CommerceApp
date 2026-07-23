using ClosedXML.Excel;
using System.Globalization;

var path = args.FirstOrDefault() ?? throw new ArgumentException("Cần đường dẫn .xlsx");
using var workbook = new XLWorkbook(path);
Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine($"Workbook: {Path.GetFileName(path)} | Sheets: {workbook.Worksheets.Count}");

foreach (var sheet in workbook.Worksheets)
{
    var range = sheet.RangeUsed();
    var rows = range is null ? 0 : range.RowCount() - 1;
    var columns = range?.ColumnCount() ?? 0;
    Console.WriteLine($"[{sheet.Position}] {sheet.Name}: {rows} data rows, {columns} columns");
    if (range is not null)
        Console.WriteLine("  Headers: " + string.Join(" | ", range.FirstRow().Cells().Select(c => c.GetFormattedString(CultureInfo.InvariantCulture))));
}
