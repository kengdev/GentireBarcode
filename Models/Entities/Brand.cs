using System;
using System.Collections.Generic;

namespace GenTireBarcode.Models.Entities;

public partial class Brand
{
    public int BrandId { get; set; }

    public string BrandName { get; set; } = null!;

    public bool IsActive { get; set; }

    public virtual ICollection<SkuMaster> SkuMasters { get; set; } = new List<SkuMaster>();
}
