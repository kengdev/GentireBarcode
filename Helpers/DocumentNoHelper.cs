using System;
using System.Globalization;

namespace GenTireBarcode.Helpers;

public static class DocumentNoHelper
{
    public static string Generate(string prefix, long id, DateTimeOffset openedAt)
    {
        if (prefix != "IN" && prefix != "OUT")
            throw new ArgumentException("Invalid document prefix.", nameof(prefix));

        if (id <= 0)
            throw new ArgumentOutOfRangeException(nameof(id));

        var thailand = openedAt.ToOffset(TimeSpan.FromHours(7));
        var year = (thailand.Year + 543) % 100;
        var datePart = year.ToString("D2", CultureInfo.InvariantCulture)
            + thailand.ToString("MMdd", CultureInfo.InvariantCulture);
        var idPart = id.ToString("D4", CultureInfo.InvariantCulture);

        return $"{prefix}-{datePart}-{idPart}";
    }
}
