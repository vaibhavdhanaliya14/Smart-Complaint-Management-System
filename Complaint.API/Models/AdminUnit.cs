using System.Text.Json.Serialization;

namespace Complaint.API.Models;

/// <summary>
/// One node of the official local government tree. Both tracks share this table:
/// urban: State > UrbanBody > Zone (big cities only) > Ward;
/// rural: State > District > Block > GramPanchayat.
/// The parent link defines the escalation chain.
/// </summary>
public class AdminUnit
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NameHi { get; set; } = string.Empty;
    public UnitType Type { get; set; }

    /// <summary>Set only when Type is UrbanBody.</summary>
    public UrbanBodyKind? UrbanBodyKind { get; set; }

    public int? ParentId { get; set; }
    public AdminUnit? Parent { get; set; }

    [JsonIgnore]
    public ICollection<AdminUnit> Children { get; set; } = new List<AdminUnit>();

    /// <summary>Official Local Government Directory code, when known.</summary>
    public string? LgdCode { get; set; }

    /// <summary>Polygon for Ward and GramPanchayat units, as GeoJSON.</summary>
    public string? BoundaryGeoJson { get; set; }

    public double? CenterLat { get; set; }
    public double? CenterLng { get; set; }
}
