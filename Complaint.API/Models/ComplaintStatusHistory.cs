namespace Complaint.API.Models;

/// <summary>
/// One row per status change. Written for every transition, including the ones
/// made by the escalation job (ChangedById is null then).
/// </summary>
public class ComplaintStatusHistory
{
    public int Id { get; set; }

    public int ComplaintId { get; set; }
    public ComplaintModel? Complaint { get; set; }

    public ComplaintStatus FromStatus { get; set; }
    public ComplaintStatus ToStatus { get; set; }

    public int? ChangedById { get; set; }
    public User? ChangedBy { get; set; }

    /// <summary>Reason or comment, for example a rejection reason.</summary>
    public string? Note { get; set; }

    /// <summary>Evidence photo for this change, for example the new photo on reopen.</summary>
    public string? PhotoPath { get; set; }

    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}
