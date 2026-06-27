using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PurchaseRequest.Data;
using PurchaseRequest.Models;
using PurchaseRequest.Services;
using PurchaseRequest.ViewModels;

namespace PurchaseRequest.Controllers;

public class PurchaseRequestController : Controller
{
    private readonly AppDbContext _context;
    private readonly AuditService _audit;
    private readonly ExportService _export;
    private readonly PdfService _pdf;
    private readonly ViewRenderer _viewRenderer;
    private readonly ILogger<PurchaseRequestController> _logger;

    public PurchaseRequestController(AppDbContext context, AuditService audit, ExportService export, 
        PdfService pdf, ViewRenderer viewRenderer, ILogger<PurchaseRequestController> logger)
    {
        _context = context;
        _audit = audit;
        _export = export;
        _pdf = pdf;
        _viewRenderer = viewRenderer;
        _logger = logger;
    }

    public async Task<IActionResult> Index(string? requestNo, DateTime? dateFrom, DateTime? dateTo)
    {
        var query = _context.PurchaseRequests.AsQueryable();

        if (!string.IsNullOrWhiteSpace(requestNo))
            query = query.Where(r => r.RequestNo.Contains(requestNo));

        if (dateFrom.HasValue)
            query = query.Where(r => r.RequestDate >= dateFrom.Value);

        if (dateTo.HasValue)
            query = query.Where(r => r.RequestDate <= dateTo.Value.AddDays(1));

        ViewBag.RequestNo = requestNo;
        ViewBag.DateFrom = dateFrom?.ToString("yyyy-MM-dd");
        ViewBag.DateTo = dateTo?.ToString("yyyy-MM-dd");

        var requests = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
        return View(requests);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.Departments = await _context.Departments
            .Where(d => d.IsActive)
            .OrderBy(d => d.DeptName)
            .ToListAsync();

        var deptCode = HttpContext.Session.GetString("Department") ?? "";

        var viewModel = new PurchaseRequestViewModel
        {
            RequestDate = DateTime.Now,
            RequestNo = $"PR/{deptCode}/{DateTime.Now:yyyyMMddHHmmss}",
            Department = deptCode,
            Items = { new PurchaseRequestItemViewModel() }
        };
        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PurchaseRequestViewModel viewModel)
    {
        if (!ModelState.IsValid)
        {
            return View(viewModel);
        }

        var deptCode = HttpContext.Session.GetString("Department") ?? "";
        viewModel.RequestNo = $"PR/{deptCode}/{DateTime.Now:yyyyMMddHHmmss}";

        var items = viewModel.Items.Select(i => new PurchaseRequestItem
        {
            ItemName = i.ItemName,
            Qty = i.Qty,
            Price = i.Price,
            Total = i.Qty * i.Price
        }).ToList();

        var grandTotal = items.Sum(i => i.Total);

        var department = await _context.Departments
            .FirstOrDefaultAsync(d => d.DeptName == viewModel.Department && d.IsActive);

        if (department != null && department.BudgetLimit > 0 && grandTotal > department.BudgetLimit)
        {
            ModelState.AddModelError("", $"Grand total ({grandTotal:N0}) exceeds department budget limit ({department.BudgetLimit:N0}).");
            ViewBag.Departments = await _context.Departments.Where(d => d.IsActive).OrderBy(d => d.DeptName).ToListAsync();
            return View(viewModel);
        }

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var request = new Models.PurchaseRequestModel
            {
                RequestNo = viewModel.RequestNo,
                RequestDate = DateTime.SpecifyKind(viewModel.RequestDate.ToUniversalTime(), DateTimeKind.Utc),
                Department = viewModel.Department,
                Status = "Pending",
                GrandTotal = grandTotal,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                Items = items
            };

            _context.PurchaseRequests.Add(request);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation("Purchase request created: {RequestNo}", request.RequestNo);

            await _audit.LogAsync("CREATE", "PurchaseRequest", request.Id,
                HttpContext.Session.GetString("Username"), GetUserId(),
                newValues: new { request.RequestNo, request.Department, request.GrandTotal, Items = request.Items.Count });

            TempData["Success"] = "Purchase request created successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error creating purchase request");
            ModelState.AddModelError("", "An error occurred while saving. Please try again.");
            return View(viewModel);
        }
    }

    public async Task<IActionResult> Edit(long? id)
    {
        if (id == null) return NotFound();

        var request = await _context.PurchaseRequests
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null) return NotFound();

        if (request.Status != "Pending")
        {
            TempData["Error"] = "Only pending requests can be edited.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Departments = await _context.Departments
            .Where(d => d.IsActive)
            .OrderBy(d => d.DeptName)
            .ToListAsync();

        var viewModel = new PurchaseRequestViewModel
        {
            Id = request.Id,
            RequestNo = request.RequestNo,
            RequestDate = request.RequestDate,
            Department = request.Department,
            Status = request.Status,
            GrandTotal = request.GrandTotal,
            Items = request.Items.Select(i => new PurchaseRequestItemViewModel
            {
                Id = i.Id,
                ItemName = i.ItemName,
                Qty = i.Qty,
                Price = i.Price
            }).ToList()
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, PurchaseRequestViewModel viewModel)
    {
        if (id != viewModel.Id) return NotFound();

        var request = await _context.PurchaseRequests
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null) return NotFound();

        if (request.Status != "Pending")
        {
            TempData["Error"] = "Only pending requests can be edited.";
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid) return View(viewModel);

        var existing = await _context.PurchaseRequests
            .AnyAsync(r => r.RequestNo == viewModel.RequestNo && r.Id != id);
        if (existing)
        {
            ModelState.AddModelError("RequestNo", "Request number already exists");
            return View(viewModel);
        }

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            request.RequestNo = viewModel.RequestNo;
            request.RequestDate = DateTime.SpecifyKind(viewModel.RequestDate.ToUniversalTime(), DateTimeKind.Utc);
            request.Department = viewModel.Department;
            request.UpdatedAt = DateTime.UtcNow;

            var oldData = new { request.RequestNo, request.Department, request.GrandTotal, Items = request.Items.Count };

            _context.PurchaseRequestItems.RemoveRange(request.Items);

            request.Items = viewModel.Items.Select(i => new PurchaseRequestItem
            {
                ItemName = i.ItemName,
                Qty = i.Qty,
                Price = i.Price,
                Total = i.Qty * i.Price
            }).ToList();

            request.GrandTotal = request.Items.Sum(i => i.Total);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation("Purchase request updated: {RequestNo}", request.RequestNo);

            var newData = new { request.RequestNo, request.Department, request.GrandTotal, Items = request.Items.Count };
            await _audit.LogAsync("UPDATE", "PurchaseRequest", request.Id,
                HttpContext.Session.GetString("Username"), GetUserId(),
                oldValues: oldData, newValues: newData);

            TempData["Success"] = "Purchase request updated successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error updating purchase request ID={Id}", id);
            ModelState.AddModelError("", "An error occurred while saving. Please try again.");
            return View(viewModel);
        }
    }

    public async Task<IActionResult> Details(long? id)
    {
        if (id == null) return NotFound();

        var request = await _context.PurchaseRequests
            .Include(r => r.Items)
            .Include(r => r.Approvals)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null) return NotFound();

        return View(request);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(long id)
    {
        var request = await _context.PurchaseRequests.FindAsync(id);
        if (request == null) return NotFound();

        if (request.Status != "Pending")
        {
            TempData["Error"] = "Only pending requests can be deleted.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var oldData = new { request.RequestNo, request.Department, request.GrandTotal };
            _context.PurchaseRequests.Remove(request);
            await _context.SaveChangesAsync();

            await _audit.LogAsync("DELETE", "PurchaseRequest", id,
                HttpContext.Session.GetString("Username"), GetUserId(),
                oldValues: oldData);

            _logger.LogInformation("Purchase request deleted: {RequestNo}", request.RequestNo);
            TempData["Success"] = "Purchase request deleted successfully.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting purchase request ID={Id}", id);
            TempData["Error"] = "An error occurred while deleting.";
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Pdf(long? id)
    {
        if (id == null) return NotFound();

        var request = await _context.PurchaseRequests
            .Include(r => r.Items)
            .Include(r => r.Approvals)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null) return NotFound();

        var html = await _viewRenderer.RenderViewAsync(this, "Pdf", request);
        var bytes = _pdf.GeneratePdf(html);
        return File(bytes, "application/pdf", $"{request.RequestNo?.Replace("/", "-") ?? "PR"}.pdf");
    }

    public async Task<IActionResult> Export(string? requestNo, DateTime? dateFrom, DateTime? dateTo)
    {
        var query = _context.PurchaseRequests.Include(r => r.Items).AsQueryable();

        if (!string.IsNullOrWhiteSpace(requestNo))
            query = query.Where(r => r.RequestNo.Contains(requestNo));

        if (dateFrom.HasValue)
            query = query.Where(r => r.RequestDate >= dateFrom.Value);

        if (dateTo.HasValue)
            query = query.Where(r => r.RequestDate <= dateTo.Value.AddDays(1));

        var data = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
        var bytes = _export.ExportToExcel(_export.CreatePurchaseRequestTable(data), "Purchase Requests");
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"PR_Export_{DateTime.Now:yyyyMMdd}.xlsx");
    }

    private long? GetUserId()
    {
        var id = HttpContext.Session.GetString("UserId");
        return id != null ? long.Parse(id) : null;
    }
}
