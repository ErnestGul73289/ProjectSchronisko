namespace Project;

/// <summary>Wniosek łączący zwierzę z osobą ubiegającą się o adopcję.</summary>
public sealed class WniosekAdopcyjny : EncjaBazy
{
    public int ZwierzeId { get; set; }
    public int AdoptujacyId { get; set; }
    public StatusWniosku Status { get; set; } = StatusWniosku.Nowy;
    public string Notatka { get; set; } = string.Empty;

    /// <summary>Akceptuje wniosek i oznacza powiązane zwierzę jako adoptowane.</summary>
    public void Zatwierdz(Zwierze zwierze)
    {
        if (zwierze.Status == StatusZwierzecia.Adoptowany)
            throw new InvalidOperationException("Zwierzę jest już adoptowane.");

        Status = StatusWniosku.Zaakceptowany;
        zwierze.Status = StatusZwierzecia.Adoptowany;
    }
}
