namespace Complaint.API.DTOs;

public class ComplaintResponseDto
{
    public int Id { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? Landmark { get; set; }
    public string BeforePhotoPath { get; set; } = string.Empty;
    public string? AfterPhotoPath { get; set; }
    public int? AdminUnitId { get; set; }
    public string? AdminUnitName { get; set; }
    public string? AdminUnitNameHi { get; set; }
    public bool IsRoutingApproximate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DueAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public int EscalationLevel { get; set; }
    public int? CitizenRating { get; set; }
    public int ReopenCount { get; set; }
    public string? RejectionReason { get; set; }
}
