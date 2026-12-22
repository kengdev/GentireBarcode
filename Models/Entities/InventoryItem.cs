using System;
using System.Collections.Generic;

namespace GenTireBarcode.Models.Entities;

public partial class InventoryItem
{
    public long InventoryId { get; set; }

    public string Barcode { get; set; } = null!;

    public int CompanyId { get; set; }

    public int WarehouseId { get; set; }

    public string? ProductCode { get; set; }

    public string? Brand { get; set; }

    public string? Model { get; set; }

    public string? TireSize { get; set; }

    public string? DotCode { get; set; }

    public string? Description { get; set; }

    public string SourceType { get; set; } = null!;

    public long? UploadDetailId { get; set; }

    public string StockStatus { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVer { get; set; } = null!;

    public virtual BarcodeCompany Company { get; set; } = null!;

    public virtual ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();

    public virtual BarcodeUploadDetail? UploadDetail { get; set; }

    public virtual Warehouse Warehouse { get; set; } = null!;
}
