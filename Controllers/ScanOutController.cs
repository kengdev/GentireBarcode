using GenTireBarcode.Helpers;
using GenTireBarcode.Models;
using GenTireBarcode.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GenTireBarcode.Controllers;

[Route("ScanOut")]
public sealed class ScanOutController : Controller
{
    private readonly DbGenTireContext db;
    private readonly ILogger<ScanOutController> _logger;

    public ScanOutController(DbGenTireContext context, ILogger<ScanOutController> logger)
    {
        db = context;
        _logger = logger;
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var vm = new ScanOutPageViewModel();

        try
        {
            vm.OpenDocuments = await (
                from d in db.StockDocuments.AsNoTracking()
                where d.DocumentType == "OUT"
                      && d.DocumentStatus == "DRAFT"
                orderby d.DocumentId descending
                select new ScanOutOpenDocument
                {
                    DocumentId = d.DocumentId,
                    DocumentNo = d.DocumentNo,
                    ReferenceNo = d.ReferenceNo,
                    Count = db.StockMovements.Count(m =>
                        m.DocumentId == d.DocumentId &&
                        m.MovementType == "OUT")
                })
                .Take(100)
                .ToListAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to load Scan OUT work documents");
            vm.Error = "โหลดรายการเอกสารไม่สำเร็จ กรุณาตรวจสอบ Server Log";
        }

        return View("Index", vm);
    }

