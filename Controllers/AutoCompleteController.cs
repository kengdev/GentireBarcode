using Microsoft.AspNetCore.Mvc;
using GenTireBarcode.Models;
using GenTireBarcode.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace GenTireBarcode.Controllers;

public class AutoCompleteController : Controller
{
    private readonly DbGenTireContext db;

    public AutoCompleteController(DbGenTireContext context)
    {
        db = context;
    }

    public async Task<IActionResult> GetSKU(string term, CancellationToken ct)
    {
        var skuData = await (from a in db.SkuMasters
                             where a.IsActive == true && a.ProductName.Contains(term)
                             select new AutocompleteViewModel
                             {
                                 id = a.SkuId,
                                 title = a.ProductName
                             }).ToListAsync(ct);

        return Json(skuData);
    }
}