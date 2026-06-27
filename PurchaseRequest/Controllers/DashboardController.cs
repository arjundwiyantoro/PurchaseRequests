using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PurchaseRequest.Data;
using PurchaseRequest.ViewModels;

namespace PurchaseRequest.Controllers;

public class DashboardController : Controller
{
    private readonly AppDbContext _context;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(AppDbContext context, ILogger<DashboardController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var totalRequest = await _context.PurchaseRequests.CountAsync();
        var totalApproved = await _context.PurchaseRequests.CountAsync(r => r.Status == "Approved");
        var totalRejected = await _context.PurchaseRequests.CountAsync(r => r.Status == "Rejected");
        var totalPending = await _context.PurchaseRequests.CountAsync(r => r.Status == "Pending");

        var viewModel = new DashboardViewModel
        {
            TotalRequest = totalRequest,
            TotalApproved = totalApproved,
            TotalRejected = totalRejected,
            TotalPending = totalPending
        };

        _logger.LogInformation("Dashboard loaded: Total={Total}, Approved={Approved}, Rejected={Rejected}, Pending={Pending}",
            totalRequest, totalApproved, totalRejected, totalPending);

        return View(viewModel);
    }
}
