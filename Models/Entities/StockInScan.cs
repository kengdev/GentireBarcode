using System;
using System.Collections.Generic;

namespace GenTireBarcode.Models.Entities;

public partial class StockInScan
{
    public long ScanId { get; set; }

    public long ReceiptId { get; set; }

    public int SkuId { get; set; }

    public string Barcode { get; set; } = null!;

    public string? DotCode { get; set; }

    public DateTime ScannedAtUtc { get; set; }

    public virtual StockInReceiptLine StockInReceiptLine { get; set; } = null!;
}
