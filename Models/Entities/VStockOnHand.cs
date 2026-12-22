using System;
using System.Collections.Generic;

namespace GenTireBarcode.Models.Entities;

public partial class VStockOnHand
{
    public int ProductId { get; set; }

    public string ProductCode { get; set; } = null!;

    public string? Brand { get; set; }

    public string? Pattern { get; set; }

    public string? TireSize { get; set; }

    public string ProductName { get; set; } = null!;

    public string Unit { get; set; } = null!;

    public decimal MinQty { get; set; }

    public int WarehouseId { get; set; }

    public string WarehouseCode { get; set; } = null!;

    public string WarehouseName { get; set; } = null!;

    public decimal QtyOnHand { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
