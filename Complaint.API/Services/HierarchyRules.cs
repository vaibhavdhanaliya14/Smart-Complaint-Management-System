using Complaint.API.Models;

namespace Complaint.API.Services;

/// <summary>
/// Rules of the official unit tree. Pure functions, no database access.
/// Urban: State > UrbanBody > Zone (big cities only) > Ward.
/// Rural: State > District > Block > GramPanchayat.
/// </summary>
public static class HierarchyRules
{
    /// <summary>True when a unit of type <paramref name="child"/> may sit under <paramref name="parent"/>.
    /// A null parent is valid only for a State.</summary>
    public static bool IsValidParent(UnitType child, UnitType? parent) => child switch
    {
        UnitType.State => parent is null,
        UnitType.District => parent == UnitType.State,
        UnitType.UrbanBody => parent == UnitType.State,
        UnitType.Zone => parent == UnitType.UrbanBody,
        UnitType.Ward => parent is UnitType.Zone or UnitType.UrbanBody,
        UnitType.Block => parent == UnitType.District,
        UnitType.GramPanchayat => parent == UnitType.Block,
        _ => false
    };

    /// <summary>True when a user with <paramref name="role"/> may be posted to a unit of <paramref name="unitType"/>.
    /// Citizens have no posting, so only a null unit type is valid for them.</summary>
    public static bool IsValidPosting(UserRole role, UnitType? unitType) => role switch
    {
        UserRole.Citizen => unitType is null,
        UserRole.Worker or UserRole.UnitInCharge => unitType is UnitType.Ward or UnitType.GramPanchayat,
        UserRole.ZoneBlockOfficer => unitType is UnitType.Zone or UnitType.Block,
        UserRole.DistrictOfficer => unitType is UnitType.UrbanBody or UnitType.District,
        UserRole.StateAdmin => unitType == UnitType.State,
        _ => false
    };

    /// <summary>Ward and GramPanchayat units receive complaints directly.</summary>
    public static bool IsLeafUnit(UnitType type) => type is UnitType.Ward or UnitType.GramPanchayat;
}
