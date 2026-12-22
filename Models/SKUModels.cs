using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace GenTireBarcode.Models
{
    public sealed class SKUCreateModel
    {
        [Display(Name = "รหัส SKU")]
        [Required(ErrorMessage = "กรุณากรอกรหัส SKU"), StringLength(50)]
        public string? SkuCode { get; set; }

        [Display(Name = "รายละเอียดสินค้า")]
        [Required(ErrorMessage = "กรุณากรอกรายละเอียดสินค้า"), StringLength(250)]
        public string? ProductName { get; set; }

        [Display(Name = "แบรนด์")]
        [Required(ErrorMessage = "กรุณาเลือกแบรนด์")]
        public int? BrandId { get; set; }

        [Display(Name = "ไซส์")]
        [Required(ErrorMessage = "กรุณากรอกไซส์"), StringLength(50)]
        public string? TireSize { get; set; }

        [Display(Name = "Pattern")]
        [Required(ErrorMessage = "กรุณากรอก Pattern"), StringLength(100)]
        public string? Pattern { get; set; }

        [BindNever]
        public List<SelectListItem> Brands { get; set; } = new();

        [BindNever]
        public List<string> Sizes { get; set; } = new();

        [BindNever]
        public List<string> Patterns { get; set; } = new();
    }

    public sealed record SkuListViewModel(
        long SkuId,
        string SkuCode,
        string ProductName,
        string BrandName,
        string TireSize,
        string Pattern,
        bool IsActive
    );
}
