namespace Project;

/// <summary>Boks w schronisku, który przechowuje informację o zajętości i pojemności.</summary>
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

    /// <summary>Sprawdza, czy boks ma jeszcze wolne miejsce.</summary>
    public bool CzyMaWolneMiejsce() => _zajeteMiejsca < Pojemnosc;

    /// <summary>Rezerwuje jedno miejsce albo zgłasza błąd, gdy boks jest pełny.</summary>
    public void ZarezerwujMiejsce()
    {
        if (!CzyMaWolneMiejsce())
            throw new InvalidOperationException($"Boks {KodBoksu} jest zajęty.");
        _zajeteMiejsca++;
    }

    /// <summary>Ustawia liczbę zajętych miejsc, nie przekraczając pojemności boksu.</summary>
    public void UstawZajeteMiejsca(int liczba) =>
        _zajeteMiejsca = Math.Clamp(liczba, 0, Math.Max(0, Pojemnosc));
}
