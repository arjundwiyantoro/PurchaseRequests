using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PurchaseRequest.Data;
using PurchaseRequest.Services;

namespace PurchaseRequest.Controllers;

public class AuditTrailController : Controller
{
    private readonly AppDbContext _context;
    private readonly ExportService _export;

    public AuditTrailController(AppDbContext context, ExportService export)
    {
        _context = context;
        _export = export;
    }

    private bool IsAdmin()
    {
        return HttpContext.Session.GetString("Role") == "Admin";
    }

    public async Task<IActionResult> Index()
    {
        if (!IsAdmin()) return Forbid();

        var logs = await _context.AuditLogs
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync();

        return View(logs);
    }

    public async Task<IActionResult> Export()
    {
        if (!IsAdmin()) return Forbid();

        var logs = await _context.AuditLogs
            .OrderByDescending(l => l.CreatedAt)
            .Take(5000)
            .ToListAsync();

        var bytes = _export.ExportToExcel(_export.CreateAuditLogTable(logs), "Audit Trail");
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"AuditTrail_{DateTime.Now:yyyyMMdd}.xlsx");
    }
}
