namespace Project;

/// <summary>Dane zwierzęcia i boksu przygotowane do wyświetlenia na liście.</summary>
public sealed class ZwierzeWidok
{
    public Zwierze Zwierze { get; init; } = null!;
    public string KodBoksu { get; init; } = "Brak";
    public string OpisNaLiscie => $"{Zwierze.Podsumowanie} | Boks: {KodBoksu}";
}

/// <summary>Dane wniosku połączone z informacjami o zwierzęciu i adoptującym.</summary>
public sealed class WniosekWidok
{
    public int WniosekId { get; init; }
    public int ZwierzeId { get; init; }
    public int AdoptujacyId { get; init; }
    public string NazwaZwierzecia { get; init; } = string.Empty;
    public string Imie { get; init; } = string.Empty;
    public string Nazwisko { get; init; } = string.Empty;
    public string Kontakt { get; init; } = string.Empty;
    public string Adres { get; init; } = string.Empty;
    public bool ZweryfikowanyDom { get; init; }
    public StatusWniosku Status { get; init; }
    public string Notatka { get; init; } = string.Empty;

    public string OpisNaLiscie =>
        $"Wniosek #{WniosekId} [{Status}] | {NazwaZwierzecia} → {Imie} {Nazwisko} ({Adres})";
}

/// <summary>Dane wizyty przygotowane do wyświetlenia na liście spotkań.</summary>
public sealed class WizytaSpotkaniaWidok
{
    public int WizytaId { get; init; }
    public int ZwierzeId { get; init; }
    public string NazwaZwierzecia { get; init; } = string.Empty;
    public DateTime DataSpotkania { get; init; }
    public string OdwiedzajacyImieNazwisko { get; init; } = string.Empty;
    public string Kontakt { get; init; } = string.Empty;
    public StatusWizyty Status { get; init; }
    public string Notatka { get; init; } = string.Empty;

    public string OpisNaLiscie =>
        $"#{WizytaId} [{Status}] {DataSpotkania:yyyy-MM-dd HH:mm} | {OdwiedzajacyImieNazwisko} → {NazwaZwierzecia}";
}
