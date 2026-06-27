using Microsoft.EntityFrameworkCore;
using PurchaseRequest.Models;

namespace PurchaseRequest.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Models.PurchaseRequestModel> PurchaseRequests { get; set; }
    public DbSet<Models.PurchaseRequestItem> PurchaseRequestItems { get; set; }
    public DbSet<Models.Approval> Approvals { get; set; }
    public DbSet<Models.UserModel> Users { get; set; }
    public DbSet<Models.DepartmentModel> Departments { get; set; }
    public DbSet<Models.AuditLog> AuditLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Models.PurchaseRequestModel>(entity =>
        {
            entity.ToTable("purchase_requests");
            entity.HasIndex(e => e.RequestNo).IsUnique();
        });

        modelBuilder.Entity<Models.PurchaseRequestItem>(entity =>
        {
            entity.ToTable("purchase_request_items");

            entity.HasOne(i => i.Request)
                  .WithMany(r => r.Items)
                  .HasForeignKey(i => i.RequestId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Models.Approval>(entity =>
        {
            entity.ToTable("approvals");

            entity.HasOne(a => a.Request)
                  .WithMany(r => r.Approvals)
                  .HasForeignKey(a => a.RequestId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Models.UserModel>(entity =>
        {
            entity.ToTable("users");
            entity.HasIndex(e => e.Username).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
        });

        modelBuilder.Entity<Models.DepartmentModel>(entity =>
        {
            entity.ToTable("departments");
            entity.HasIndex(e => e.DeptCode).IsUnique();
            entity.HasIndex(e => e.CostCenterCode).IsUnique();
        });

        modelBuilder.Entity<Models.AuditLog>(entity =>
        {
            entity.ToTable("audit_logs");
        });
    }
}
