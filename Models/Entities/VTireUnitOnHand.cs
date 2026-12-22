using System;
using System.Collections.Generic;

namespace GenTireBarcode.Models.Entities;

public partial class VTireUnitOnHand
{
    public int TireUnitId { get; set; }

    public string BarcodeRaw { get; set; } = null!;

    public string BarcodeKey { get; set; } = null!;

    public string? DotCode { get; set; }

    public int ProductId { get; set; }

    public string ProductCode { get; set; } = null!;

    public string ProductName { get; set; } = null!;

    public string? Brand { get; set; }

    public string? Pattern { get; set; }

    public string? TireSize { get; set; }

    public int WarehouseId { get; set; }

    public string WarehouseCode { get; set; } = null!;

    public DateTime? ReceivedAt { get; set; }

    public string? ReceiveDocNo { get; set; }

    public string? PartnerName { get; set; }

    public string? RefNo { get; set; }

    public int? MfgYear { get; set; }

    public int? MfgWeek { get; set; }

    public int? AgeMonths { get; set; }
}
