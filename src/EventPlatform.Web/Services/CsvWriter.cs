using System.Text;

namespace EventPlatform.Web.Services;

public static class CsvWriter
{
    /// <summary>UTF-8 with a byte-order mark, so Excel shows non-English names correctly.</summary>
    public static byte[] Write(IEnumerable<IEnumerable<string?>> rows)
    {
        var csv = new StringBuilder();
        foreach (var row in rows)
            csv.AppendJoin(',', row.Select(Escape)).Append("\r\n");
        return [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(csv.ToString())];
    }

    public static string Escape(string? value)
    {
        value ??= "";
        // Excel runs cells that start with these characters as formulas. Participants type this data,
        // so neutralise it, but leave plain numbers such as +91 98765 43210 alone.
        var isNumberLike = value.All(c => char.IsAsciiDigit(c) || c is '+' or '-' or ' ' or '.' or '(' or ')');
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0]) && !isNumberLike) value = "'" + value;
        return value.AsSpan().ContainsAny(",\"\r\n") ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }
}
