using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using PurchaseRequest.Controllers;
using PurchaseRequest.Data;
using PurchaseRequest.Models;
using PurchaseRequest.Services;
using PurchaseRequest.ViewModels;

namespace PurchaseRequest.Tests.Controllers;

public class PurchaseRequestControllerTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly PurchaseRequestController _controller;

    public PurchaseRequestControllerTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        _context = new AppDbContext(options);
        var logger = Mock.Of<ILogger<PurchaseRequestController>>();
        _controller = new PurchaseRequestController(_context, new AuditService(_context), new ExportService(), new PdfService(), null!, logger);

        var httpContext = new DefaultHttpContext();
        var sessionMock = new Mock<ISession>();

        var userIdBytes = Encoding.UTF8.GetBytes("1");
        sessionMock.Setup(s => s.TryGetValue("UserId", out userIdBytes)).Returns(true);

        var userBytes = Encoding.UTF8.GetBytes("admin");
        sessionMock.Setup(s => s.TryGetValue("Username", out userBytes)).Returns(true);

        var deptBytes = Encoding.UTF8.GetBytes("IT");
        sessionMock.Setup(s => s.TryGetValue("Department", out deptBytes)).Returns(true);

        httpContext.Session = sessionMock.Object;
        _controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        _controller.TempData = new Microsoft.AspNetCore.Mvc.ViewFeatures.TempDataDictionary(
            httpContext, Mock.Of<Microsoft.AspNetCore.Mvc.ViewFeatures.ITempDataProvider>());
    }

    public void Dispose() => _context.Dispose();

    private void SetupDepartment(string code, string name, decimal budget = 0)
    {
        _context.Departments.Add(new DepartmentModel
        {
            DeptCode = code, DeptName = name, IsActive = true,
            BudgetLimit = budget, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        });
        _context.SaveChanges();
    }

    [Fact]
    public async Task Create_WithValidData_SavesAndRedirects()
    {
        SetupDepartment("IT", "Information Technology");
        var vm = new PurchaseRequestViewModel
        {
            Department = "Information Technology",
            Items = new List<PurchaseRequestItemViewModel>
            {
                new() { ItemName = "Laptop", Qty = 2, Price = 1000 }
            }
        };

        var result = await _controller.Create(vm);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);

        var pr = await _context.PurchaseRequests.FirstOrDefaultAsync();
        Assert.NotNull(pr);
        Assert.Equal("Information Technology", pr.Department);
        Assert.Equal(2000, pr.GrandTotal);
    }

    [Fact]
    public async Task Create_ExceedsBudget_ReturnsError()
    {
        SetupDepartment("IT", "Information Technology", budget: 1000);
        var vm = new PurchaseRequestViewModel
        {
            Department = "Information Technology",
            Items = new List<PurchaseRequestItemViewModel>
            {
                new() { ItemName = "Laptop", Qty = 3, Price = 1000 }
            }
        };

        var result = await _controller.Create(vm);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.Contains(_controller.ModelState[""]!.Errors, e => e.ErrorMessage.Contains("exceeds"));
        Assert.Empty(await _context.PurchaseRequests.ToListAsync());
    }

    [Fact]
    public async Task Edit_ApprovedRequest_RedirectsWithError()
    {
        var pr = new PurchaseRequestModel
        {
            RequestNo = "PR/IT/001", Department = "IT", Status = "Approved", GrandTotal = 500,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            Items = new List<PurchaseRequestItem>
            {
                new() { ItemName = "Mouse", Qty = 1, Price = 500, Total = 500 }
            }
        };
        _context.PurchaseRequests.Add(pr);
        await _context.SaveChangesAsync();

        SetupDepartment("IT", "Information Technology");
        var result = await _controller.Edit(pr.Id);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
    }

    [Fact]
    public async Task Delete_PendingRequest_RemovesAndRedirects()
    {
        var pr = new PurchaseRequestModel
        {
            RequestNo = "PR/IT/del", Department = "IT", Status = "Pending", GrandTotal = 100,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        _context.PurchaseRequests.Add(pr);
        await _context.SaveChangesAsync();

        var result = await _controller.Delete(pr.Id);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Null(await _context.PurchaseRequests.FindAsync(pr.Id));
    }

    [Fact]
    public async Task Delete_ApprovedRequest_ReturnsError()
    {
        var pr = new PurchaseRequestModel
        {
            RequestNo = "PR/IT/appr", Department = "IT", Status = "Approved", GrandTotal = 100,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        _context.PurchaseRequests.Add(pr);
        await _context.SaveChangesAsync();

        var result = await _controller.Delete(pr.Id);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.NotNull(await _context.PurchaseRequests.FindAsync(pr.Id));
    }
}
