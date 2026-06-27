using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using PurchaseRequest.Controllers;
using PurchaseRequest.Data;
using PurchaseRequest.Models;

namespace PurchaseRequest.Tests.Controllers;

public class DashboardControllerTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly DashboardController _controller;

    public DashboardControllerTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new AppDbContext(options);
        var logger = Mock.Of<ILogger<DashboardController>>();
        _controller = new DashboardController(_context, logger);

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task Index_ReturnsCorrectCounts()
    {
        _context.PurchaseRequests.AddRange(
            new PurchaseRequestModel { RequestNo = "P1", Department = "IT", Status = "Pending", GrandTotal = 100, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new PurchaseRequestModel { RequestNo = "P2", Department = "IT", Status = "Approved", GrandTotal = 200, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new PurchaseRequestModel { RequestNo = "P3", Department = "IT", Status = "Approved", GrandTotal = 300, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new PurchaseRequestModel { RequestNo = "P4", Department = "IT", Status = "Rejected", GrandTotal = 400, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new PurchaseRequestModel { RequestNo = "P5", Department = "IT", Status = "Pending", GrandTotal = 500, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
        );
        await _context.SaveChangesAsync();

        var result = await _controller.Index();

        var viewResult = Assert.IsType<ViewResult>(result);
        var vm = Assert.IsType<ViewModels.DashboardViewModel>(viewResult.Model);
        Assert.Equal(5, vm.TotalRequest);
        Assert.Equal(2, vm.TotalApproved);
        Assert.Equal(1, vm.TotalRejected);
        Assert.Equal(2, vm.TotalPending);
    }

    [Fact]
    public async Task Index_EmptyDatabase_ReturnsZeroCounts()
    {
        var result = await _controller.Index();

        var viewResult = Assert.IsType<ViewResult>(result);
        var vm = Assert.IsType<ViewModels.DashboardViewModel>(viewResult.Model);
        Assert.Equal(0, vm.TotalRequest);
        Assert.Equal(0, vm.TotalApproved);
        Assert.Equal(0, vm.TotalRejected);
        Assert.Equal(0, vm.TotalPending);
    }
}
