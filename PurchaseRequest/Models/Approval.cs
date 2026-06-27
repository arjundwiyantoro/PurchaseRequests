using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PurchaseRequest.Models;

public class Approval
{
    [Key]
    [Column("id")]
    public long Id { get; set; }

    [Required]
    [Column("request_id")]
    public long RequestId { get; set; }

    [Required]
    [MaxLength(50)]
    [Column("status")]
    public string Status { get; set; } = string.Empty;

    [Column("notes")]
    [DataType(DataType.MultilineText)]
    public string? Notes { get; set; }

    [MaxLength(100)]
    [Column("approved_by")]
    public string? ApprovedBy { get; set; }

    [Column("approved_at")]
    public DateTime? ApprovedAt { get; set; }

    [ForeignKey("RequestId")]
    public PurchaseRequestModel? Request { get; set; }
}
