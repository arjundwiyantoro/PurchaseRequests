using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PurchaseRequest.Data;
using PurchaseRequest.Models;
using PurchaseRequest.Services;

namespace PurchaseRequest.Controllers;

public class DepartmentController : Controller
{
    private readonly AppDbContext _context;
    private readonly AuditService _audit;
    private readonly ExportService _export;
    private readonly ILogger<DepartmentController> _logger;

    public DepartmentController(AppDbContext context, AuditService audit, ExportService export, ILogger<DepartmentController> logger)
    {
        _context = context;
        _audit = audit;
        _export = export;
        _logger = logger;
    }

    private bool IsAdmin()
    {
        return HttpContext.Session.GetString("Role") == "Admin";
    }

    public async Task<IActionResult> Index()
    {
        if (!IsAdmin()) return Forbid();

        var departments = await _context.Departments
            .OrderBy(d => d.DeptCode)
            .ToListAsync();
        return View(departments);
    }

    public IActionResult Create()
    {
        if (!IsAdmin()) return Forbid();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DepartmentModel model)
    {
        if (!IsAdmin()) return Forbid();
        if (!ModelState.IsValid) return View(model);

        var exists = await _context.Departments.AnyAsync(d => d.DeptCode == model.DeptCode);
        if (exists)
        {
            ModelState.AddModelError("DeptCode", "Department code already exists.");
            return View(model);
        }

        model.CreatedAt = DateTime.UtcNow;
        model.UpdatedAt = DateTime.UtcNow;

        _context.Departments.Add(model);
        await _context.SaveChangesAsync();

        await _audit.LogAsync("CREATE", "Department", model.Id,
            HttpContext.Session.GetString("Username"), GetUserId(),
            newValues: new { model.DeptCode, model.DeptName, model.BudgetLimit });

        _logger.LogInformation("Department created: {DeptCode} - {DeptName}", model.DeptCode, model.DeptName);
        TempData["Success"] = "Department created successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(long? id)
    {
        if (!IsAdmin()) return Forbid();
        if (id == null) return NotFound();

        var dept = await _context.Departments.FindAsync(id);
        if (dept == null) return NotFound();

        return View(dept);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, DepartmentModel model)
    {
        if (!IsAdmin()) return Forbid();
        if (id != model.Id) return NotFound();
        if (!ModelState.IsValid) return View(model);

        var exists = await _context.Departments.AnyAsync(d => d.DeptCode == model.DeptCode && d.Id != id);
        if (exists)
        {
            ModelState.AddModelError("DeptCode", "Department code already exists.");
            return View(model);
        }

        var dept = await _context.Departments.FindAsync(id);
        if (dept == null) return NotFound();

        dept.DeptCode = model.DeptCode;
        dept.DeptName = model.DeptName;
        dept.CostCenterCode = model.CostCenterCode;
        dept.BudgetLimit = model.BudgetLimit;
        dept.Description = model.Description;
        dept.IsActive = model.IsActive;
        dept.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        await _audit.LogAsync("UPDATE", "Department", dept.Id,
            HttpContext.Session.GetString("Username"), GetUserId(),
            newValues: new { dept.DeptCode, dept.DeptName, dept.BudgetLimit, dept.IsActive });

        _logger.LogInformation("Department updated: {DeptCode}", dept.DeptCode);
        TempData["Success"] = "Department updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(long id)
    {
        if (!IsAdmin()) return Forbid();

        var dept = await _context.Departments.FindAsync(id);
        if (dept == null) return NotFound();

        _context.Departments.Remove(dept);
        await _context.SaveChangesAsync();

        await _audit.LogAsync("DELETE", "Department", dept.Id,
            HttpContext.Session.GetString("Username"), GetUserId(),
            oldValues: new { dept.DeptCode, dept.DeptName });

        _logger.LogInformation("Department deleted: {DeptCode}", dept.DeptCode);
        TempData["Success"] = "Department deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Export()
    {
        if (!IsAdmin()) return Forbid();
        var data = await _context.Departments.OrderBy(d => d.DeptCode).ToListAsync();
        var bytes = _export.ExportToExcel(_export.CreateDepartmentTable(data), "Departments");
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Departments_{DateTime.Now:yyyyMMdd}.xlsx");
    }

    private long? GetUserId()
    {
        var id = HttpContext.Session.GetString("UserId");
        return id != null ? long.Parse(id) : null;
    }
}
