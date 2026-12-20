namespace Project;

/// <summary>Udostępnia operacje odczytu i zapisu całej bazy schroniska.</summary>
public interface ISchroniskoRepozytorium
{
    /// <summary>Wczytuje bazę z wybranego źródła danych.</summary>
    BazaSchroniska Wczytaj();

    /// <summary>Zapisuje bazę w wybranym źródle danych.</summary>
    void Zapisz(BazaSchroniska baza);
}
