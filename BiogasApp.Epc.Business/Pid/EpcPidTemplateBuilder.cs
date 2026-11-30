using BiogasApp.Epc.Database.Enums;
using PidInstrumentType = BiogasApp.Database.Enums.PidInstrumentType;
using PidMedium = BiogasApp.Database.Enums.PidMedium;
using PidSymbolType = BiogasApp.Database.Enums.PidSymbolType;
using PidValveType = BiogasApp.Database.Enums.PidValveType;

namespace BiogasApp.Epc.Business.Pid;

public sealed record EpcPidValveSpec(
    PidValveType Type,
    bool OnInlet,
    decimal? SizeMm = null,
    bool NormallyOpen = true);

public sealed record EpcPidInstrumentSpec(
    PidInstrumentType Type,
    string Service,
    string? Unit = null,
    decimal? RangeMin = null,
    decimal? RangeMax = null);

public sealed record EpcPidUnitTemplate(
    UnitOperationType UnitType,
    PidSymbolType Symbol,
    PidMedium InMedium,
    PidMedium OutMedium,
    bool HasFeedPump,
    bool HasBlower,
    PidMedium? SecondaryOutMedium,
    IReadOnlyList<EpcPidValveSpec> Valves,
    IReadOnlyList<EpcPidInstrumentSpec> Instruments);

public static class EpcPidTemplateBuilder
{
    public const decimal DefaultLineSizeMm = 100m;

