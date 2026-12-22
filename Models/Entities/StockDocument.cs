using System;
using System.Collections.Generic;

namespace GenTireBarcode.Models.Entities;

public partial class StockDocument
{
    public long DocumentId { get; set; }

    public string DocumentNo { get; set; } = null!;

    public string DocumentType { get; set; } = null!;

    public string? SourceType { get; set; }

    public int CompanyId { get; set; }

    public int WarehouseId { get; set; }

    public string? ReferenceNo { get; set; }

    public DateTime DocumentDate { get; set; }

    public string DocumentStatus { get; set; } = null!;

    public string CreatedBy { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public string? PostedBy { get; set; }

    public DateTime? PostedAt { get; set; }

    public virtual Company Company { get; set; } = null!;

    public virtual ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();

    public virtual Warehouse Warehouse { get; set; } = null!;
}
