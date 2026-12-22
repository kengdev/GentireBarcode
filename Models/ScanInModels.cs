namespace GenTireBarcode.Models
{
    public sealed record StockInScanLine(
    int SkuId, string SkuCode, string ProductName, int ExpectedQty, int ScannedQty);

    public sealed record StockInScanPage(
        long ReceiptId,
        string DocumentNo,
        bool IsConfirmed,
        int? SelectedSkuId,
        int? WarehouseId,
        string? DotCode,
        IReadOnlyList<StockInScanLine> Lines);

    public class ScanInListViewModel
    {
        public long Id { get; set; }
        public string DocumentNo { get; set; } = string.Empty;
        public string ReceiveDate { get; set; }
        public string VendorName { get; set; } = string.Empty;
        public string? DoNo { get; set; }
        public int TotalQty { get; set; }
        public int ReceivedQty { get; set; }
        public bool IsConfirm { get; set; }

        public string StatusText => ReceivedQty == 0 ? "เปิดใบแล้ว" : "กำลังรับ";
        public string ScanButtonText => ReceivedQty == 0 ? "เริ่มสแกน" : "สแกนต่อ";
    }
}
