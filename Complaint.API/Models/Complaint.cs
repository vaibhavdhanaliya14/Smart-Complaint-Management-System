namespace Complaint.API.Models;

public class Complaint
{
    public int Id { get; set; }
    public ComplaintCategory Category { get; set; }

    public double Latitude { get; set; }
    public double Longitude { get; set; }

    /// <summary>GPS accuracy reported by the browser, in metres.</summary>
    public double LocationAccuracyM { get; set; }

    public string? Landmark { get; set; }

    public string BeforePhotoPath { get; set; } = string.Empty;
    public string? AfterPhotoPath { get; set; }

    public ComplaintStatus Status { get; set; } = ComplaintStatus.Pending;

    /// <summary>The citizen who reported it.</summary>
    public int UserId { get; set; }
    public User? User { get; set; }

    /// <summary>Ward or gram panchayat found by routing; null means the unrouted queue.</summary>
    public int? AdminUnitId { get; set; }
    public AdminUnit? AdminUnit { get; set; }

    /// <summary>True when routing used the nearest unit center instead of a boundary match.</summary>
    public bool IsRoutingApproximate { get; set; }

    /// <summary>The unit that currently owns the complaint; moves up the tree on escalation.</summary>
    public int? CurrentOwnerUnitId { get; set; }
    public AdminUnit? CurrentOwnerUnit { get; set; }

    public int? AssignedWorkerId { get; set; }
    public User? AssignedWorker { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DueAt { get; set; }
    public DateTime? ResolvedAt { get; set; }

    /// <summary>0 means not escalated.</summary>
    public int EscalationLevel { get; set; }

    /// <summary>1 to 3 (sad, neutral, happy).</summary>
    public int? CitizenRating { get; set; }

    public int ReopenCount { get; set; }
    public string? RejectionReason { get; set; }

    public ICollection<ComplaintStatusHistory> History { get; set; } = new List<ComplaintStatusHistory>();
}
