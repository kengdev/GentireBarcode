using System;
using System.Collections.Generic;

namespace GenTireBarcode.Models.Entities;

public partial class VDocUnitSummary
{
    public int DocId { get; set; }

    public int? ProductId { get; set; }

    public string? ProductCode { get; set; }

    public string? ProductName { get; set; }

    public string? Brand { get; set; }

    public string? TireSize { get; set; }

    public int? QtyExpected { get; set; }

    public int? QtyScanned { get; set; }

    public int? QtyMissing { get; set; }

    public int? QtyExtra { get; set; }
}