    public static EpcPidUnitTemplate Get(UnitOperationType unitType) => unitType switch
    {
        UnitOperationType.ScreenChamber => T(unitType, PidSymbolType.Tank, PidMedium.Water, PidMedium.Water,
            valves: new[] { V(PidValveType.Gate, false) },
            instruments: new[] { I(PidInstrumentType.LS, "High level") }),

        UnitOperationType.OilGreaseTrap => T(unitType, PidSymbolType.Tank, PidMedium.Water, PidMedium.Water,
            valves: new[] { V(PidValveType.Gate, false) },
            instruments: new[] { I(PidInstrumentType.LS, "High level") }),

        UnitOperationType.Equalization => T(unitType, PidSymbolType.Tank, PidMedium.Water, PidMedium.Water,
            pump: true,
            valves: new[] { V(PidValveType.Ball, true), V(PidValveType.Check, false), V(PidValveType.Ball, false) },
            instruments: new[]
            {
                I(PidInstrumentType.LT, "Tank level", "%", 0, 100),
                I(PidInstrumentType.AT, "pH", "pH", 0, 14),
                I(PidInstrumentType.FT, "Discharge flow", "m3/h")
            }),

        UnitOperationType.ChemicalDosing => T(unitType, PidSymbolType.DosingSkid, PidMedium.Chemical, PidMedium.Chemical,
            valves: new[] { V(PidValveType.Ball, true, 25m), V(PidValveType.Check, false, 25m) },
            instruments: new[]
            {
                I(PidInstrumentType.LT, "Chemical tank level", "%", 0, 100),
                I(PidInstrumentType.FT, "Dosing flow", "L/h")
            }),

        UnitOperationType.PrimaryClarifier => T(unitType, PidSymbolType.Clarifier, PidMedium.Water, PidMedium.Water,
            secondary: PidMedium.Sludge,
            valves: new[] { V(PidValveType.Gate, true), V(PidValveType.Ball, false) },
            instruments: new[] { I(PidInstrumentType.LS, "Sludge level") }),

        UnitOperationType.Aeration => T(unitType, PidSymbolType.Tank, PidMedium.Water, PidMedium.Water,
            blower: true,
            valves: new[] { V(PidValveType.Butterfly, true), V(PidValveType.Check, false, 150m) },
            instruments: new[]
            {
                I(PidInstrumentType.AT, "Dissolved oxygen", "mg/L", 0, 10),
                I(PidInstrumentType.LT, "Tank level", "%", 0, 100),
                I(PidInstrumentType.PT, "Air header pressure", "bar", 0, 1)
            }),

        UnitOperationType.Mbbr => T(unitType, PidSymbolType.Tank, PidMedium.Water, PidMedium.Water,
            blower: true,
            valves: new[] { V(PidValveType.Butterfly, true), V(PidValveType.Check, false, 150m) },
            instruments: new[]
            {
                I(PidInstrumentType.AT, "Dissolved oxygen", "mg/L", 0, 10),
                I(PidInstrumentType.LT, "Tank level", "%", 0, 100)
            }),

        UnitOperationType.SecondaryClarifier => T(unitType, PidSymbolType.Clarifier, PidMedium.Water, PidMedium.Water,
            secondary: PidMedium.Sludge,
            valves: new[] { V(PidValveType.Gate, true), V(PidValveType.Ball, false), V(PidValveType.Check, false) },
            instruments: new[] { I(PidInstrumentType.LS, "Sludge level") }),

        UnitOperationType.SludgeThickener => T(unitType, PidSymbolType.Clarifier, PidMedium.Sludge, PidMedium.Sludge,
            secondary: PidMedium.Water,
            pump: true,
            valves: new[] { V(PidValveType.Ball, true), V(PidValveType.Check, false), V(PidValveType.Ball, false) },
            instruments: new[] { I(PidInstrumentType.LS, "Sludge level") }),

        UnitOperationType.FilterPress => T(unitType, PidSymbolType.Filter, PidMedium.Sludge, PidMedium.Water,
            pump: true,
            valves: new[] { V(PidValveType.Ball, true), V(PidValveType.Check, true), V(PidValveType.Ball, false) },
            instruments: new[] { I(PidInstrumentType.PT, "Feed pressure", "bar", 0, 16) }),

        UnitOperationType.PressureSandFilter => T(unitType, PidSymbolType.Filter, PidMedium.Water, PidMedium.Water,
            pump: true,
            valves: new[] { V(PidValveType.Butterfly, true), V(PidValveType.Butterfly, false), V(PidValveType.Check, true) },
            instruments: new[]
            {
                I(PidInstrumentType.PT, "Inlet pressure", "bar", 0, 10),
                I(PidInstrumentType.PT, "Outlet pressure", "bar", 0, 10),
                I(PidInstrumentType.FT, "Filtrate flow", "m3/h")
            }),

        UnitOperationType.ActivatedCarbonFilter => T(unitType, PidSymbolType.Filter, PidMedium.Water, PidMedium.Water,
            pump: true,
            valves: new[] { V(PidValveType.Butterfly, true), V(PidValveType.Butterfly, false), V(PidValveType.Check, true) },
            instruments: new[]
            {
                I(PidInstrumentType.PT, "Inlet pressure", "bar", 0, 10),
                I(PidInstrumentType.PT, "Outlet pressure", "bar", 0, 10),
                I(PidInstrumentType.FT, "Filtrate flow", "m3/h")
            }),

        UnitOperationType.UltraFiltration => T(unitType, PidSymbolType.Membrane, PidMedium.Water, PidMedium.TreatedWater,
            pump: true,
            valves: new[] { V(PidValveType.Ball, true), V(PidValveType.Solenoid, true), V(PidValveType.Ball, false) },
            instruments: new[]
            {
                I(PidInstrumentType.PT, "Feed pressure", "bar", 0, 6),
                I(PidInstrumentType.FT, "Permeate flow", "m3/h"),
                I(PidInstrumentType.AT, "Permeate turbidity", "NTU", 0, 5)
            }),

        UnitOperationType.ReverseOsmosis => T(unitType, PidSymbolType.Membrane, PidMedium.Water, PidMedium.TreatedWater,
            secondary: PidMedium.Brine,
            pump: true,
            valves: new[] { V(PidValveType.Ball, true), V(PidValveType.Check, true), V(PidValveType.Control, false) },
            instruments: new[]
            {
                I(PidInstrumentType.PT, "High pressure feed", "bar", 0, 80),
                I(PidInstrumentType.FT, "Permeate flow", "m3/h"),
                I(PidInstrumentType.FT, "Reject flow", "m3/h"),
                I(PidInstrumentType.AT, "Permeate conductivity", "uS/cm", 0, 2000)
            }),

        UnitOperationType.MultiEffectEvaporator => T(unitType, PidSymbolType.Evaporator, PidMedium.Water, PidMedium.Condensate,
            secondary: PidMedium.Brine,
            pump: true,
            valves: new[] { V(PidValveType.Ball, true), V(PidValveType.Control, true, 50m), V(PidValveType.Ball, false) },
            instruments: new[]
            {
                I(PidInstrumentType.TT, "Steam temperature", "C", 0, 200),
                I(PidInstrumentType.PT, "Steam pressure", "bar", 0, 10),
                I(PidInstrumentType.LT, "Effect level", "%", 0, 100),
                I(PidInstrumentType.FT, "Feed flow", "m3/h")
            }),

        UnitOperationType.PhNeutralization => T(unitType, PidSymbolType.Tank, PidMedium.Water, PidMedium.Water,
            valves: new[] { V(PidValveType.Gate, true), V(PidValveType.Gate, false) },
            instruments: new[]
            {
                I(PidInstrumentType.AT, "pH", "pH", 0, 14),
                I(PidInstrumentType.LT, "Tank level", "%", 0, 100)
            }),

        UnitOperationType.CoagulationFlocculation => T(unitType, PidSymbolType.Tank, PidMedium.Water, PidMedium.Water,
            valves: new[] { V(PidValveType.Gate, true), V(PidValveType.Gate, false) },
            instruments: new[] { I(PidInstrumentType.LT, "Tank level", "%", 0, 100) }),

        UnitOperationType.DafApiSeparator => T(unitType, PidSymbolType.Clarifier, PidMedium.Water, PidMedium.Water,
            secondary: PidMedium.Sludge,
            pump: true,
            valves: new[] { V(PidValveType.Ball, true), V(PidValveType.Check, true), V(PidValveType.Ball, false) },
            instruments: new[]
            {
                I(PidInstrumentType.LT, "Tank level", "%", 0, 100),
                I(PidInstrumentType.PT, "Saturator pressure", "bar", 0, 8)
            }),

        UnitOperationType.AnaerobicReactor => T(unitType, PidSymbolType.Digester, PidMedium.Water, PidMedium.Water,
            secondary: PidMedium.Biogas,
            pump: true,
            valves: new[] { V(PidValveType.Ball, true), V(PidValveType.Check, true), V(PidValveType.Ball, false) },
            instruments: new[]
            {
                I(PidInstrumentType.TT, "Reactor temperature", "C", 0, 60),
                I(PidInstrumentType.PT, "Gas pressure", "mbar", 0, 100),
                I(PidInstrumentType.LT, "Reactor level", "%", 0, 100),
                I(PidInstrumentType.FT, "Feed flow", "m3/h")
            }),

        UnitOperationType.Disinfection => T(unitType, PidSymbolType.Tank, PidMedium.Water, PidMedium.TreatedWater,
            valves: new[] { V(PidValveType.Gate, true), V(PidValveType.Gate, false) },
            instruments: new[] { I(PidInstrumentType.AT, "Residual chlorine", "mg/L", 0, 5) }),

        UnitOperationType.Softener => T(unitType, PidSymbolType.Vessel, PidMedium.Water, PidMedium.Water,
            pump: true,
            valves: new[] { V(PidValveType.Butterfly, true), V(PidValveType.Butterfly, false), V(PidValveType.Check, true) },
            instruments: new[]
            {
                I(PidInstrumentType.PT, "Inlet pressure", "bar", 0, 10),
                I(PidInstrumentType.AT, "Outlet hardness", "ppm", 0, 100)
            }),

        UnitOperationType.AtfdCrystallizer => T(unitType, PidSymbolType.Evaporator, PidMedium.Brine, PidMedium.Condensate,
            pump: true,
            valves: new[] { V(PidValveType.Ball, true), V(PidValveType.Control, true, 50m), V(PidValveType.Ball, false) },
            instruments: new[]
            {
                I(PidInstrumentType.TT, "Chamber temperature", "C", 0, 300),
                I(PidInstrumentType.PT, "Chamber pressure", "bar", 0, 10)
            }),

        _ => T(unitType, PidSymbolType.Tank, PidMedium.Water, PidMedium.Water,
            valves: new[] { V(PidValveType.Gate, true), V(PidValveType.Gate, false) },
            instruments: Array.Empty<EpcPidInstrumentSpec>())
    };

    private static EpcPidUnitTemplate T(
        UnitOperationType unitType,
        PidSymbolType symbol,
        PidMedium inMedium,
        PidMedium outMedium,
        IReadOnlyList<EpcPidValveSpec> valves,
        IReadOnlyList<EpcPidInstrumentSpec> instruments,
        bool pump = false,
        bool blower = false,
        PidMedium? secondary = null)
        => new(unitType, symbol, inMedium, outMedium, pump, blower, secondary, valves, instruments);

    private static EpcPidValveSpec V(PidValveType type, bool onInlet, decimal? sizeMm = null)
        => new(type, onInlet, sizeMm);

    private static EpcPidInstrumentSpec I(
        PidInstrumentType type,
        string service,
        string? unit = null,
        decimal? min = null,
        decimal? max = null)
        => new(type, service, unit, min, max);
}
