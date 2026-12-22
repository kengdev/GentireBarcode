using ClosedXML.Excel;
using GenTireBarcode.Helpers;
using GenTireBarcode.Models.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Globalization;

namespace GenTireBarcode.Controllers;

// ViewModel สำหรับหน้า Upload
public sealed class BarcodeUploadPageViewModel
{
    public IFormFile? ExcelFile { get; set; }
    public int? CompanyId { get; set; }

    public int? VendorId { get; set; }

    public List<SelectListItem> Vendors { get; set; } = new();

    public List<SelectListItem> Companies { get; set; } = new();
    public List<BarcodeUploadSummary> RecentUploads { get; set; } = new();
    public List<string> Errors { get; set; } = new();
}

public sealed class BarcodeUploadSummary
{
    public long UploadId { get; set; }
    public string FileName { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public string Status { get; set; } = "";

    public int TotalRows { get; set; }
    public int TotalQty { get; set; }
    public DateTime ImportedAt { get; set; }
}

[Route("BarcodeUpload")]
public sealed class BarcodeUploadController : Controller
{
    private const long MaxFileBytes = 10 * 1024 * 1024;
    private const int MaxDataRows = 50000;
    private const int MaxErrors = 20;

    private static readonly string[] RequiredColumns =
    [
        "barcode",
        "load_id",
        "cust_name",
        "cust_city",
        "scantime",
        "item",
        "descr",
        "do_number",
        "operator",
        "SN",
        "qty"
    ];

    private readonly DbGenTireContext _db;
    private readonly ILogger<BarcodeUploadController> _logger;

    public BarcodeUploadController(
        DbGenTireContext db,
        ILogger<BarcodeUploadController> logger)
    {
        _db = db;
        _logger = logger;
    }

    // ============================================
    // GET: /BarcodeUpload
    // ============================================

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var model = new BarcodeUploadPageViewModel();

        await PopulatePageAsync(model, ct);

        return View(model);
    }

