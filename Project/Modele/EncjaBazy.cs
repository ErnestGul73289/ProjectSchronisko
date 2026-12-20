namespace Project;

/// <summary>Wspólna klasa bazowa encji z identyfikatorem i datą utworzenia.</summary>
public abstract class EncjaBazy
{
    public int Id { get; set; }
    public DateTime UtworzonoUtc { get; set; } = DateTime.UtcNow;
}
