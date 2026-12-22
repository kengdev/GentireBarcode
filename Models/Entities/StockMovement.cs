using System;
using System.Collections.Generic;

namespace GenTireBarcode.Models.Entities;

public partial class StockMovement
{
    public long MovementId { get; set; }

    public long DocumentId { get; set; }

    public long InventoryId { get; set; }

    public string MovementType { get; set; } = null!;

    public short QtyChange { get; set; }

    public string PerformedBy { get; set; } = null!;

    public DateTime PerformedAt { get; set; }

    public string? Remark { get; set; }

    public virtual StockDocument Document { get; set; } = null!;

    public virtual InventoryItem Inventory { get; set; } = null!;
}
