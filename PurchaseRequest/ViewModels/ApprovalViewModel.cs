using System.ComponentModel.DataAnnotations;

namespace PurchaseRequest.ViewModels;

public class ApprovalViewModel
{
    public long RequestId { get; set; }
    public string RequestNo { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public DateTime RequestDate { get; set; }
    public string CurrentStatus { get; set; } = string.Empty;
    public decimal GrandTotal { get; set; }
    public List<ApprovalHistoryViewModel> ApprovalHistory { get; set; } = new();
    public List<PurchaseRequestItemViewModel> Items { get; set; } = new();

    [Required(ErrorMessage = "Approval status is required")]
    [Display(Name = "Status")]
    public string ApprovalStatus { get; set; } = string.Empty;

    [Display(Name = "Notes")]
    [DataType(DataType.MultilineText)]
    public string? Notes { get; set; }

    [Display(Name = "Approved By")]
    [MaxLength(100)]
    public string? ApprovedBy { get; set; }
}

public class ApprovalHistoryViewModel
{
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
}
