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
