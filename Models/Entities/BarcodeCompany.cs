using System;
using System.Collections.Generic;

namespace GenTireBarcode.Models.Entities;

public partial class BarcodeCompany
{
    public int CompanyId { get; set; }

    public string CompanyCode { get; set; } = null!;

    public string CompanyName { get; set; } = null!;

    public string IntakeMode { get; set; } = null!;

    public string? BarcodeRuleCode { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<InventoryItem> InventoryItems { get; set; } = new List<InventoryItem>();
}
