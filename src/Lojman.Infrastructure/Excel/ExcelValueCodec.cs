using System.Globalization;

namespace Lojman.Infrastructure.Excel;

/// <summary>Türkçe kültürde tarih/ondalık okuma-yazma; boş ≠ 0.</summary>
internal static class ExcelValueCodec
{
    public static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static void WriteText(ClosedXML.Excel.IXLCell cell, string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            cell.Clear();
            return;
        }
        cell.Value = value;
        cell.Style.NumberFormat.Format = "@";
    }

    public static void WriteId(ClosedXML.Excel.IXLCell cell, string? id) => WriteText(cell, id);

    public static void WriteGuid(ClosedXML.Excel.IXLCell cell, Guid? id)
    {
        if (id is null || id == Guid.Empty)
        {
            cell.Clear();
            return;
        }
        WriteText(cell, id.Value.ToString("D"));
    }

    public static void WriteBool(ClosedXML.Excel.IXLCell cell, bool value) =>
        WriteText(cell, value ? "Evet" : "Hayır");

    public static void WriteEnum<T>(ClosedXML.Excel.IXLCell cell, T value) where T : struct, Enum =>
        WriteText(cell, value.ToString());

    public static void WriteEnum<T>(ClosedXML.Excel.IXLCell cell, T? value) where T : struct, Enum
    {
        if (value is null)
        {
            cell.Clear();
            return;
        }
        WriteText(cell, value.Value.ToString());
    }

    public static void WriteInt(ClosedXML.Excel.IXLCell cell, int? value)
    {
        if (value is null)
        {
            cell.Clear();
            return;
        }
        cell.Value = value.Value;
    }

    public static void WriteDecimal(ClosedXML.Excel.IXLCell cell, decimal? value)
    {
        if (value is null)
        {
            cell.Clear();
            return;
        }
        // Metin olarak yaz — Türkçe ondalık ayracı korunur, formül yok
        WriteText(cell, value.Value.ToString(Tr));
    }

    public static void WriteDateOnly(ClosedXML.Excel.IXLCell cell, DateOnly? value)
    {
        if (value is null)
        {
            cell.Clear();
            return;
        }
        WriteText(cell, value.Value.ToString("dd.MM.yyyy", Tr));
    }

    public static void WriteDateTime(ClosedXML.Excel.IXLCell cell, DateTime? value)
    {
        if (value is null)
        {
            cell.Clear();
            return;
        }
        WriteText(cell, value.Value.ToString("dd.MM.yyyy HH:mm:ss", Tr));
    }

    public static string? ReadText(ClosedXML.Excel.IXLCell cell)
    {
        if (cell.IsEmpty() || cell.Value.IsBlank)
            return null;
        if (cell.DataType == ClosedXML.Excel.XLDataType.Text)
        {
            var t = cell.GetString();
            return string.IsNullOrWhiteSpace(t) ? null : t;
        }
        if (cell.DataType == ClosedXML.Excel.XLDataType.Number)
        {
            // Sicil gibi alanlarda baştaki sıfır kaybını önlemek için
            // sayı gelirse genel format; çağıran metin bekliyorsa ToString
            var n = cell.GetDouble();
            if (Math.Abs(n - Math.Truncate(n)) < double.Epsilon)
                return ((long)n).ToString(CultureInfo.InvariantCulture);
            return n.ToString(Tr);
        }
        if (cell.DataType == ClosedXML.Excel.XLDataType.DateTime)
            return cell.GetDateTime().ToString("dd.MM.yyyy HH:mm:ss", Tr);
        if (cell.DataType == ClosedXML.Excel.XLDataType.Boolean)
            return cell.GetBoolean() ? "Evet" : "Hayır";
        var s = cell.GetFormattedString();
        return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    }

    /// <summary>Sicil vb. için: sayı hücresinde bile mümkünse metin tercih edilir.</summary>
    public static string ReadSicil(ClosedXML.Excel.IXLCell cell)
    {
        if (cell.IsEmpty() || cell.Value.IsBlank)
            return "";
        if (cell.DataType == ClosedXML.Excel.XLDataType.Text)
            return cell.GetString() ?? "";
        // Sayı olarak kaydedilmişse baştaki sıfırlar kaybolmuş olabilir
        return ReadText(cell) ?? "";
    }

    public static Guid? ReadGuid(ClosedXML.Excel.IXLCell cell)
    {
        var t = ReadText(cell);
        if (string.IsNullOrWhiteSpace(t)) return null;
        return Guid.TryParse(t, out var g) ? g : null;
    }

    public static int? ReadInt(ClosedXML.Excel.IXLCell cell)
    {
        if (cell.IsEmpty() || cell.Value.IsBlank) return null;
        if (cell.DataType == ClosedXML.Excel.XLDataType.Number)
            return (int)Math.Round(cell.GetDouble(), MidpointRounding.AwayFromZero);
        var t = ReadText(cell);
        if (string.IsNullOrWhiteSpace(t)) return null;
        if (int.TryParse(t, NumberStyles.Integer, Tr, out var i)) return i;
        if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out i)) return i;
        return null;
    }

    public static decimal? ReadDecimal(ClosedXML.Excel.IXLCell cell)
    {
        if (cell.IsEmpty() || cell.Value.IsBlank) return null;
        if (cell.DataType == ClosedXML.Excel.XLDataType.Number)
            return (decimal)cell.GetDouble();
        var t = ReadText(cell);
        if (string.IsNullOrWhiteSpace(t)) return null;
        if (decimal.TryParse(t, NumberStyles.Number, Tr, out var d)) return d;
        if (decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out d)) return d;
        // "1.234,56" veya "1234,56"
        var normalized = t.Replace(" ", "");
        if (decimal.TryParse(normalized, NumberStyles.Number, Tr, out d)) return d;
        return null;
    }

    public static DateOnly? ReadDateOnly(ClosedXML.Excel.IXLCell cell)
    {
        if (cell.IsEmpty() || cell.Value.IsBlank) return null;
        if (cell.DataType == ClosedXML.Excel.XLDataType.DateTime)
            return DateOnly.FromDateTime(cell.GetDateTime());
        if (cell.DataType == ClosedXML.Excel.XLDataType.Number)
        {
            try { return DateOnly.FromDateTime(cell.GetDateTime()); }
            catch { /* ignore */ }
        }
        var t = ReadText(cell);
        if (string.IsNullOrWhiteSpace(t)) return null;
        if (DateOnly.TryParse(t, Tr, DateTimeStyles.None, out var d)) return d;
        if (DateTime.TryParse(t, Tr, DateTimeStyles.None, out var dt)) return DateOnly.FromDateTime(dt);
        if (DateOnly.TryParse(t, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return d;
        return null;
    }

    public static DateTime? ReadDateTime(ClosedXML.Excel.IXLCell cell)
    {
        if (cell.IsEmpty() || cell.Value.IsBlank) return null;
        if (cell.DataType == ClosedXML.Excel.XLDataType.DateTime)
            return cell.GetDateTime();
        var t = ReadText(cell);
        if (string.IsNullOrWhiteSpace(t)) return null;
        if (DateTime.TryParse(t, Tr, DateTimeStyles.None, out var dt)) return dt;
        if (DateTime.TryParse(t, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)) return dt;
        return null;
    }

    public static bool? ReadBool(ClosedXML.Excel.IXLCell cell)
    {
        var t = ReadText(cell);
        if (string.IsNullOrWhiteSpace(t)) return null;
        if (t.Equals("Evet", StringComparison.OrdinalIgnoreCase) || t == "1" || t.Equals("true", StringComparison.OrdinalIgnoreCase))
            return true;
        if (t.Equals("Hayır", StringComparison.OrdinalIgnoreCase) || t.Equals("Hayir", StringComparison.OrdinalIgnoreCase) || t == "0" || t.Equals("false", StringComparison.OrdinalIgnoreCase))
            return false;
        return null;
    }

    public static T? ReadEnum<T>(ClosedXML.Excel.IXLCell cell) where T : struct, Enum
    {
        var t = ReadText(cell);
        if (string.IsNullOrWhiteSpace(t)) return null;
        if (Enum.TryParse<T>(t, ignoreCase: true, out var v)) return v;
        if (int.TryParse(t, out var n) && Enum.IsDefined(typeof(T), n))
            return (T)Enum.ToObject(typeof(T), n);
        return null;
    }
}
