

using BiogasApp.Epc.Database.Enums;

namespace BiogasApp.Epc.Business.Drawing;

public enum EpcPfdShape
{
    Tank = 1,
    Clarifier = 2,
    Vessel = 3,
    Filter = 4,
    Membrane = 5,
    Evaporator = 6,
    DosingSkid = 7,
    Reactor = 8
}

public enum EpcPfdStreamKind
{
    Raw = 1,
    Process = 2,
    Treated = 3,
    Sludge = 4,
    Reject = 5,
    Chemical = 6,
    Air = 7,
    Recycle = 8,
    Cake = 9,
    Steam = 10,
    Brine = 11
}

public sealed class EpcPfdNode
{
    public string Tag { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public UnitOperationType UnitType { get; set; }

    public EpcPfdShape Shape { get; set; }

    public int SequenceNo { get; set; }

    public int Column { get; set; }

    public int Row { get; set; }

    public double? FlowM3PerDay { get; set; }

    public List<string> Notes { get; set; } = new();
}

public sealed class EpcPfdStream
{
    public string StreamNo { get; set; } = string.Empty;

    public string? FromTag { get; set; }

    public string? ToTag { get; set; }

    public EpcPfdStreamKind Kind { get; set; }

    public string Label { get; set; } = string.Empty;

    public double? FlowM3PerDay { get; set; }
}

public sealed class EpcPfdModel
{
    public string DrawingNo { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string ProjectName { get; set; } = string.Empty;

    public string ClientName { get; set; } = string.Empty;

    public PlantType PlantType { get; set; }

    public int RevisionNo { get; set; } = 1;

    public List<EpcPfdNode> Nodes { get; set; } = new();

    public List<EpcPfdStream> Streams { get; set; } = new();
}
