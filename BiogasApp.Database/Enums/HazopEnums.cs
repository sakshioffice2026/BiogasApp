namespace BiogasApp.Database.Enums;

public enum HazopStatus
{
    Draft = 0,
    InReview = 1,
    Approved = 2
}

public enum GuideWord
{
    No = 0,
    More = 1,
    Less = 2,
    Reverse = 3,
    OtherThan = 4
}

public enum HazopParameter
{
    Flow = 0,
    Pressure = 1,
    Temperature = 2,
    Level = 3,
    Composition = 4
}

public enum RiskLevel
{
    Low = 0,
    Medium = 1,
    High = 2
}

public enum HazopActionStatus
{
    Open = 0,
    InProgress = 1,
    Closed = 2
}