using ClosedXML.Excel;

namespace Lojman.Infrastructure.Excel;

internal sealed class SheetTable
{
    private readonly IXLWorksheet _ws;
    private readonly Dictionary<string, int> _cols;

    public SheetTable(IXLWorksheet ws)
    {
        _ws = ws;
        _cols = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
        for (var c = 1; c <= lastCol; c++)
        {
            var h = ws.Cell(1, c).GetString()?.Trim();
            if (!string.IsNullOrEmpty(h) && !_cols.ContainsKey(h))
                _cols[h] = c;
        }
    }

    public static SheetTable Create(XLWorkbook wb, string name, params string[] headers)
    {
        var ws = wb.Worksheets.FirstOrDefault(w => w.Name == name) ?? wb.AddWorksheet(name);
        ws.Clear();
        for (var i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.NumberFormat.Format = "@";
        }
        return new SheetTable(ws);
    }

    public static SheetTable OpenOrEmpty(XLWorkbook wb, string name)
    {
        var ws = wb.Worksheets.FirstOrDefault(w => w.Name == name);
        if (ws is null)
            return new SheetTable(wb.AddWorksheet(name));
        return new SheetTable(ws);
    }

    public IXLWorksheet Worksheet => _ws;

    public int RowCount
    {
        get
        {
            var last = _ws.LastRowUsed()?.RowNumber() ?? 1;
            return Math.Max(0, last - 1);
        }
    }

    public IXLCell Cell(int dataRowIndex, string header)
    {
        if (!_cols.TryGetValue(header, out var col))
            throw new InvalidOperationException($"Sütun yok: {header} ({_ws.Name})");
        return _ws.Cell(dataRowIndex + 2, col); // 0-based data rows, row 1 = header
    }

    public IXLCell? TryCell(int dataRowIndex, string header)
    {
        if (!_cols.TryGetValue(header, out var col)) return null;
        return _ws.Cell(dataRowIndex + 2, col);
    }

    public bool HasColumn(string header) => _cols.ContainsKey(header);
}
