using System;
using System.Collections.Generic;

namespace GenTireBarcode.Models.Entities;

public partial class StockInReceipt
{
    public long ReceiptId { get; set; }

    public string DocumentNo { get; set; } = null!;

    public string DoNo { get; set; } = null!;

    public int CompanyId { get; set; }

    public int WarehouseId { get; set; }

    public int VendorId { get; set; }

    public DateOnly ReceiptDate { get; set; }

    public int TotalQuantity { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? ConfirmedAtUtc { get; set; }

    public virtual Company Company { get; set; } = null!;

    public virtual ICollection<StockInReceiptLine> StockInReceiptLines { get; set; } = new List<StockInReceiptLine>();

    public virtual Vendor Vendor { get; set; } = null!;

    public virtual Warehouse Warehouse { get; set; } = null!;
}
