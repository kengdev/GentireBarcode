using GenTireBarcode.Helpers;
using DocumentFormat.OpenXml.InkML;
using GenTireBarcode.Models;
using GenTireBarcode.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace GenTireBarcode.Controllers;

[Route("ScanIn")]
public sealed class ScanInController : Controller
{
    private readonly DbGenTireContext db;

    private readonly IConfiguration configuration;

    public ScanInController(DbGenTireContext context, IConfiguration configuration)
    {
        db = context;
        this.configuration = configuration;
    }

    private int GetStockCompanyId()
    {
        return int.TryParse(configuration["BarcodeUpload:CompanyId"], out var companyId)
            ? companyId
            : 0;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpGet("Create")]
    public Task<IActionResult> Create(CancellationToken ct)
    {
        return ShowCreateFormAsync(new CreateStockInViewModel(), ct);
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
    CreateStockInViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return await ShowCreateFormAsync(model, ct);
        }

        var companyId = GetStockCompanyId();
        if (companyId <= 0)
        {
            ModelState.AddModelError(string.Empty, "ยังไม่ได้ตั้งค่าบริษัทเจ้าของสต๊อก");
            return await ShowCreateFormAsync(model, ct);
        }

        if (model.WarehouseId is not int warehouseId || warehouseId <= 0 ||
            !await db.Warehouses.AsNoTracking().AnyAsync(
                w => w.WarehouseId == warehouseId, ct))
        {
            ModelState.AddModelError(
                nameof(model.WarehouseId), "กรุณาเลือกคลังปลายทางของบริษัทนี้");
            return await ShowCreateFormAsync(model, ct);
        }

        var openedAt = DateTimeOffset.UtcNow;

        var receipt = new StockInReceipt
        {
            DoNo = model.DoNo,
            VendorId = model.Vendor,
            CompanyId = companyId,
            WarehouseId = warehouseId,
            ReceiptDate = model.ReceiveDate.Value,
            TotalQuantity = model.TotalQuantity,
            CreatedAtUtc = openedAt.UtcDateTime
        };

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        db.StockInReceipts.Add(receipt);
        await db.SaveChangesAsync(ct);

        receipt.DocumentNo = DocumentNoHelper.Generate("IN", receipt.ReceiptId, openedAt);
        await db.SaveChangesAsync(ct);

        // สร้างหัวเอกสารกลางและเชื่อมกับใบรับใน transaction เดียวกัน
        await EnsureStockDocumentAsync(receipt.ReceiptId, CurrentUsername(), ct);

        await transaction.CommitAsync(ct);

        TempData["StockInSaved"] =
            $"เปิดใบรับสินค้าเลขที่ {receipt.DocumentNo} แล้ว";

