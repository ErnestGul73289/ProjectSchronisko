using System.Text.Json.Serialization;

namespace Project;

/// <summary>Aktualny status zwierzęcia w schronisku.</summary>
public enum StatusZwierzecia
{
    Dostepny,
    Zarezerwowany,
    Adoptowany,
    WLeczeniu
}

/// <summary>Status wniosku adopcyjnego.</summary>
public enum StatusWniosku
{
    Nowy,
    Weryfikacja,
    Zaakceptowany,
    Odrzucony
}

/// <summary>Status wizyty zapoznawczej w schronisku.</summary>
public enum StatusWizyty
{
    Zaplanowana,
    Odbyta,
    Anulowana
}

/// <summary>1. Klasa bazowa encji (hermetyzacja Id i daty utworzenia).</summary>
public abstract class EncjaBazy
{
    public int Id { get; set; }
    public DateTime UtworzonoUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>2. Klasa abstrakcyjna zwierzęcia (enkapsulacja, abstrakcja, polimorfizm).</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$typ")]
[JsonDerivedType(typeof(Pies), "pies")]
[JsonDerivedType(typeof(Kot), "kot")]
public abstract class Zwierze : EncjaBazy
{
    private string _nazwa = string.Empty;
    private double _wagaKg;
    private int _wiekLat;

    public string Nazwa
    {
        get => _nazwa;
        set => _nazwa = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Nazwa nie może być pusta.")
            : value.Trim();
    }

    public double WagaKg
    {
        get => _wagaKg;
        set => _wagaKg = !double.IsFinite(value) || value <= 0
            ? throw new ArgumentException("Waga musi być skończoną liczbą większą od 0.")
            : value;
    }

    public int WiekLat
    {
        get => _wiekLat;
        set => _wiekLat = value < 0
            ? throw new ArgumentException("Wiek nie może być ujemny.")
            : value;
    }

    public StatusZwierzecia Status { get; set; } = StatusZwierzecia.Dostepny;
    public int? BoksId { get; set; }

    public abstract string Gatunek { get; }
    public abstract decimal ObliczMiesiecznyKoszt();

    public virtual string Podsumowanie =>
        $"#{Id} {Nazwa} ({Gatunek}, {WagaKg:F1} kg, {Status}) – {ObliczMiesiecznyKoszt():C}/mies.";
}

/// <summary>3. Konkretna klasa psa.</summary>
public sealed class Pies : Zwierze
{
    private int _czasSpaceruMin = 45;

    public string Rasa { get; set; } = "Mieszaniec";
    public int CzasSpaceruMin
    {
        get => _czasSpaceruMin;
        set => _czasSpaceruMin = value < 0
            ? throw new ArgumentException("Czas spaceru nie może być ujemny.")
            : value;
    }

    public override string Gatunek => "Pies";
    public override decimal ObliczMiesiecznyKoszt() =>
        140m + (decimal)WagaKg * 3.5m + (CzasSpaceruMin > 60 ? 30m : 0m);
}

/// <summary>4. Konkretna klasa kota.</summary>
public sealed class Kot : Zwierze
{
    public string Masc { get; set; } = "Pręgowany";
    public bool CzyNiewychodzacy { get; set; } = true;

    public override string Gatunek => "Kot";
    public override decimal ObliczMiesiecznyKoszt() =>
        110m + (decimal)WagaKg * 4m + (CzyNiewychodzacy ? 15m : 0m);
}

/// <summary>5. Klasa abstrakcyjna osoby w systemie.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$typ")]
[JsonDerivedType(typeof(Adoptujacy), "adoptujacy")]
public abstract class Osoba : EncjaBazy
{
    public string Imie { get; set; } = string.Empty;
    public string Nazwisko { get; set; } = string.Empty;
    public string Kontakt { get; set; } = string.Empty;

    public abstract string PobierzRole();
    public string PelneImie => $"{Imie} {Nazwisko}".Trim();
}

/// <summary>6. Osoba składająca wniosek adopcyjny.</summary>
public sealed class Adoptujacy : Osoba
{
    public string Adres { get; set; } = string.Empty;
    public bool ZweryfikowanyDom { get; set; }

    public override string PobierzRole() => "Adoptujący";
}

/// <summary>7. Boks (klatka) o pojemności 1 w schronisku.</summary>
public sealed class Boks : EncjaBazy
{
    private int _zajeteMiejsca;

    public string KodBoksu { get; set; } = "B-01";
    public int Pojemnosc { get; set; } = 1;

    public int ZajeteMiejsca
    {
        get => _zajeteMiejsca;
        set => _zajeteMiejsca = Math.Clamp(value, 0, Math.Max(0, Pojemnosc));
    }

    public bool CzyMaWolneMiejsce() => _zajeteMiejsca < Pojemnosc;

    public void ZarezerwujMiejsce()
    {
        if (!CzyMaWolneMiejsce())
            throw new InvalidOperationException($"Boks {KodBoksu} jest zajęty.");
        _zajeteMiejsca++;
    }

    public void UstawZajeteMiejsca(int liczba) =>
        _zajeteMiejsca = Math.Clamp(liczba, 0, Math.Max(0, Pojemnosc));
}

/// <summary>8. Wniosek adopcyjny z kontrolą zmiany statusu.</summary>
public sealed class WniosekAdopcyjny : EncjaBazy
{
    public int ZwierzeId { get; set; }
    public int AdoptujacyId { get; set; }
    public StatusWniosku Status { get; set; } = StatusWniosku.Nowy;
    public string Notatka { get; set; } = string.Empty;

    public void Zatwierdz(Zwierze zwierze)
    {
        if (zwierze.Status == StatusZwierzecia.Adoptowany)
            throw new InvalidOperationException("Zwierzę jest już adoptowane.");

        Status = StatusWniosku.Zaakceptowany;
        zwierze.Status = StatusZwierzecia.Adoptowany;
    }
}

/// <summary>9. Wizyta zapoznawcza odwiedzającego ze zwierzęciem.</summary>
public sealed class WizytaSpotkania : EncjaBazy
{
    public int ZwierzeId { get; set; }
    public DateTime DataSpotkania { get; set; }
    public string OdwiedzajacyImieNazwisko { get; set; } = string.Empty;
    public string Kontakt { get; set; } = string.Empty;
    public StatusWizyty Status { get; set; } = StatusWizyty.Zaplanowana;
    public string Notatka { get; set; } = string.Empty;
}

/// <summary>10. Kontener na aktywne dane zapisywane w pliku JSON.</summary>
public sealed class BazaSchroniska
{
    public List<Zwierze> Zwierzeta { get; set; } = [];
    public List<Osoba> Osoby { get; set; } = [];
    public List<Boks> Boksy { get; set; } = [];
    public List<WniosekAdopcyjny> Wnioski { get; set; } = [];
    public List<WizytaSpotkania> WizytySpotkan { get; set; } = [];
}

/// <summary>11. Model pomocniczy do wyświetlania zwierząt wraz z kodem boksu.</summary>
public sealed class ZwierzeWidok
{
    public Zwierze Zwierze { get; init; } = null!;
    public string KodBoksu { get; init; } = "Brak";
    public string OpisNaLiscie => $"{Zwierze.Podsumowanie} | Boks: {KodBoksu}";
}

/// <summary>12. Model pomocniczy łączący wniosek z danymi zwierzęcia i adoptującego.</summary>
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

/// <summary>13. Model pomocniczy do listy wizyt zapoznawczych.</summary>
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