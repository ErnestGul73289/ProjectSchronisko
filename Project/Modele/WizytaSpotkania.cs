namespace Project;

/// <summary>Wizyta zapoznawcza odwiedzającego ze zwierzęciem.</summary>
public sealed class WizytaSpotkania : EncjaBazy
{
    public int ZwierzeId { get; set; }
    public DateTime DataSpotkania { get; set; }
    public string OdwiedzajacyImieNazwisko { get; set; } = string.Empty;
    public string Kontakt { get; set; } = string.Empty;
    public StatusWizyty Status { get; set; } = StatusWizyty.Zaplanowana;
    public string Notatka { get; set; } = string.Empty;
}