        return RedirectToAction(nameof(Scan), new { id = receipt.ReceiptId });
    }

    [HttpGet("Scan/{id:long}")]
    public async Task<IActionResult> Scan(
    long id, int? skuId, string? dotCode, CancellationToken ct)
    {
        var receipt = await db.StockInReceipts.AsNoTracking()
            .Where(r => r.ReceiptId == id)
            .Select(r => new { r.DocumentNo, r.WarehouseId, r.ConfirmedAtUtc })
            .SingleOrDefaultAsync(ct);

        if (receipt is null)
            return NotFound();

        var lines = await db.StockInReceiptLines.AsNoTracking()
            .Where(line => line.ReceiptId == id)
            .OrderBy(line => line.Sku.SkuCode)
            .Select(line => new StockInScanLine(
                line.SkuId,
                line.Sku.SkuCode,
                line.Sku.ProductName,
                line.ExpectedQty,
                db.StockInScans.Count(scan =>
                    scan.ReceiptId == id && scan.SkuId == line.SkuId)))
            .ToListAsync(ct);

        var selectedSkuId = lines.Any(line => line.SkuId == skuId)
            ? skuId
            : lines.FirstOrDefault()?.SkuId;



        return View(new StockInScanPage(
            id, receipt.DocumentNo, receipt.ConfirmedAtUtc.HasValue,
            selectedSkuId, receipt.WarehouseId, dotCode, lines));
    }

    [HttpPost("Scan/{id:long}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveScan(
        long id, int skuId, string? barcode, string? dotCode, CancellationToken ct)
    {
        barcode = barcode?.Trim();
        dotCode = string.IsNullOrWhiteSpace(dotCode) ? null : dotCode.Trim();

        IActionResult Back(string message, bool saved = false)
        {
            TempData[saved ? "ScanSuccess" : "ScanError"] = message;
            return RedirectToAction(nameof(Scan), new { id, skuId, dotCode });
        }

        if (!ModelState.IsValid || skuId <= 0)
            return Back("กรุณาเลือก SKU ในใบรับเข้า");

        if (string.IsNullOrEmpty(barcode) || barcode.Length > 100)
            return Back("กรุณาสแกนบาร์โค้ดที่มีความยาวไม่เกิน 100 ตัวอักษร");

        if (dotCode is not null &&
            (dotCode.Length != 4 ||
             dotCode.Any(c => c < '0' || c > '9') ||
             int.Parse(dotCode[..2]) is < 1 or > 53))
        {
            return Back("DOT ต้องเป็นตัวเลข 4 หลัก และสัปดาห์ต้องอยู่ระหว่าง 01–53");
        }

        try
        {
            var inserted = await db.Database.ExecuteSqlInterpolatedAsync($@"
            INSERT INTO dbo.stock_in_scan
                (receipt_id, sku_id, barcode, dot_code)
            SELECT r.receipt_id, l.sku_id, {barcode}, {dotCode}
            FROM dbo.stock_in_receipt AS r WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN dbo.stock_in_receipt_line AS l WITH (HOLDLOCK)
                ON l.receipt_id = r.receipt_id AND l.sku_id = {skuId}
            WHERE r.receipt_id = {id}
              AND r.confirmed_at_utc IS NULL;", ct);

            return inserted == 1
                ? Back($"บันทึกบาร์โค้ด {barcode} แล้ว", saved: true)
                : Back("บันทึกไม่ได้ ใบนี้ไม่ได้อยู่ในสถานะร่างหรือไม่มี SKU ที่เลือก");
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return Back($"บาร์โค้ด {barcode} ถูกสแกนในใบนี้แล้ว");
        }
    }

    [HttpGet("SearchSku")]
    public async Task<IActionResult> SearchSku(string? term, CancellationToken ct)
    {
        term = term?.Trim();

        if (term is null || term.Length < 2 || term.Length > 250)
            return Json(Array.Empty<object>());

        var items = await db.SkuMasters
            .AsNoTracking()
            .Where(s => s.IsActive &&
                (s.SkuCode.Contains(term) || s.ProductName.Contains(term)))
            .OrderByDescending(s => s.SkuCode == term)
            .ThenBy(s => s.SkuCode)
            .Take(20)
            .Select(s => new
            {
                skuId = s.SkuId,
                skuCode = s.SkuCode,
                productName = s.ProductName
            })
            .ToListAsync(ct);

        return Json(items);
    }

    [HttpPost("AddSku/{id:long}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSku(
        long id, int skuId, int expectedQty, CancellationToken ct)
    {
        if (!ModelState.IsValid || skuId <= 0 || expectedQty <= 0)
        {
            TempData["ScanError"] = "กรุณาเลือก SKU และระบุจำนวนมากกว่า 0";
            return RedirectToAction(nameof(Scan), new { id });
        }

        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($@"
        INSERT INTO dbo.stock_in_receipt_line (receipt_id, sku_id, expected_qty)
        SELECT r.receipt_id, s.sku_id, {expectedQty}
        FROM dbo.stock_in_receipt AS r WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.sku_master AS s
            ON s.sku_id = {skuId} AND s.is_active = 1
        WHERE r.receipt_id = {id}
          AND r.confirmed_at_utc IS NULL
          AND NOT EXISTS
          (
              SELECT 1
              FROM dbo.stock_in_receipt_line AS l WITH (UPDLOCK, HOLDLOCK)
              WHERE l.receipt_id = r.receipt_id AND l.sku_id = s.sku_id
          );", ct);

        if (inserted == 0)
        {
            TempData["ScanError"] =
                "เพิ่ม SKU ไม่ได้ กรุณาตรวจว่าใบยังเป็นร่างและ SKU เปิดใช้งานและยังไม่อยู่ในใบ";
            return RedirectToAction(nameof(Scan), new { id });
        }

        TempData["ScanSuccess"] = "เพิ่ม SKU เข้าใบรับเข้าแล้ว";
        return RedirectToAction(nameof(Scan), new { id, skuId });
    }

    [HttpPost("Confirm/{id:long}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(long id, CancellationToken ct)
    {
        IActionResult Back(string message, bool saved = false)
        {
            TempData[saved ? "ScanSuccess" : "ScanError"] = message;
            return RedirectToAction(nameof(Scan), new { id });
        }

        const string scanSourceType = "SCAN";
        const string availableStockStatus = "IN_STOCK";
        var now = DateTime.UtcNow;
        var postedBy = CurrentUsername();
        var postedAt = new DateTimeOffset(now).ToOffset(TimeSpan.FromHours(7)).DateTime;

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($@"
            UPDATE dbo.stock_in_receipt
            SET confirmed_at_utc = {now}
            WHERE receipt_id = {id}
              AND confirmed_at_utc IS NULL;

            IF @@ROWCOUNT = 0
                THROW 50001, N'ไม่พบใบรับ หรือยืนยันแล้ว', 1;

            IF EXISTS
            (
                SELECT 1
                FROM dbo.stock_in_receipt
                WHERE receipt_id = {id}
                  AND (company_id IS NULL OR company_id <= 0
                       OR warehouse_id IS NULL OR warehouse_id <= 0)
            )
                THROW 50004, N'ใบรับยังไม่ได้ระบุบริษัทหรือคลัง', 1;", ct);

            // รองรับใบรับเก่าที่ยังไม่ Confirm และยังไม่มี document_id
            await EnsureStockDocumentAsync(id, postedBy, ct);

            await db.Database.ExecuteSqlInterpolatedAsync($@"
            DECLARE @documentId bigint;
            SELECT @documentId = document_id
            FROM dbo.stock_in_receipt WHERE receipt_id = {id};

            IF NOT EXISTS
            (
                SELECT 1 FROM dbo.stock_document WITH (UPDLOCK, HOLDLOCK)
                WHERE document_id = @documentId
                  AND document_type = 'IN' AND document_status = 'DRAFT'
            )
                THROW 50005, N'ไม่พบเอกสารกลางสถานะร่าง', 1;

            DECLARE @expected int;
            DECLARE @inserted TABLE (inventory_id bigint NOT NULL PRIMARY KEY);

            SELECT @expected = COUNT(*)
            FROM dbo.stock_in_scan
            WHERE receipt_id = {id};

            IF @expected = 0
                THROW 50002, N'ใบรับยังไม่มีรายการสแกน', 1;

            INSERT INTO dbo.inventory_item
            (
                barcode,
                company_id,
                warehouse_id,
                product_code,
                dot_code,
                source_type,
                stock_status,
                created_at,
                updated_at
            )
            OUTPUT INSERTED.inventory_id INTO @inserted(inventory_id)
            SELECT
                s.barcode,
                r.company_id,
                r.warehouse_id,
                sku.sku_code,
                s.dot_code,
                {scanSourceType},
                {availableStockStatus},
                {now},
                {now}
            FROM dbo.stock_in_scan AS s
            INNER JOIN dbo.stock_in_receipt AS r
                ON r.receipt_id = s.receipt_id
            INNER JOIN dbo.sku_master AS sku
                ON sku.sku_id = s.sku_id
            WHERE s.receipt_id = {id};

            IF @@ROWCOUNT <> @expected
                THROW 50003, N'ลงสต๊อกไม่ครบตามรายการสแกน', 1;

            INSERT INTO dbo.stock_movement
                (document_id, inventory_id, movement_type, qty_change, performed_by)
            SELECT @documentId, inventory_id, 'IN', 1, {postedBy}
            FROM @inserted;

            IF @@ROWCOUNT <> @expected
                THROW 50006, N'บันทึกประวัติรับเข้าไม่ครบ', 1;

            UPDATE dbo.stock_document
            SET document_status = 'POSTED',
                posted_by = {postedBy}, posted_at = {postedAt}
            WHERE document_id = @documentId AND document_type = 'IN'
              AND document_status = 'DRAFT';

            IF @@ROWCOUNT <> 1
                THROW 50005, N'ไม่สามารถปิดเอกสารกลางได้', 1;", ct);

            await transaction.CommitAsync(ct);

            return Back("ยืนยันรับเข้าคลังแล้ว", saved: true);
        }
        catch (SqlException ex)
            when (ex.Number is 50001 or 50002 or 50003 or 50004 or 50005 or 50006 or 2601 or 2627)
        {
            await transaction.RollbackAsync(CancellationToken.None);

            return Back(ex.Number switch
            {
                50001 => "ไม่พบใบรับสินค้า หรือใบนี้ยืนยันรับเข้าคลังแล้ว",
                50002 => "กรุณาสแกนรับสินค้าอย่างน้อย 1 เส้นก่อนยืนยัน",
                50003 => "ลงสต๊อกไม่ครบ กรุณาตรวจสอบ SKU ของรายการในใบรับ",
                50004 => "ใบรับนี้ยังไม่ได้ระบุบริษัทหรือคลังปลายทาง",
                50005 => "ไม่พบเอกสารกลางที่สามารถยืนยันได้ กรุณาตรวจสอบข้อมูล",
                50006 => "บันทึกประวัติการรับเข้าไม่ครบ",
                _ => "ยืนยันไม่ได้ เนื่องจากรายการรับเข้าซ้ำกับข้อมูลในคลัง"
            });
        }
    }

    [HttpGet("ShowListAsync")]
    public async Task<IActionResult> ShowListAsync(jQueryDataTableParamModel param, iDataTableParamModel iFilter, CancellationToken ct)
    {
        var items = await (
                        from st in db.StockInReceipts.AsNoTracking()
                        join vd in db.Vendors.AsNoTracking()
                            on st.VendorId equals vd.Id
                        orderby st.ReceiptDate descending, st.ReceiptId descending
                        select new ScanInListViewModel
                        {
                            Id = st.ReceiptId,
                            DocumentNo = st.DocumentNo,
                            DoNo = st.DoNo,
                            TotalQty = st.TotalQuantity,
                            IsConfirm = st.ConfirmedAtUtc.HasValue,
                            ReceiveDate = st.ReceiptDate.ToString("dd-MM-yyyy"),
                            VendorName = vd.VendorName,
                            ReceivedQty = db.StockInScans.Count(item => item.ReceiptId == st.ReceiptId)
                        })
                        .ToListAsync(ct);

        var data = items.Where(w =>
                                    (iFilter.filterSkuCode == null || w.DocumentNo.ToUpper().Contains(iFilter.filterProductName.ToUpper())) &&
                                    (iFilter.filterProductName == null || w.DocumentNo.ToUpper().Contains(iFilter.filterProductName.ToUpper())) &&
                                    (iFilter.filterBrand == null || w.VendorName.ToUpper().Contains(iFilter.filterBrand.ToUpper()))
                                );

        Func<ScanInListViewModel, string> orderingFunction = (c =>
            param.iSortCol_0 == 0 ? c.DocumentNo :
            param.iSortCol_0 == 1 ? c.VendorName :
            param.iSortCol_0 == 2 ? c.ReceiveDate : c.DocumentNo);

        IEnumerable<ScanInListViewModel> listQuery;
        if (param.sSortDir_0 == "asc")
        {
            listQuery = data.OrderBy(orderingFunction)
                            .Skip(param.iDisplayStart)
                            .Take(param.iDisplayLength);
        }
        else
        {
            listQuery = data.OrderByDescending(orderingFunction)
                            .Skip(param.iDisplayStart)
                            .Take(param.iDisplayLength);
        }

        return Json(new
        {
            sEcho = param.sEcho,
            iTotalRecords = data.Count(),
            iTotalDisplayRecords = data.Count(),
            aaData = listQuery
        });
    }

    // ต้องเรียกภายใน transaction ของ Create หรือ Confirm เท่านั้น
    private async Task EnsureStockDocumentAsync(long receiptId, string username, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($@"
            DECLARE @documentId bigint;
            SELECT @documentId = document_id
            FROM dbo.stock_in_receipt WITH (UPDLOCK, HOLDLOCK)
            WHERE receipt_id = {receiptId};

            IF @documentId IS NULL
            BEGIN
                DECLARE @newDocument TABLE (document_id bigint NOT NULL);

                INSERT INTO dbo.stock_document
                    (document_no, document_type, source_type, document_status,
                     company_id, warehouse_id, vendor_id, reference_no,
                     document_date, created_by)
                OUTPUT INSERTED.document_id INTO @newDocument(document_id)
                SELECT document_no, 'IN', 'SCAN', 'DRAFT',
                       company_id, warehouse_id, vendor_id, do_no,
                       receipt_date, {username}
                FROM dbo.stock_in_receipt
                WHERE receipt_id = {receiptId};

                IF @@ROWCOUNT <> 1
                    THROW 50005, N'สร้างเอกสารกลางไม่สำเร็จ', 1;

                UPDATE dbo.stock_in_receipt
                SET document_id = (SELECT document_id FROM @newDocument)
                WHERE receipt_id = {receiptId} AND document_id IS NULL;

                IF @@ROWCOUNT <> 1
                    THROW 50005, N'เชื่อมเอกสารกลางไม่สำเร็จ', 1;
            END;", ct);
    }

    private string CurrentUsername()
    {
        var name = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(name)) name = "anonymous";
        return name[..Math.Min(name.Length, 100)];
    }

    private async Task<IActionResult> ShowCreateFormAsync(
        CreateStockInViewModel model, CancellationToken ct)
    {
        var skus = await db.SkuMasters
            .AsNoTracking()
            .Where(sku => sku.IsActive)
            .OrderBy(sku => sku.SkuCode)
            .Select(sku => new { sku.SkuId, sku.SkuCode, sku.ProductName })
            .ToListAsync(ct);

        model.SkuOptions = skus
            .Select(sku => new SelectListItem(
                $"{sku.SkuCode} | {sku.ProductName}",
                sku.SkuId.ToString()))
            .ToList();

        var vendors = await db.Vendors
        .AsNoTracking()
        .Where(v => v.IsActive)
        .OrderBy(v => v.VendorName)
        .Select(v => new { v.Id, v.VendorName })
        .ToListAsync(ct);

        ViewData["VendorOptions"] = vendors.Select(v => new SelectListItem
        {
            Value = v.Id.ToString(),
            Text = v.VendorName
        }).ToList();

        var companyId = GetStockCompanyId();
        var warehouseOptions = await db.Warehouses.AsNoTracking()
                .OrderBy(w => w.WarehouseName)
                .ThenBy(w => w.WarehouseId)
                .Select(w => new SelectListItem
                {
                    Value = w.WarehouseId.ToString(),
                    Text = w.WarehouseName
                })
                .ToListAsync(ct);


        ViewData["WarehouseOptions"] = warehouseOptions;

        return View("Create", model);
    }
}