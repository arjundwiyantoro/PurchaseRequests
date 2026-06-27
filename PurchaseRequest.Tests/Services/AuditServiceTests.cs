using Microsoft.EntityFrameworkCore;
using PurchaseRequest.Data;
using PurchaseRequest.Services;

namespace PurchaseRequest.Tests.Services;

public class AuditServiceTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly AuditService _auditService;

    public AuditServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new AppDbContext(options);
        _auditService = new AuditService(_context);
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task LogAsync_CreatesAuditWithNewValues()
    {
        await _auditService.LogAsync("CREATE", "PurchaseRequest", 1,
            "admin", 1,
            newValues: new { No = "PR-001", Total = 50000 });

        var log = await _context.AuditLogs.FirstOrDefaultAsync();
        Assert.NotNull(log);
        Assert.Equal("CREATE", log.Action);
        Assert.Equal("PurchaseRequest", log.EntityType);
        Assert.Equal(1, log.EntityId);
        Assert.Equal("admin", log.Username);
        Assert.Contains("PR-001", log.NewValues);
        Assert.Null(log.OldValues);
    }

    [Fact]
    public async Task LogAsync_CreatesAuditWithOldValues()
    {
        await _auditService.LogAsync("DELETE", "PurchaseRequest", 2,
            "admin", 1,
            oldValues: new { No = "PR-002", Total = 100000 });

        var log = await _context.AuditLogs.FirstOrDefaultAsync();
        Assert.NotNull(log);
        Assert.Equal("DELETE", log.Action);
        Assert.NotNull(log.OldValues);
        Assert.Contains("PR-002", log.OldValues);
        Assert.Null(log.NewValues);
    }

    [Fact]
    public async Task LogAsync_CreatesAuditWithBothValues()
    {
        await _auditService.LogAsync("UPDATE", "Department", 3,
            "admin", 1,
            oldValues: new { Name = "Old" },
            newValues: new { Name = "New" });

        var log = await _context.AuditLogs.FirstOrDefaultAsync();
        Assert.NotNull(log);
        Assert.Contains("Old", log.OldValues);
        Assert.Contains("New", log.NewValues);
    }

    [Fact]
    public async Task LogAsync_NullValues_DoesNotThrow()
    {
        await _auditService.LogAsync("LOGIN", "User", 4, "staff", 2);

        var log = await _context.AuditLogs.FirstOrDefaultAsync();
        Assert.NotNull(log);
        Assert.Null(log.OldValues);
        Assert.Null(log.NewValues);
    }
}
