using System.Text.Json.Serialization;

namespace Project;

/// <summary>Wspólne dane osoby zapisanej w systemie.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$typ")]
[JsonDerivedType(typeof(Adoptujacy), "adoptujacy")]
public abstract class Osoba : EncjaBazy
{
    public string Imie { get; set; } = string.Empty;
    public string Nazwisko { get; set; } = string.Empty;
    public string Kontakt { get; set; } = string.Empty;

    /// <summary>Zwraca rolę przypisaną do konkretnego rodzaju osoby.</summary>
    public abstract string PobierzRole();

    public string PelneImie => $"{Imie} {Nazwisko}".Trim();
}

/// <summary>Dane osoby składającej wniosek adopcyjny.</summary>
public sealed class Adoptujacy : Osoba
{
    public string Adres { get; set; } = string.Empty;
    public bool ZweryfikowanyDom { get; set; }

    /// <summary>Zwraca nazwę roli tej osoby w systemie.</summary>
    public override string PobierzRole() => "Adoptujący";
}
