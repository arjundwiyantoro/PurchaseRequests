using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PurchaseRequest.Models;

public class PurchaseRequestItem
{
    [Key]
    [Column("id")]
    public long Id { get; set; }

    [Required]
    [Column("request_id")]
    public long RequestId { get; set; }

    [Required]
    [MaxLength(255)]
    [Column("item_name")]
    public string ItemName { get; set; } = string.Empty;

    [Required]
    [Column("qty")]
    public int Qty { get; set; }

    [Required]
    [Column("price", TypeName = "numeric(15,2)")]
    [DataType(DataType.Currency)]
    public decimal Price { get; set; }

    [Column("total", TypeName = "numeric(15,2)")]
    [DataType(DataType.Currency)]
    public decimal Total { get; set; }

    [ForeignKey("RequestId")]
    public PurchaseRequestModel? Request { get; set; }
}
