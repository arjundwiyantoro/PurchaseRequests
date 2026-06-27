using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PurchaseRequest.Models;

public class PurchaseRequestModel
{
    [Key]
    [Column("id")]
    public long Id { get; set; }

    [Required]
    [MaxLength(50)]
    [Column("request_no")]
    public string RequestNo { get; set; } = string.Empty;

    [Required]
    [Column("request_date")]
    [DataType(DataType.Date)]
    public DateTime RequestDate { get; set; } = DateTime.UtcNow;

    [Required]
    [MaxLength(100)]
    [Column("department")]
    public string Department { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    [Column("status")]
    public string Status { get; set; } = "Pending";

    [Column("grand_total", TypeName = "numeric(15,2)")]
    [DataType(DataType.Currency)]
    public decimal GrandTotal { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<PurchaseRequestItem> Items { get; set; } = new List<PurchaseRequestItem>();
    public ICollection<Approval> Approvals { get; set; } = new List<Approval>();
}
