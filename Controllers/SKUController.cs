using DocumentFormat.OpenXml.Math;
using GenTireBarcode.Models;
using GenTireBarcode.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GenTireBarcode.Controllers
{

    [Route("SKU")]
    public class SKUController : Controller
    {
        private readonly DbGenTireContext _db;

        public SKUController(DbGenTireContext db)
        {
            _db = db;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet("Create")]
        public Task<IActionResult> Create(CancellationToken ct)
        {
            return ShowFormAsync(new SKUCreateModel(), ct);
        }

        [HttpGet("Patterns")]
        public async Task<IActionResult> Patterns(int brandId, CancellationToken ct)
        {
            return Json(await GetPatternsAsync(brandId, ct));
        }

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SKUCreateModel model, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                ViewData["SkuAlertMessage"] = "กรุณาตรวจสอบข้อมูลที่กรอก";
                ViewData["SkuAlertType"] = "warning";
                return await ShowFormAsync(model, ct);
            }

            var brandId = model.BrandId.GetValueOrDefault();

            if (!await _db.Brands.AnyAsync(b => b.BrandId == brandId && b.IsActive, ct))
            {
                const string message = "กรุณาเลือกแบรนด์ที่เปิดใช้งาน";
                ModelState.AddModelError(nameof(model.BrandId), message);
                ViewData["SkuAlertMessage"] = message;
                ViewData["SkuAlertType"] = "warning";
                return await ShowFormAsync(model, ct);
            }

            var sku = new SkuMaster
            {
                SkuCode = model.SkuCode!.Trim(),
                ProductName = model.ProductName!.Trim(),
                BrandId = brandId,
                TireSize = string.Concat(model.TireSize!.Where(c => !char.IsWhiteSpace(c)))
                    .ToUpperInvariant(),
                Pattern = model.Pattern!.Trim().ToUpperInvariant()
            };

            _db.SkuMasters.Add(sku);

            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is SqlException sql && sql.Number is 2601 or 2627)
            {
                _db.Entry(sku).State = EntityState.Detached;

                const string message = "รหัส SKU นี้มีอยู่แล้ว";
                ModelState.AddModelError(nameof(model.SkuCode), message);
                ViewData["SkuAlertMessage"] = message;
                ViewData["SkuAlertType"] = "danger";
                return await ShowFormAsync(model, ct);
            }

            TempData["SkuSaved"] = $"บันทึก SKU {sku.SkuCode} แล้ว";
            return RedirectToAction(nameof(Create));
        }


        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id, CancellationToken ct)
        {
            var model = await _db.SkuMasters.AsNoTracking()
                .Where(sku => sku.SkuId == id)
                .Select(sku => new SKUCreateModel
                {
                    SkuCode = sku.SkuCode,
                    ProductName = sku.ProductName,
                    BrandId = sku.BrandId,
                    TireSize = sku.TireSize,
                    Pattern = sku.Pattern
                })
                .SingleOrDefaultAsync(ct);

            if (model is null)
                return NotFound();

            return await ShowFormAsync(model, ct, "Edit", id);
        }

        [HttpPost("Edit/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, SKUCreateModel model, CancellationToken ct)
        {
            var sku = await _db.SkuMasters
                .SingleOrDefaultAsync(item => item.SkuId == id, ct);

            if (sku is null)
                return NotFound();

            if (!ModelState.IsValid)
                return await ShowFormAsync(model, ct, "Edit", id);

            var brandId = model.BrandId.GetValueOrDefault();

            if (!await _db.Brands.AnyAsync(brand => brand.BrandId == brandId && brand.IsActive, ct))
            {
                ModelState.AddModelError(nameof(model.BrandId), "กรุณาเลือกแบรนด์ที่เปิดใช้งาน");
                return await ShowFormAsync(model, ct, "Edit", id);
            }

            sku.SkuCode = model.SkuCode!.Trim();
            sku.ProductName = model.ProductName!.Trim();
            sku.BrandId = brandId;
            sku.TireSize = string.Concat(model.TireSize!.Where(c => !char.IsWhiteSpace(c)))
                .ToUpperInvariant();
            sku.Pattern = model.Pattern!.Trim().ToUpperInvariant();

            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                return NotFound();
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is SqlException sql && sql.Number is 2601 or 2627)
            {
                _db.Entry(sku).State = EntityState.Detached;
                ModelState.AddModelError(nameof(model.SkuCode), "รหัส SKU นี้มีอยู่แล้ว");
                return await ShowFormAsync(model, ct, "Edit", id);
            }

            TempData["SkuUpdated"] = $"บันทึกการแก้ไข SKU {sku.SkuCode} แล้ว";
            return RedirectToAction(nameof(Index));
        }

        private async Task<IActionResult> ShowFormAsync(
            SKUCreateModel model,
            CancellationToken ct,
            string viewName = "Create",
            int? skuId = null)
        {
            var brands = await _db.Brands
                .Where(b => b.IsActive)
                .OrderBy(b => b.BrandName)
                .Select(b => new { b.BrandId, b.BrandName })
                .ToListAsync(ct);

            model.Brands = brands
                .Select(b => new SelectListItem(b.BrandName, b.BrandId.ToString()))
                .ToList();

            model.Sizes = await _db.SkuMasters
                .Select(s => s.TireSize)
                .Distinct()
                .OrderBy(size => size)
                .ToListAsync(ct);

            if (model.BrandId is int brandId)
                model.Patterns = await GetPatternsAsync(brandId, ct);

            ViewData["SkuId"] = skuId;
            return View(viewName, model);
        }

        [HttpGet("ShowListAsync")]
        public async Task<IActionResult> ShowListAsync(jQueryDataTableParamModel param, iDataTableParamModel iFilter, CancellationToken ct)
        {
            var items = await (
                                from sku in _db.SkuMasters.AsNoTracking()
                                join brand in _db.Brands.AsNoTracking()
                                    on sku.BrandId equals brand.BrandId
                                orderby sku.SkuCode
                                select new SkuListViewModel(
                                    sku.SkuId,
                                    sku.SkuCode,
                                    sku.ProductName,
                                    brand.BrandName,
                                    sku.TireSize,
                                    sku.Pattern,
                                    sku.IsActive
                                )
                            ).ToListAsync(ct);

            var data = items.Where(w =>
                                        (iFilter.filterSkuCode == null || w.SkuCode.ToUpper().Contains(iFilter.filterProductName.ToUpper())) &&
                                        (iFilter.filterProductName == null || w.ProductName.ToUpper().Contains(iFilter.filterProductName.ToUpper())) &&
                                        (iFilter.filterBrand == null || w.BrandName.ToUpper().Contains(iFilter.filterBrand.ToUpper())) &&
                                        (iFilter.filterSize == null || w.TireSize.ToUpper().Contains(iFilter.filterSize.ToUpper())) &&
                                        (iFilter.filterPattern == null || w.Pattern.ToUpper().Contains(iFilter.filterPattern.ToUpper()))
                                    );

            Func<SkuListViewModel, string> orderingFunction = (c =>
                param.iSortCol_0 == 0 ? c.SkuCode :
                param.iSortCol_0 == 1 ? c.ProductName :
                param.iSortCol_0 == 2 ? c.BrandName :
                param.iSortCol_0 == 3 ? c.TireSize :
                param.iSortCol_0 == 4 ? c.Pattern : c.SkuCode);

            IEnumerable<SkuListViewModel> listQuery;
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

        private Task<List<string>> GetPatternsAsync(int brandId, CancellationToken ct)
        {
            return _db.SkuMasters
                .Where(s => s.BrandId == brandId)
                .Select(s => s.Pattern)
                .Distinct()
                .OrderBy(pattern => pattern)
                .ToListAsync(ct);
        }
    }
}
