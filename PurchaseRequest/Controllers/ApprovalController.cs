using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PurchaseRequest.Data;
using PurchaseRequest.Models;
using PurchaseRequest.Services;
using PurchaseRequest.ViewModels;

namespace PurchaseRequest.Controllers;

public class ApprovalController : Controller
{
    private readonly AppDbContext _context;
    private readonly AuditService _audit;
    private readonly ExportService _export;
    private readonly ILogger<ApprovalController> _logger;

    public ApprovalController(AppDbContext context, AuditService audit, ExportService export, ILogger<ApprovalController> logger)
    {
        _context = context;
        _audit = audit;
        _export = export;
        _logger = logger;
    }

    public async Task<IActionResult> Index(string? requestNo, DateTime? dateFrom, DateTime? dateTo)
    {
        var role = HttpContext.Session.GetString("Role") ?? "";

        var query = _context.PurchaseRequests.AsQueryable();

        if (!string.IsNullOrWhiteSpace(requestNo))
            query = query.Where(r => r.RequestNo.Contains(requestNo));

        if (dateFrom.HasValue)
            query = query.Where(r => r.RequestDate >= dateFrom.Value);

        if (dateTo.HasValue)
            query = query.Where(r => r.RequestDate <= dateTo.Value.AddDays(1));

        ViewBag.CanApprove = role == "Finance";
        ViewBag.RequestNo = requestNo;
        ViewBag.DateFrom = dateFrom?.ToString("yyyy-MM-dd");
        ViewBag.DateTo = dateTo?.ToString("yyyy-MM-dd");

        var requests = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
        return View(requests);
    }

    public async Task<IActionResult> Process(long? id)
    {
        if (id == null) return NotFound();

        var role = HttpContext.Session.GetString("Role") ?? "";
        if (role != "Finance")
        {
            TempData["Error"] = "Only Finance role can process approvals.";
            return RedirectToAction(nameof(Index));
        }

        var request = await _context.PurchaseRequests
            .Include(r => r.Items)
            .Include(r => r.Approvals.OrderByDescending(a => a.ApprovedAt))
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null) return NotFound();

        if (request.Status != "Pending")
        {
            TempData["Error"] = "This request has already been processed.";
            return RedirectToAction(nameof(Index));
        }

        var viewModel = new ApprovalViewModel
        {
            RequestId = request.Id,
            RequestNo = request.RequestNo,
            Department = request.Department,
            RequestDate = request.RequestDate,
            CurrentStatus = request.Status,
            GrandTotal = request.GrandTotal,
            ApprovedBy = HttpContext.Session.GetString("FullName") ?? "",
            Items = request.Items.Select(i => new PurchaseRequestItemViewModel
            {
                ItemName = i.ItemName,
                Qty = i.Qty,
                Price = i.Price
            }).ToList(),
            ApprovalHistory = request.Approvals.Select(a => new ApprovalHistoryViewModel
            {
                Status = a.Status,
                Notes = a.Notes,
                ApprovedBy = a.ApprovedBy,
                ApprovedAt = a.ApprovedAt
            }).ToList()
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Process(long id, ApprovalViewModel viewModel)
    {
        if (id != viewModel.RequestId) return NotFound();

        var request = await _context.PurchaseRequests
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null) return NotFound();

        if (request.Status != "Pending")
        {
            TempData["Error"] = "This request has already been processed.";
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid)
        {
            var req = await _context.PurchaseRequests
                .Include(r => r.Items)
                .Include(r => r.Approvals.OrderByDescending(a => a.ApprovedAt))
                .FirstOrDefaultAsync(r => r.Id == id);

            viewModel.RequestNo = req!.RequestNo;
            viewModel.Department = req.Department;
            viewModel.RequestDate = req.RequestDate;
            viewModel.CurrentStatus = req.Status;
            viewModel.GrandTotal = req.GrandTotal;
            viewModel.Items = req.Items.Select(i => new PurchaseRequestItemViewModel
            {
                ItemName = i.ItemName,
                Qty = i.Qty,
                Price = i.Price
            }).ToList();
            viewModel.ApprovalHistory = req.Approvals.Select(a => new ApprovalHistoryViewModel
            {
                Status = a.Status,
                Notes = a.Notes,
                ApprovedBy = a.ApprovedBy,
                ApprovedAt = a.ApprovedAt
            }).ToList();
            return View(viewModel);
        }

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var approval = new Approval
            {
                RequestId = id,
                Status = viewModel.ApprovalStatus,
                Notes = viewModel.Notes,
                ApprovedBy = viewModel.ApprovedBy,
                ApprovedAt = DateTime.UtcNow
            };

            request.Status = viewModel.ApprovalStatus;
            request.UpdatedAt = DateTime.UtcNow;

            _context.Approvals.Add(approval);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation("Request {RequestNo} {Status} by {ApprovedBy}",
                request.RequestNo, viewModel.ApprovalStatus, viewModel.ApprovedBy);

            await _audit.LogAsync(viewModel.ApprovalStatus.ToUpper(), "PurchaseRequest", request.Id,
                HttpContext.Session.GetString("Username"), GetUserId(),
                newValues: new { request.RequestNo, request.Status, Notes = viewModel.Notes });

            TempData["Success"] = $"Request {request.RequestNo} has been {viewModel.ApprovalStatus.ToLower()}.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error processing approval for ID={Id}", id);
            ModelState.AddModelError("", "An error occurred. Please try again.");
            viewModel.Items = request.Items.Select(i => new PurchaseRequestItemViewModel
            {
                ItemName = i.ItemName,
                Qty = i.Qty,
                Price = i.Price
            }).ToList();
            return View(viewModel);
        }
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
        var bytes = _export.ExportToExcel(_export.CreatePurchaseRequestTable(data), "Approvals");
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Approvals_{DateTime.Now:yyyyMMdd}.xlsx");
    }

    private long? GetUserId()
    {
        var id = HttpContext.Session.GetString("UserId");
        return id != null ? long.Parse(id) : null;
    }
}
