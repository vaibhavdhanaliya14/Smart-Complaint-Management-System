namespace Complaint.API.Models;

// All enums are stored as text in the database (see ApplicationDbContext).

public enum UnitType
{
    State,
    District,
    UrbanBody,
    Zone,
    Ward,
    Block,
    GramPanchayat
}

public enum UrbanBodyKind
{
    NagarNigam,
    NagarPalika,
    NagarPanchayat
}

public enum UserRole
{
    Citizen,
    Worker,
    UnitInCharge,
    ZoneBlockOfficer,
    DistrictOfficer,
    StateAdmin
}

public enum ComplaintCategory
{
    GarbageDump,
    OverflowingBin,
    SweepingNotDone,
    DeadAnimal,
    BurningGarbage
}

public enum ComplaintStatus
{
    Pending,
    Assigned,
    InProgress,
    Resolved,
    Rejected,
    Escalated,
    Closed
}
