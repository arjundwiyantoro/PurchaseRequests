using System.ComponentModel.DataAnnotations;

namespace PurchaseRequest.ViewModels;

public class PurchaseRequestViewModel
{
    public long? Id { get; set; }

    [Display(Name = "Request Number")]
    [MaxLength(50)]
    public string RequestNo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Request date is required")]
    [Display(Name = "Request Date")]
    [DataType(DataType.Date)]
    public DateTime RequestDate { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "Department is required")]
    [Display(Name = "Department")]
    [MaxLength(100)]
    public string Department { get; set; } = string.Empty;

    public string Status { get; set; } = "Pending";
    public decimal GrandTotal { get; set; }

    [Required(ErrorMessage = "At least one item is required")]
    [MinLength(1, ErrorMessage = "At least one item is required")]
    public List<PurchaseRequestItemViewModel> Items { get; set; } = new();
}

public class PurchaseRequestItemViewModel
{
    public long? Id { get; set; }

    [Required(ErrorMessage = "Item name is required")]
    [Display(Name = "Item Name")]
    [MaxLength(255)]
    public string ItemName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Quantity is required")]
    [Display(Name = "Qty")]
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
    public int Qty { get; set; } = 1;

    [Required(ErrorMessage = "Price is required")]
    [Display(Name = "Price")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Price must be greater than 0")]
    public decimal Price { get; set; }

    public decimal Total => Qty * Price;
}
