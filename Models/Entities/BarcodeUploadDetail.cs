using System;
using System.Collections.Generic;

namespace GenTireBarcode.Models.Entities;

public partial class BarcodeUploadDetail
{
    public long DetailId { get; set; }

    public long UploadId { get; set; }

    public int RowNumber { get; set; }

    public string Barcode { get; set; } = null!;

    public string? LoadId { get; set; }

    public string? Scantime { get; set; }

    public string? Item { get; set; }

    public string? Descr { get; set; }

    public string? DoNumber { get; set; }

    public string? Operator { get; set; }

    public string? Sn { get; set; }

    public int Qty { get; set; }

    public virtual ICollection<InventoryItem> InventoryItems { get; set; } = new List<InventoryItem>();

    public virtual BarcodeUpload Upload { get; set; } = null!;
}
