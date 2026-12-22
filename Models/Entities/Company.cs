using System;
using System.Collections.Generic;

namespace GenTireBarcode.Models.Entities;

public partial class Company
{
    public int CompanyId { get; set; }

    public string CompanyCode { get; set; } = null!;

    public string CompanyName { get; set; } = null!;

    public bool IsActive { get; set; }

    public virtual ICollection<BarcodeUpload> BarcodeUploads { get; set; } = new List<BarcodeUpload>();

    public virtual ICollection<StockDocument> StockDocuments { get; set; } = new List<StockDocument>();

    public virtual ICollection<StockInReceipt> StockInReceipts { get; set; } = new List<StockInReceipt>();
}
