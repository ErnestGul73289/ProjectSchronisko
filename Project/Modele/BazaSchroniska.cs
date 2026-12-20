namespace Project;

/// <summary>Kontener z kolekcjami danych zapisywanymi w bazie JSON.</summary>
public sealed class BazaSchroniska
{
    public List<Zwierze> Zwierzeta { get; set; } = [];
    public List<Osoba> Osoby { get; set; } = [];
    public List<Boks> Boksy { get; set; } = [];
    public List<WniosekAdopcyjny> Wnioski { get; set; } = [];
    public List<WizytaSpotkania> WizytySpotkan { get; set; } = [];
}
