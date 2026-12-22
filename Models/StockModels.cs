using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace GenTireBarcode.Models
{
    public sealed class CreateStockInViewModel
    {
        [Display(Name = "เลขที่เอกสาร")]
        [Required(ErrorMessage = "กรุณากรอกเลขที่เอกสาร")]
        [StringLength(100)]
        public string? DoNo { get; set; }

        [Display(Name = "Vendor")]
        [Required(ErrorMessage = "กรุณากรอกบริษัท")]
        public int Vendor { get; set; }

        [Display(Name = "วันที่รับสินค้า")]
        [Required(ErrorMessage = "กรุณากรอกวันที่รับสินค้า")]
        public DateOnly? ReceiveDate { get; set; }

        [Display(Name = "จำนวนสินค้า")]
        [Required(ErrorMessage = "กรุณากรอกจำนวนสินค้าทั้งหมด")]
        public int TotalQuantity{ get; set; }

        public int? WarehouseId { get; set; }

        [BindNever]
        public List<SelectListItem> SkuOptions { get; set; } = new();
    }
}
