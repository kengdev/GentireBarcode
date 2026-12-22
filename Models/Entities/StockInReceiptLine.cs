using System;
using System.Collections.Generic;

namespace GenTireBarcode.Models.Entities;

public partial class StockInReceiptLine
{
    public long ReceiptId { get; set; }

    public int SkuId { get; set; }

    public int ExpectedQty { get; set; }

    public virtual StockInReceipt Receipt { get; set; } = null!;

    public virtual SkuMaster Sku { get; set; } = null!;

    public virtual ICollection<StockInScan> StockInScans { get; set; } = new List<StockInScan>();
}
