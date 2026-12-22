using System;
using System.Collections.Generic;

namespace GenTireBarcode.Models.Entities;

public partial class SkuMaster
{
    public int SkuId { get; set; }

    public string SkuCode { get; set; } = null!;

    public string ProductName { get; set; } = null!;

    public int BrandId { get; set; }

    public string TireSize { get; set; } = null!;

    public string Pattern { get; set; } = null!;

    public bool IsActive { get; set; }

    public bool IsEnable { get; set; }

    public virtual Brand Brand { get; set; } = null!;

    public virtual ICollection<StockInReceiptLine> StockInReceiptLines { get; set; } = new List<StockInReceiptLine>();
}
