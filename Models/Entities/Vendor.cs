using System;
using System.Collections.Generic;

namespace GenTireBarcode.Models.Entities;

public partial class Vendor
{
    public int Id { get; set; }

    public string VendorName { get; set; } = null!;

    public bool IsActive { get; set; }

    public bool IsEnable { get; set; }

    public virtual ICollection<BarcodeUpload> BarcodeUploads { get; set; } = new List<BarcodeUpload>();

    public virtual ICollection<StockInReceipt> StockInReceipts { get; set; } = new List<StockInReceipt>();
}
