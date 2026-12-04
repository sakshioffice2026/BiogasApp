namespace BiogasApp.Database.Enums;

[Flags]
public enum AppModule
{
    None = 0,
    Biogas = 1,
    Epc = 2,
    All = Biogas | Epc
}
