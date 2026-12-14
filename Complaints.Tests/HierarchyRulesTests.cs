using Complaint.API.Models;
using Complaint.API.Services;

namespace Complaints.Tests;

public class HierarchyRulesTests
{
    [Theory]
    [InlineData(UnitType.State, null)]
    [InlineData(UnitType.District, UnitType.State)]
    [InlineData(UnitType.UrbanBody, UnitType.State)]
    [InlineData(UnitType.Zone, UnitType.UrbanBody)]
    [InlineData(UnitType.Ward, UnitType.Zone)]
    [InlineData(UnitType.Ward, UnitType.UrbanBody)] // town with no zones
    [InlineData(UnitType.Block, UnitType.District)]
    [InlineData(UnitType.GramPanchayat, UnitType.Block)]
    public void IsValidParent_AcceptsOfficialChain(UnitType child, UnitType? parent)
    {
        Assert.True(HierarchyRules.IsValidParent(child, parent));
    }

    [Theory]
    [InlineData(UnitType.State, UnitType.State)]
    [InlineData(UnitType.District, null)]
    [InlineData(UnitType.UrbanBody, UnitType.District)]
    [InlineData(UnitType.Zone, UnitType.State)]
    [InlineData(UnitType.Ward, UnitType.Block)]
    [InlineData(UnitType.Ward, UnitType.District)]
    [InlineData(UnitType.Block, UnitType.UrbanBody)]
    [InlineData(UnitType.GramPanchayat, UnitType.District)]
    [InlineData(UnitType.GramPanchayat, UnitType.Zone)]
    public void IsValidParent_RejectsWrongParent(UnitType child, UnitType? parent)
    {
        Assert.False(HierarchyRules.IsValidParent(child, parent));
    }

    [Theory]
    [InlineData(UserRole.Citizen, null)]
    [InlineData(UserRole.Worker, UnitType.Ward)]
    [InlineData(UserRole.Worker, UnitType.GramPanchayat)]
    [InlineData(UserRole.UnitInCharge, UnitType.Ward)]
    [InlineData(UserRole.UnitInCharge, UnitType.GramPanchayat)]
    [InlineData(UserRole.ZoneBlockOfficer, UnitType.Zone)]
    [InlineData(UserRole.ZoneBlockOfficer, UnitType.Block)]
    [InlineData(UserRole.DistrictOfficer, UnitType.UrbanBody)]
    [InlineData(UserRole.DistrictOfficer, UnitType.District)]
    [InlineData(UserRole.StateAdmin, UnitType.State)]
    public void IsValidPosting_AcceptsMatchingLevel(UserRole role, UnitType? unitType)
    {
        Assert.True(HierarchyRules.IsValidPosting(role, unitType));
    }

    [Theory]
    [InlineData(UserRole.Citizen, UnitType.Ward)]
    [InlineData(UserRole.Worker, null)]
    [InlineData(UserRole.Worker, UnitType.Zone)]
    [InlineData(UserRole.UnitInCharge, UnitType.Block)]
    [InlineData(UserRole.ZoneBlockOfficer, UnitType.Ward)]
    [InlineData(UserRole.DistrictOfficer, UnitType.State)]
    [InlineData(UserRole.StateAdmin, UnitType.District)]
    [InlineData(UserRole.StateAdmin, null)]
    public void IsValidPosting_RejectsWrongLevel(UserRole role, UnitType? unitType)
    {
        Assert.False(HierarchyRules.IsValidPosting(role, unitType));
    }

    [Theory]
    [InlineData(UnitType.Ward, true)]
    [InlineData(UnitType.GramPanchayat, true)]
    [InlineData(UnitType.Zone, false)]
    [InlineData(UnitType.Block, false)]
    public void IsLeafUnit_OnlyWardAndGramPanchayat(UnitType type, bool expected)
    {
        Assert.Equal(expected, HierarchyRules.IsLeafUnit(type));
    }
}
