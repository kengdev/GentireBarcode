namespace GenTireBarcode.Models
{
    public class ScanOutListViewModel
    {
        public long Id { get; set; }

        public string DocumentNo { get; set; } = "";

        public string ReferenceNo { get; set; } = "";

        public int IssuedQty { get; set; }
        public string DocumentDate { get; set; }

        public string Status { get; set; } = "";

        public string StatusText { get; set; } = "";

        public bool IsConfirm { get; set; }
    }

    public class ScanOutPageViewModel
    {
        public long? DocumentId { get; set; }
        public string DocumentNo { get; set; } = "";
        public string ReferenceNo { get; set; } = "";
        public string Status { get; set; } = "";
        public int Count { get; set; }
        public List<ScanOutRow> Recent { get; set; } = new();
        public List<ScanOutOpenDocument> OpenDocuments { get; set; } = new();
        public string? Error { get; set; }
    }

    public class ScanOutRow
    {
        public string Barcode { get; set; } = "";
        public string? Description { get; set; }
        public string? ProductCode { get; set; }
        public string? CompanyName { get; set; }
        public DateTime ScannedAt { get; set; }
    }

    public class ScanOutOpenDocument
    {
        public long DocumentId { get; set; }
        public string DocumentNo { get; set; } = "";
        public string? ReferenceNo { get; set; }
        public int Count { get; set; }
    }
}
