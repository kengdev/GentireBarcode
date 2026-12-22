using System;
using System.Collections.Generic;

namespace GenTireBarcode.Models.Entities;

public partial class BarcodeUpload
{
    public long UploadId { get; set; }

    public string FileName { get; set; } = null!;

    public int TotalRows { get; set; }

    public int TotalQty { get; set; }

    public DateTime ImportedAt { get; set; }

    public string ImportedBy { get; set; } = null!;

    public int VendorId { get; set; }

    public int CompanyId { get; set; }

    public int WarehouseId { get; set; }

    public long DocumentId { get; set; }

    public string UploadStatus { get; set; } = null!;

    public DateTime? PostedAt { get; set; }

    public string? PostedBy { get; set; }

    public virtual ICollection<BarcodeUploadDetail> BarcodeUploadDetails { get; set; } = new List<BarcodeUploadDetail>();

    public virtual Company Company { get; set; } = null!;

    public virtual Vendor Vendor { get; set; } = null!;

    public virtual Warehouse Warehouse { get; set; } = null!;
}
