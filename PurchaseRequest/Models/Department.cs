using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PurchaseRequest.Models;

public class DepartmentModel
{
    [Key]
    [Column("id")]
    public long Id { get; set; }

    [Required]
    [MaxLength(10)]
    [Column("dept_code")]
    public string DeptCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    [Column("dept_name")]
    public string DeptName { get; set; } = string.Empty;

    [MaxLength(20)]
    [Column("cost_center_code")]
    public string? CostCenterCode { get; set; }

    [Column("budget_limit", TypeName = "numeric(15,2)")]
    public decimal BudgetLimit { get; set; }

    [Column("description")]
    public string? Description { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