    // ============================================
    // POST: /BarcodeUpload
    // Upload Excel
    // ============================================

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxFileBytes + 1024 * 1024)]
    public async Task<IActionResult> Index(
    BarcodeUploadPageViewModel model,
    [FromServices] IConfiguration configuration,
    CancellationToken ct)
    {
        async Task<IActionResult> InvalidAsync(string? message = null)
        {
            if (message is not null)
                model.Errors.Add(message);

            await PopulatePageAsync(model, ct);
            return View(model);
        }

        if (model.VendorId is not int vendorId || vendorId <= 0)
            return await InvalidAsync("กรุณาเลือกผู้ส่งสินค้า");

        var file = model.ExcelFile;

        if (file is null || file.Length == 0)
            return await InvalidAsync("กรุณาเลือกไฟล์ Excel (.xlsx)");

        if (!string.Equals(
                Path.GetExtension(file.FileName),
                ".xlsx",
                StringComparison.OrdinalIgnoreCase))
        {
            return await InvalidAsync("รองรับเฉพาะไฟล์ .xlsx");
        }

        if (file.Length > MaxFileBytes)
            return await InvalidAsync("ขนาดไฟล์ต้องไม่เกิน 10 MB");

        var details = new List<BarcodeUploadDetail>();

        try
        {
            await using var stream = new MemoryStream();
            await file.CopyToAsync(stream, ct);
            stream.Position = 0;

            using var workbook = new XLWorkbook(stream);

            if (workbook.Worksheets.Count == 0)
                return await InvalidAsync("ไม่พบ Worksheet ในไฟล์");

            var sheet = workbook.Worksheet(1);
            var columns = new Dictionary<string, int>(
                StringComparer.OrdinalIgnoreCase);

            foreach (var cell in sheet.Row(1).CellsUsed())
            {
                var name = cell.GetFormattedString().Trim();

                if (name.Length > 0 &&
                    !columns.TryAdd(name, cell.Address.ColumnNumber))
                {
                    model.Errors.Add($"หัวคอลัมน์ '{name}' ซ้ำกัน");
                }
            }

            foreach (var column in RequiredColumns)
            {
                if (!columns.ContainsKey(column))
                    model.Errors.Add($"ไม่พบคอลัมน์ที่จำเป็น: {column}");
            }

            if (model.Errors.Count > 0)
                return await InvalidAsync();

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var dataRows = 0;

            foreach (var row in sheet.RowsUsed().Where(r => r.RowNumber() > 1))
            {
                if (RequiredColumns.All(name =>
                        string.IsNullOrWhiteSpace(Read(row, columns, name))))
                {
                    continue;
                }

                if (++dataRows > MaxDataRows)
                {
                    model.Errors.Add(
                        $"รองรับข้อมูลไม่เกิน {MaxDataRows:N0} แถวต่อไฟล์");
                    break;
                }

                var rowNumber = row.RowNumber();
                var rowErrors = new List<string>();
                var barcode = Read(row, columns, "barcode");
                var qtyText = Read(row, columns, "qty");

                if (barcode.Length == 0)
                {
                    rowErrors.Add($"แถว {rowNumber}: Barcode ว่าง");
                }
                else if (barcode.Length > 100)
                {
                    rowErrors.Add(
                        $"แถว {rowNumber}: Barcode ยาวเกิน 100 ตัวอักษร");
                }
                else if (!seen.Add(barcode))
                {
                    rowErrors.Add(
                        $"แถว {rowNumber}: Barcode '{barcode}' ซ้ำภายในไฟล์");
                }

                if (!int.TryParse(
                        qtyText,
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out var qty) || qty != 1)
                {
                    rowErrors.Add(
                        $"แถว {rowNumber}: qty ต้องเท่ากับ 1 สำหรับ Barcode รายเส้น");
                }

                string ReadMax(string field, int max)
                {
                    var value = Read(row, columns, field);

                    if (value.Length > max)
                    {
                        rowErrors.Add(
                            $"แถว {rowNumber}: {field} ยาวเกิน {max} ตัวอักษร");
                    }

                    return value;
                }

                var detail = new BarcodeUploadDetail
                {
                    RowNumber = rowNumber,
                    Barcode = barcode,
                    Qty = qty,
                    LoadId = NullIfBlank(ReadMax("load_id", 50)),
                    Scantime = NullIfBlank(ReadMax("scantime", 50)),
                    Item = NullIfBlank(ReadMax("item", 100)),
                    Descr = NullIfBlank(ReadMax("descr", 500)),
                    DoNumber = NullIfBlank(ReadMax("do_number", 100)),
                    Operator = NullIfBlank(ReadMax("operator", 50)),
                    Sn = NullIfBlank(ReadMax("SN", 50))
                };

                if (rowErrors.Count > 0)
                {
                    model.Errors.AddRange(
                        rowErrors.Take(Math.Max(0, MaxErrors - model.Errors.Count)));

                    if (model.Errors.Count >= MaxErrors)
                        break;

                    continue;
                }

                details.Add(detail);
            }

            if (model.Errors.Count > 0)
                return await InvalidAsync();

            if (details.Count == 0)
                return await InvalidAsync("ไฟล์ไม่มีข้อมูลยางสำหรับนำเข้า");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Cannot read uploaded Excel");

            return await InvalidAsync(
                "อ่านไฟล์ Excel ไม่สำเร็จ กรุณาตรวจสอบรูปแบบไฟล์");
        }

        var saveStage = "ตรวจสอบบริษัท ผู้ส่งสินค้า และคลัง";

        try
        {
            if (!int.TryParse(
                    configuration["BarcodeUpload:CompanyId"], out var companyId)
                || companyId <= 0
                || !int.TryParse(
                    configuration["BarcodeUpload:WarehouseId"], out var warehouseId)
                || warehouseId <= 0)
            {
                return await InvalidAsync(
                    "ยังไม่ได้ตั้งค่าบริษัทหรือคลังสำหรับรับไฟล์ Excel");
            }

            var vendorExists = await _db.Vendors
                .AsNoTracking()
                .AnyAsync(v => v.Id == vendorId, ct);

            if (!vendorExists)
                return await InvalidAsync("ไม่พบผู้ส่งสินค้าที่เลือก");

            var validCompany = await _db.BarcodeCompanies
                .AsNoTracking()
                .AnyAsync(
                    c => c.CompanyId == companyId
                         && c.IntakeMode == "FILE"
                         && c.IsActive,
                    ct);

            if (!validCompany)
            {
                return await InvalidAsync(
                    "บริษัทนี้ไม่รองรับการรับข้อมูลด้วยไฟล์ หรือถูกปิดใช้งาน");
            }

            saveStage = "เริ่ม transaction";
            await using var transaction = await _db.Database.BeginTransactionAsync(ct);

            var user = CurrentUsername();
            var openedAt = DateTimeOffset.UtcNow;

            var document = new StockDocument
            {
                DocumentNo = $"TMP-{Guid.NewGuid():N}",
                DocumentType = "IN",
                SourceType = "FILE",
                CompanyId = companyId,
                WarehouseId = warehouseId,
                DocumentStatus = "DRAFT",
                CreatedBy = user,
                DocumentDate = openedAt.ToOffset(TimeSpan.FromHours(7)).DateTime
            };

            saveStage = "สร้างใบรับเข้า DRAFT";
            _db.StockDocuments.Add(document);
            await _db.SaveChangesAsync(ct);

            var documentId = document.DocumentId;

            saveStage = "กำหนดเลขที่ใบรับเข้า";
            document.DocumentNo = DocumentNoHelper.Generate(
                "IN", documentId, openedAt);

            var originalFileName = Path.GetFileName(file.FileName);

            var upload = new BarcodeUpload
            {
                DocumentId = documentId,
                FileName = originalFileName[..Math.Min(originalFileName.Length, 255)],
                VendorId = vendorId,
                CompanyId = companyId,
                WarehouseId = warehouseId,
                TotalRows = details.Count,
                TotalQty = details.Sum(d => d.Qty),
                ImportedBy = user,
                UploadStatus = "UPLOADED"
            };

            saveStage = "บันทึกเลขที่ใบรับเข้าและหัวอัปโหลด";
            _db.BarcodeUploads.Add(upload);
            await _db.SaveChangesAsync(ct);

            var uploadId = upload.UploadId;

            saveStage = "บันทึกรายละเอียดไฟล์";
            foreach (var batch in details.Chunk(500))
            {
                foreach (var detail in batch)
                    detail.UploadId = uploadId;

                _db.BarcodeUploadDetails.AddRange(batch);
                await _db.SaveChangesAsync(ct);
                _db.ChangeTracker.Clear();
            }

            saveStage = "commit การอัปโหลด";
            await transaction.CommitAsync(ct);

            TempData["UploadSuccess"] =
                $"อัปโหลดสำเร็จ (Upload ID: {uploadId:N0}) " +
                $"{upload.TotalRows:N0} รายการ รวม {upload.TotalQty:N0} เส้น " +
                "สถานะ: รอยืนยันเข้าสต๊อก";

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(
                ex,
                "Cannot save barcode upload at {Stage}. Database error: {DatabaseError}",
                saveStage,
                ex.GetBaseException().Message);

            return await InvalidAsync(
                $"บันทึกข้อมูลไม่สำเร็จในขั้นตอน «{saveStage}» กรุณาตรวจสอบ Log");
        }
    }

    // ============================================
    // POST: /BarcodeUpload/Post/{uploadId}
    // ยืนยันรับเข้าสต๊อก
    // ============================================

    [HttpPost("Post/{uploadId:long}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PostUpload(
    long uploadId,
    CancellationToken ct)
    {
        if (uploadId <= 0)
            return BadRequest();

        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                ct);

            var upload = await _db.BarcodeUploads
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.UploadId == uploadId, ct);

            if (upload is null)
                return PostError("ไม่พบรายการ Upload");

            if (upload.UploadStatus != "UPLOADED")
                return PostError("รายการนี้ยืนยันแล้วหรือถูกยกเลิก");

            int? uploadVendorId = upload.VendorId;
            if (uploadVendorId is not int vendorId || vendorId <= 0)
                return PostError("รายการ Upload นี้ยังไม่ได้ระบุผู้ส่งสินค้า");

            int? uploadWarehouseId = upload.WarehouseId;
            if (uploadWarehouseId is not int warehouseId || warehouseId <= 0)
                return PostError("รายการ Upload นี้ยังไม่ได้ระบุคลังปลายทาง");

            var validCompany = await _db.BarcodeCompanies
                .AsNoTracking()
                .AnyAsync(
                    x => x.CompanyId == upload.CompanyId
                         && x.IntakeMode == "FILE"
                         && x.IsActive,
                    ct);

            if (!validCompany)
                return PostError("ข้อมูลบริษัทไม่ถูกต้องหรือไม่รองรับไฟล์");

            var documentId = upload.DocumentId;

            var document = await _db.StockDocuments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.DocumentId == documentId
                         && x.DocumentType == "IN"
                         && x.SourceType == "FILE",
                    ct);

            if (document is null)
                return PostError("ไม่พบเอกสารรับเข้าของไฟล์นี้");

            if (document.DocumentStatus != "DRAFT")
                return PostError("เอกสารรับเข้านี้ไม่อยู่ในสถานะรอยืนยัน");

            if (document.CompanyId != upload.CompanyId ||
                document.WarehouseId != warehouseId)
            {
                return PostError("บริษัทหรือคลังในใบรับเข้าไม่ตรงกับรายการ Upload");
            }

            var details = _db.BarcodeUploadDetails
                .AsNoTracking()
                .Where(x => x.UploadId == uploadId);

            var count = await details.CountAsync(ct);
            var totalQty = await details.SumAsync(x => (int?)x.Qty, ct) ?? 0;

            if (count == 0 ||
                count != upload.TotalRows ||
                totalQty != count ||
                totalQty != upload.TotalQty)
            {
                return PostError("จำนวนรายการใน Upload ไม่ตรงกับรายละเอียด");
            }

            var invalidDetail = await details.AnyAsync(
                x => x.Qty != 1 || x.Barcode == null || x.Barcode.Trim() == "",
                ct);

            if (invalidDetail)
                return PostError("ข้อมูล Barcode หรือ Qty ไม่ถูกต้อง");

            var duplicates = await details
                .GroupBy(x => x.Barcode)
                .AnyAsync(g => g.Count() > 1, ct);

            if (duplicates)
                return PostError("มี Barcode ซ้ำในไฟล์");

            var exists = await (
                from d in details
                join i in _db.InventoryItems.AsNoTracking()
                    on d.Barcode equals i.Barcode
                select d.DetailId
            ).AnyAsync(ct);

            if (exists)
                return PostError("Barcode บางรายการอยู่ใน Inventory แล้ว");

            var user = CurrentUsername();
            var postedAt = DateTimeOffset.UtcNow
                .ToOffset(TimeSpan.FromHours(7))
                .DateTime;

            var documentUpdated = await _db.StockDocuments
                .Where(x => x.DocumentId == documentId &&
                            x.DocumentStatus == "DRAFT")
                .ExecuteUpdateAsync(
                    s => s
                        .SetProperty(x => x.DocumentStatus, "POSTED")
                        .SetProperty(x => x.PostedBy, user)
                        .SetProperty(x => x.PostedAt, postedAt),
                    ct);

            if (documentUpdated != 1)
                return PostError("เอกสารรับเข้านี้ถูกยืนยันหรือเปลี่ยนสถานะแล้ว");

            const int batchSize = 500;
            long lastDetailId = 0;
            var insertedCount = 0;

            while (true)
            {
                var batch = await details
                    .Where(x => x.DetailId > lastDetailId)
                    .OrderBy(x => x.DetailId)
                    .Take(batchSize)
                    .ToListAsync(ct);

                if (batch.Count == 0)
                    break;

                lastDetailId = batch[^1].DetailId;

                var tires = batch.Select(d => new InventoryItem
                {
                    Barcode = d.Barcode,
                    CompanyId = upload.CompanyId,
                    WarehouseId = warehouseId,
                    ProductCode = d.Item,
                    Description = d.Descr,
                    DotCode = d.Sn,
                    SourceType = "FILE",
                    UploadDetailId = d.DetailId,
                    StockStatus = "IN_STOCK"
                }).ToList();

                _db.InventoryItems.AddRange(tires);
                await _db.SaveChangesAsync(ct);

                _db.StockMovements.AddRange(
                    tires.Select(t => new StockMovement
                    {
                        DocumentId = documentId,
                        InventoryId = t.InventoryId,
                        MovementType = "IN",
                        QtyChange = 1,
                        PerformedBy = user
                    }));

                await _db.SaveChangesAsync(ct);

                insertedCount += batch.Count;
                _db.ChangeTracker.Clear();
            }

            if (insertedCount != count)
                throw new InvalidOperationException("Inventory count mismatch");

            var uploadUpdated = await _db.BarcodeUploads
                .Where(x => x.UploadId == uploadId &&
                            x.DocumentId == documentId &&
                            x.UploadStatus == "UPLOADED")
                .ExecuteUpdateAsync(
                    s => s
                        .SetProperty(x => x.UploadStatus, "POSTED")
                        .SetProperty(x => x.PostedBy, user)
                        .SetProperty(x => x.PostedAt, postedAt),
                    ct);

            if (uploadUpdated != 1)
                throw new InvalidOperationException("Upload changed while posting");

            await tx.CommitAsync(ct);

            TempData["UploadSuccess"] =
                $"ยืนยันรับเข้าสต๊อกสำเร็จ: {document.DocumentNo}, {count:N0} เส้น";
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(
                ex,
                "DB constraint failed posting upload {UploadId}",
                uploadId);

            TempData["UploadError"] =
                "มี Barcode ซ้ำหรือข้อมูลขัดกับข้อกำหนดฐานข้อมูล " +
                "ไม่สามารถนำเข้าสต๊อกได้";
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to post upload {UploadId}", uploadId);

            TempData["UploadError"] =
                "ยืนยันเข้าสต๊อกไม่สำเร็จ กรุณาตรวจสอบ Log";
        }

        return RedirectToAction(nameof(Index));
    }

    // ============================================
    // แสดง Error เมื่อยืนยันไม่ผ่าน
    // ============================================

    private IActionResult PostError(string message)
    {
        TempData["UploadError"] = message;

        return RedirectToAction(nameof(Index));
    }

    // ============================================
    // ชื่อผู้ใช้งานปัจจุบัน
    // ============================================

    private string CurrentUsername()
    {
        var name = User.Identity?.Name;

        if (string.IsNullOrWhiteSpace(name))
            name = "anonymous";

        return name[..Math.Min(name.Length, 100)];
    }

    // ============================================
    // โหลดบริษัทและประวัติ Upload
    // ============================================

    private async Task PopulatePageAsync(
        BarcodeUploadPageViewModel model,
        CancellationToken ct)
    {
        try
        {
            model.Vendors = await _db.Vendors
                .AsNoTracking()
                .OrderBy(v => v.VendorName)
                .ThenBy(v => v.Id)
                .Select(v => new SelectListItem
                {
                    Value = v.Id.ToString(),
                    Text = v.VendorName
                })
                .ToListAsync(ct);

            model.Companies = await _db.BarcodeCompanies
                .AsNoTracking()
                .Where(x =>
                    x.IntakeMode == "FILE" &&
                    x.IsActive)
                .OrderBy(x => x.CompanyName)
                .Select(x => new SelectListItem
                {
                    Text = x.CompanyName,

                    Value = x.CompanyId.ToString()
                })
                .ToListAsync(ct);

            model.RecentUploads = await (
                from u in _db.BarcodeUploads.AsNoTracking()

                join c in _db.BarcodeCompanies.AsNoTracking()
                    on u.CompanyId equals (int?)c.CompanyId
                    into companies

                from c in companies.DefaultIfEmpty()

                orderby u.UploadId descending

                select new BarcodeUploadSummary
                {
                    UploadId = u.UploadId,

                    FileName = u.FileName,

                    CompanyName = c == null
                        ? "(ไม่ระบุบริษัท)"
                        : c.CompanyName,

                    Status = u.UploadStatus,

                    TotalRows = u.TotalRows,

                    TotalQty = u.TotalQty,

                    ImportedAt = u.ImportedAt
                }
            )
            .Take(10)
            .ToListAsync(ct);
        }
        catch (Exception ex)
            when (ex is not OperationCanceledException)
        {
            _logger.LogError(
                ex,
                "Cannot load upload page");

            model.Errors.Add(
                "โหลดข้อมูลผู้ส่งสินค้า บริษัท หรือรายการ Upload ไม่สำเร็จ " +
                "กรุณาตรวจสอบฐานข้อมูล");
        }
    }

    // ============================================
    // Helper อ่านค่าจาก Excel
    // ============================================

    private static string Read(
        IXLRow row,
        IReadOnlyDictionary<string, int> columns,
        string name)
    {
        return row.Cell(columns[name])
            .GetFormattedString()
            .Trim();
    }

    private static string? NullIfBlank(string text)
    {
        return text.Length == 0 ? null : text;
    }
}