    [HttpGet("Scan")]
    public async Task<IActionResult> Scan(long? documentId, CancellationToken ct)
    {
        var vm = new ScanOutPageViewModel();
        try
        {
            if (documentId.HasValue)
            {
                var doc = await db.StockDocuments.AsNoTracking()
                    .Where(d => d.DocumentId == documentId.Value && d.DocumentType == "OUT")
                    .Select(d => new { d.DocumentId, d.DocumentNo, d.ReferenceNo, d.DocumentStatus })
                    .SingleOrDefaultAsync(ct);
                if (doc is null) vm.Error = "ไม่พบเอกสารจ่ายออก";
                else
                {
                    vm.DocumentId = doc.DocumentId;
                    vm.DocumentNo = doc.DocumentNo;
                    vm.ReferenceNo = doc.ReferenceNo ?? "";
                    vm.Status = doc.DocumentStatus;
                    vm.Count = await db.StockMovements.AsNoTracking()
                        .CountAsync(m => m.DocumentId == doc.DocumentId && m.MovementType == "OUT", ct);
                    vm.Recent = await (
                        from m in db.StockMovements.AsNoTracking()
                        join i in db.InventoryItems.AsNoTracking() on m.InventoryId equals i.InventoryId
                        join c in db.BarcodeCompanies.AsNoTracking() on i.CompanyId equals c.CompanyId
                        where m.DocumentId == doc.DocumentId && m.MovementType == "OUT"
                        orderby m.MovementId descending
                        select new ScanOutRow
                        {
                            Barcode = i.Barcode,
                            ProductCode = i.ProductCode,
                            Description = i.Description,
                            CompanyName = c.CompanyName,
                            ScannedAt = m.PerformedAt
                        }).ToListAsync(ct);
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to load Scan OUT page");
            vm.Error = "โหลดข้อมูลไม่สำเร็จ กรุณาตรวจสอบ Server Log";
        }
        return View("Scan", vm);
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromForm] string? referenceNo, CancellationToken ct)
    {
        referenceNo = referenceNo?.Trim();
        if (referenceNo?.Length > 100)
        {
            TempData["ScanOutError"] = "เลขอ้างอิงยาวเกิน 100 ตัวอักษร";
            return RedirectToAction(nameof(Scan));
        }

        try
        {
            var openedAt = DateTimeOffset.UtcNow;

            await using var tx = await db.Database.BeginTransactionAsync(ct);

            var doc = new StockDocument
            {
                // Save ครั้งแรกเพื่อให้ได้ DocumentId จาก Identity
                DocumentNo = $"TMP-{Guid.NewGuid():N}",
                DocumentType = "OUT",
                SourceType = null,
                WarehouseId = 1,
                CompanyId = 1,
                ReferenceNo = referenceNo,
                DocumentStatus = "DRAFT",
                CreatedBy = CurrentUsername()
            };

            db.StockDocuments.Add(doc);
            await db.SaveChangesAsync(ct);

            doc.DocumentNo = DocumentNoHelper.Generate("OUT", doc.DocumentId, openedAt);

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return RedirectToAction(nameof(Scan), new { documentId = doc.DocumentId });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to create OUT document");
            TempData["ScanOutError"] = "สร้างเอกสารจ่ายออกไม่สำเร็จ กรุณาตรวจสอบ Server Log";
            return RedirectToAction(nameof(Scan));
        }
    }

    [HttpPost("Scan")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Scan([FromForm] long documentId, [FromForm] string? barcode, CancellationToken ct)
    {
        barcode = barcode?.Trim();
        if (documentId <= 0 || string.IsNullOrWhiteSpace(barcode) || barcode.Length > 100)
            return BadRequest(new { ok = false, message = "Barcode หรือเอกสารไม่ถูกต้อง" });

        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            // Conditional EF UPDATE takes an exclusive lock on this DRAFT document
            // until commit, serializing scans against document finalization.
            var docLocked = await db.StockDocuments
                .Where(d => d.DocumentId == documentId && d.DocumentType == "OUT" && d.DocumentStatus == "DRAFT")
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.DocumentStatus, "DRAFT"), ct);
            if (docLocked != 1)
                return Conflict(new { ok = false, message = "เอกสารปิดแล้วหรือไม่พบเอกสาร" });

            // Conditional UPDATE is atomic across competing scanners. Only one can
            // change IN_STOCK to OUT for the same barcode.
            var changed = await db.InventoryItems
                .Where(i => i.Barcode == barcode && i.StockStatus == "IN_STOCK")
                .ExecuteUpdateAsync(s => s
                    .SetProperty(i => i.StockStatus, "OUT")
                    .SetProperty(i => i.UpdatedAt, DateTime.Now), ct);
            if (changed != 1)
            {
                var currentStatus = await db.InventoryItems.AsNoTracking()
                    .Where(i => i.Barcode == barcode)
                    .Select(i => i.StockStatus).SingleOrDefaultAsync(ct);
                return Conflict(new
                {
                    ok = false,
                    message = currentStatus is null ? "ไม่พบ Barcode นี้ในสต๊อก" : "Barcode นี้ไม่ได้อยู่ในคลังหรือถูกจ่ายออกแล้ว"
                });
            }

            var tire = await db.InventoryItems.AsNoTracking()
                .Where(i => i.Barcode == barcode)
                .Select(i => new { i.InventoryId, i.Barcode, i.ProductCode, i.Description, i.CompanyId })
                .SingleAsync(ct);

            var movement = new StockMovement
            {
                DocumentId = documentId,
                InventoryId = tire.InventoryId,
                MovementType = "OUT",
                QtyChange = -1,
                PerformedBy = CurrentUsername()
            };
            db.StockMovements.Add(movement);
            await db.SaveChangesAsync(ct);

            var count = await db.StockMovements.AsNoTracking()
                .CountAsync(m => m.DocumentId == documentId && m.MovementType == "OUT", ct);
            var companyName = await db.BarcodeCompanies.AsNoTracking()
                .Where(c => c.CompanyId == tire.CompanyId)
                .Select(c => c.CompanyName).SingleOrDefaultAsync(ct);

            await tx.CommitAsync(ct);
            return Ok(new
            {
                ok = true,
                message = "จ่ายออกสำเร็จ",
                barcode = tire.Barcode,
                productCode = tire.ProductCode,
                description = tire.Description,
                companyId = tire.CompanyId,
                companyName,
                performedAt = movement.PerformedAt,
                count
            });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Scan OUT failed: document {DocumentId}, barcode {Barcode}", documentId, barcode);
            return StatusCode(500, new { ok = false, message = "จ่ายออกไม่สำเร็จ กรุณาตรวจสอบสถานะ Barcode ก่อนสแกนซ้ำ" });
        }
    }

    [HttpPost("Finish")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Finish([FromForm] long documentId, CancellationToken ct)
    {
        if (documentId <= 0) return BadRequest();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            // Same exclusive lock discipline as Scan(), avoiding close/scan race.
            var locked = await db.StockDocuments
                .Where(d => d.DocumentId == documentId && d.DocumentType == "OUT" && d.DocumentStatus == "DRAFT")
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.DocumentStatus, "DRAFT"), ct);
            if (locked != 1)
            {
                TempData["ScanOutError"] = "เอกสารนี้ปิดแล้วหรือไม่พบเอกสาร";
                return RedirectToAction(nameof(Scan), new { documentId });
            }
            var hasItems = await db.StockMovements.AsNoTracking()
                .AnyAsync(m => m.DocumentId == documentId && m.MovementType == "OUT", ct);
            if (!hasItems)
            {
                TempData["ScanOutError"] = "ยังไม่มีรายการจ่ายออก ไม่สามารถปิดเอกสารได้";
                return RedirectToAction(nameof(Scan), new { documentId });
            }

            var postedBy = CurrentUsername();
            await db.StockDocuments
                .Where(d => d.DocumentId == documentId && d.DocumentStatus == "DRAFT")
                .ExecuteUpdateAsync(s => s
                    .SetProperty(d => d.DocumentStatus, "POSTED")
                    .SetProperty(d => d.PostedBy, postedBy)
                    .SetProperty(d => d.PostedAt, DateTime.Now), ct);
            await tx.CommitAsync(ct);
            TempData["ScanOutSuccess"] = "ปิดเอกสารจ่ายออกเรียบร้อย";
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to finish document {DocumentId}", documentId);
            TempData["ScanOutError"] = "ปิดเอกสารไม่สำเร็จ กรุณาตรวจสอบ Server Log";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("ShowListAsync")]
    public async Task<IActionResult> ShowListAsync(
    jQueryDataTableParamModel param,
    iDataTableParamModel iFilter,
    CancellationToken ct)
    {
        var query =
            from d in db.StockDocuments.AsNoTracking()
            where d.DocumentType == "OUT"
            select new ScanOutListViewModel
            {
                Id = d.DocumentId,
                DocumentNo = d.DocumentNo,
                ReferenceNo = d.ReferenceNo ?? "",
                Status = d.DocumentStatus,
                DocumentDate = d.DocumentDate.ToString("dd-MM-yyyy"),
                IssuedQty = db.StockMovements.Count(m =>
                    m.DocumentId == d.DocumentId &&
                    m.MovementType == "OUT")
            };

        // ============================================================
        // FILTER
        // ============================================================

        if (!string.IsNullOrWhiteSpace(iFilter.filterDocumentNo))
        {
            var keyword = iFilter.filterDocumentNo.Trim();

            query = query.Where(x =>
                x.DocumentNo.Contains(keyword));
        }

        if (!string.IsNullOrWhiteSpace(iFilter.filterReferenceNo))
        {
            var keyword = iFilter.filterReferenceNo.Trim();

            query = query.Where(x =>
                x.ReferenceNo.Contains(keyword));
        }

        if (!string.IsNullOrWhiteSpace(iFilter.filterStatus))
        {
            var status = iFilter.filterStatus.Trim();

            switch (status)
            {
                case "OPEN":
                    query = query.Where(x =>
                        x.Status == "DRAFT" &&
                        x.IssuedQty == 0);
                    break;

                case "WORKING":
                    query = query.Where(x =>
                        x.Status == "DRAFT" &&
                        x.IssuedQty > 0);
                    break;

                case "POSTED":
                    query = query.Where(x =>
                        x.Status == "POSTED");
                    break;

                case "CANCELLED":
                    query = query.Where(x =>
                        x.Status == "CANCELLED");
                    break;
            }
        }

        // จำนวนหลัง Filter แต่ก่อน Paging
        var totalRecords = await query.CountAsync(ct);

        // ============================================================
        // ORDER
        // ============================================================

        query = param.iSortCol_0 switch
        {
            0 when param.sSortDir_0 == "asc" =>
                query.OrderBy(x => x.DocumentNo),

            0 =>
                query.OrderByDescending(x => x.DocumentNo),

            1 when param.sSortDir_0 == "asc" =>
                query.OrderBy(x => x.ReferenceNo),

            1 =>
                query.OrderByDescending(x => x.ReferenceNo),

            2 when param.sSortDir_0 == "asc" =>
                query.OrderBy(x => x.IssuedQty),

            2 =>
                query.OrderByDescending(x => x.IssuedQty),

            3 when param.sSortDir_0 == "asc" =>
                query.OrderBy(x => x.Status),

            3 =>
                query.OrderByDescending(x => x.Status),

            _ =>
                query.OrderByDescending(x => x.Id)
        };

        // ============================================================
        // PAGING
        // ============================================================

        var items = await query
            .Skip(param.iDisplayStart)
            .Take(param.iDisplayLength)
            .ToListAsync(ct);

        // ============================================================
        // STATUS TEXT
        // ============================================================

        foreach (var item in items)
        {
            item.StatusText = item.Status switch
            {
                "DRAFT" when item.IssuedQty > 0 => "กำลังจ่าย",
                "DRAFT" => "เปิดใบแล้ว",
                "POSTED" => "ปิดการจ่าย",
                "CANCELLED" => "ยกเลิก",
                _ => item.Status
            };

            item.IsConfirm = item.Status == "POSTED";
        }

        return Json(new
        {
            sEcho = param.sEcho,
            iTotalRecords = totalRecords,
            iTotalDisplayRecords = totalRecords,
            aaData = items
        });
    }

    private string CurrentUsername()
    {
        var name = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(name)) name = "anonymous";
        return name[..Math.Min(name.Length, 100)];
    }
}
