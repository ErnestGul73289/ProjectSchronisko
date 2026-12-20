using System.Text.Json.Serialization;

namespace Project;

/// <summary>Wspólne dane i zachowanie wszystkich zwierząt w schronisku.</summary>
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

    /// <summary>Oblicza miesięczny koszt utrzymania; szczegółowy wzór zależy od gatunku.</summary>
    public abstract decimal ObliczMiesiecznyKoszt();

    public virtual string Podsumowanie =>
        $"#{Id} {Nazwa} ({Gatunek}, {WagaKg:F1} kg, {Status}) – {ObliczMiesiecznyKoszt():C}/mies.";
}

/// <summary>Dane i sposób liczenia kosztów utrzymania psa.</summary>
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

    /// <summary>Oblicza miesięczny koszt utrzymania psa na podstawie wagi i czasu spacerów.</summary>
    public override decimal ObliczMiesiecznyKoszt() =>
        140m + (decimal)WagaKg * 3.5m + (CzasSpaceruMin > 60 ? 30m : 0m);
}

/// <summary>Dane i sposób liczenia kosztów utrzymania kota.</summary>
public sealed class Kot : Zwierze
{
    public string Masc { get; set; } = "Pręgowany";
    public bool CzyNiewychodzacy { get; set; } = true;

    public override string Gatunek => "Kot";

    /// <summary>Oblicza miesięczny koszt utrzymania kota na podstawie wagi i trybu życia.</summary>
    public override decimal ObliczMiesiecznyKoszt() =>
        110m + (decimal)WagaKg * 4m + (CzyNiewychodzacy ? 15m : 0m);
}
