using System;
using System.Collections.Generic;

namespace GenTireBarcode.Models.Entities;

public partial class Warehouse
{
    public int WarehouseId { get; set; }

    public string WarehouseCode { get; set; } = null!;

    public string WarehouseName { get; set; } = null!;

    public bool IsActive { get; set; }

    public virtual ICollection<BarcodeUpload> BarcodeUploads { get; set; } = new List<BarcodeUpload>();

    public virtual ICollection<InventoryItem> InventoryItems { get; set; } = new List<InventoryItem>();

    public virtual ICollection<StockDocument> StockDocuments { get; set; } = new List<StockDocument>();

    public virtual ICollection<StockInReceipt> StockInReceipts { get; set; } = new List<StockInReceipt>();
}
