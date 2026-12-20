namespace Project;

/// <summary>Obsługuje logikę zwierząt, boksów, adopcji i wizyt.</summary>
public sealed class SchroniskoSerwis
{
    private readonly ISchroniskoRepozytorium _repo;

    /// <summary>Tworzy serwis, który wykonuje operacje na przekazanym repozytorium.</summary>
    public SchroniskoSerwis(ISchroniskoRepozytorium repo) => _repo = repo;

    /// <summary>Tworzy domyślne boksy, jeśli ich brak, i przelicza ich zajętość.</summary>
    private static void ZapewnijBoksyISynchronizuj(BazaSchroniska baza)
    {
        if (baza.Boksy.Count == 0)
        {
            baza.Boksy =
            [
                new Boks { Id = 1, KodBoksu = "B-01", Pojemnosc = 1 },
                new Boks { Id = 2, KodBoksu = "B-02", Pojemnosc = 1 },
                new Boks { Id = 3, KodBoksu = "B-03", Pojemnosc = 1 },
                new Boks { Id = 4, KodBoksu = "B-04", Pojemnosc = 1 },
                new Boks { Id = 5, KodBoksu = "B-05", Pojemnosc = 1 },
                new Boks { Id = 6, KodBoksu = "B-06", Pojemnosc = 1 }
            ];
        }

        foreach (var boks in baza.Boksy)
        {
            boks.Pojemnosc = 1;
            int zajete = baza.Zwierzeta.Count(zwierze =>
                zwierze.BoksId == boks.Id && zwierze.Status != StatusZwierzecia.Adoptowany);
            boks.UstawZajeteMiejsca(zajete);
        }
    }

    /// <summary>Przypisuje zwierzęciu najniższy dostępny boks, jeśli nie ma prawidłowego przypisania.</summary>
    private static void PrzydzielBoks(BazaSchroniska baza, Zwierze zwierze)
    {
        if (baza.Boksy.Any(boks => boks.Id == zwierze.BoksId))
            return;

        Boks? wolnyBoks = baza.Boksy
            .Where(boks => boks.CzyMaWolneMiejsce())
            .OrderBy(boks => boks.Id)
            .FirstOrDefault();

        if (wolnyBoks is null)
            throw new InvalidOperationException("Brak wolnych boksów w schronisku.");

        zwierze.BoksId = wolnyBoks.Id;
        wolnyBoks.ZarezerwujMiejsce();
    }

    /// <summary>Pobiera zwierzęta wraz z opisem przypisanego boksu do wyświetlenia na liście.</summary>
    public List<ZwierzeWidok> PobierzZwierzetaWidok()
    {
        var baza = _repo.Wczytaj();
        ZapewnijBoksyISynchronizuj(baza);

        return baza.Zwierzeta.Select(zwierze =>
        {
            var boks = baza.Boksy.FirstOrDefault(b => b.Id == zwierze.BoksId);
            string kodBoksu = zwierze.BoksId.HasValue
                ? boks is null ? $"ID {zwierze.BoksId}" : $"{boks.KodBoksu} (ID {boks.Id})"
                : "Brak";

            return new ZwierzeWidok { Zwierze = zwierze, KodBoksu = kodBoksu };
        }).ToList();
    }

    /// <summary>Pobiera wszystkie zwierzęta zapisane w bazie.</summary>
    public List<Zwierze> PobierzZwierzeta() => _repo.Wczytaj().Zwierzeta;

    /// <summary>Pobiera zwierzęta o statusie Dostępny, które można adoptować.</summary>
    public List<Zwierze> PobierzZwierzetaDoAdopcji() =>
        _repo.Wczytaj().Zwierzeta
            .Where(zwierze => zwierze.Status == StatusZwierzecia.Dostepny)
            .ToList();

    /// <summary>Przelicza i zwraca tekstowe zestawienie zajętości wszystkich boksów.</summary>
    public string PobierzPodsumowanieBoksow()
    {
        var baza = _repo.Wczytaj();
        ZapewnijBoksyISynchronizuj(baza);

        return string.Join(" | ", baza.Boksy
            .OrderBy(boks => boks.Id)
            .Select(boks => $"{boks.KodBoksu}: {boks.ZajeteMiejsca}/{boks.Pojemnosc}"));
    }

    /// <summary>Przydziela boks, nadaje identyfikator i zapisuje nowe zwierzę.</summary>
    public Boks DodajZwierze(Zwierze zwierze)
    {
        if (zwierze.Status == StatusZwierzecia.Adoptowany)
            throw new InvalidOperationException("Zwierzę może uzyskać status adoptowanego wyłącznie w procesie adopcji.");

        var baza = _repo.Wczytaj();
        ZapewnijBoksyISynchronizuj(baza);

        Boks? wolnyBoks = baza.Boksy
            .Where(boks => boks.CzyMaWolneMiejsce())
            .OrderBy(boks => boks.Id)
            .FirstOrDefault();

        if (wolnyBoks is null)
            throw new InvalidOperationException("Brak wolnych boksów w schronisku.");

        wolnyBoks.ZarezerwujMiejsce();
        int noweId = baza.Zwierzeta.Count == 0 ? 1 : baza.Zwierzeta.Max(zwierze => zwierze.Id) + 1;

        zwierze.Id = noweId;
        zwierze.BoksId = wolnyBoks.Id;
        baza.Zwierzeta.Add(zwierze);

        _repo.Zapisz(baza);
        return wolnyBoks;
    }

    /// <summary>Aktualizuje dane istniejącego zwierzęcia, zachowując reguły statusu i boksu.</summary>
    public void AktualizujZwierze(Zwierze zmodyfikowane)
    {
        var baza = _repo.Wczytaj();
        ZapewnijBoksyISynchronizuj(baza);

        int idx = baza.Zwierzeta.FindIndex(zwierze => zwierze.Id == zmodyfikowane.Id);

        if (idx == -1)
            throw new InvalidOperationException($"Brak zwierzęcia o ID {zmodyfikowane.Id}.");

        var poprzednie = baza.Zwierzeta[idx];
        if (zmodyfikowane.Status != poprzednie.Status &&
            (poprzednie.Status == StatusZwierzecia.Adoptowany || zmodyfikowane.Status == StatusZwierzecia.Adoptowany))
            throw new InvalidOperationException("Statusu adoptowanego nie można zmienić w edycji zwierzęcia. Użyj historii wniosków adopcyjnych.");
        if (zmodyfikowane.Status != poprzednie.Status && baza.Wnioski.Any(w =>
            w.ZwierzeId == zmodyfikowane.Id && w.Status == StatusWniosku.Weryfikacja))
            throw new InvalidOperationException("Status zwierzęcia jest powiązany z wnioskiem w trakcie weryfikacji.");

        zmodyfikowane.UtworzonoUtc = poprzednie.UtworzonoUtc;
        zmodyfikowane.BoksId = zmodyfikowane.Status == StatusZwierzecia.Adoptowany ? null : poprzednie.BoksId;
        if (zmodyfikowane.Status != StatusZwierzecia.Adoptowany &&
            (!zmodyfikowane.BoksId.HasValue || !baza.Boksy.Any(b => b.Id == zmodyfikowane.BoksId.Value)))
            PrzydzielBoks(baza, zmodyfikowane);
        baza.Zwierzeta[idx] = zmodyfikowane;

        ZapewnijBoksyISynchronizuj(baza);
        _repo.Zapisz(baza);
    }

    /// <summary>Usuwa zwierzę oraz jego wizyty, wnioski i nieużywanych adoptujących.</summary>
    public void UsunZwierze(int id)
    {
        var baza = _repo.Wczytaj();
        var usunieteWnioski = baza.Wnioski.Where(wniosek => wniosek.ZwierzeId == id).ToList();

        baza.Zwierzeta.RemoveAll(zwierze => zwierze.Id == id);
        baza.Wnioski.RemoveAll(wniosek => wniosek.ZwierzeId == id);
        baza.WizytySpotkan.RemoveAll(wizyta => wizyta.ZwierzeId == id);

        foreach (var wniosek in usunieteWnioski)
        {
            bool maInneWnioski = baza.Wnioski.Any(pozostaly => pozostaly.AdoptujacyId == wniosek.AdoptujacyId);
            if (!maInneWnioski)
                baza.Osoby.RemoveAll(osoba => osoba is Adoptujacy && osoba.Id == wniosek.AdoptujacyId);
        }

        ZapewnijBoksyISynchronizuj(baza);
        _repo.Zapisz(baza);
    }

    /// <summary>Sumuje miesięczne koszty utrzymania zwierząt, które nie zostały adoptowane.</summary>
    public decimal ObliczLacznyKosztMiesieczny() =>
        PobierzZwierzeta()
            .Where(zwierze => zwierze.Status != StatusZwierzecia.Adoptowany)
            .Sum(zwierze => zwierze.ObliczMiesiecznyKoszt());

    /// <summary>Sprawdza uprawnienia, tworzy zaakceptowany wniosek i zapisuje adopcję zwierzęcia.</summary>
    public void ZrealizujAdopcje(int zwierzeId, Adoptujacy adoptujacy, string notatka)
    {
        var baza = _repo.Wczytaj();
        ZapewnijBoksyISynchronizuj(baza);

        Zwierze? zwierze = baza.Zwierzeta.FirstOrDefault(element => element.Id == zwierzeId);
        if (zwierze is null)
            throw new InvalidOperationException($"Nie znaleziono zwierzęcia o ID {zwierzeId}.");
        if (zwierze.Status != StatusZwierzecia.Dostepny)
            throw new InvalidOperationException("Adopcja jest możliwa tylko dla zwierzęcia o statusie Dostępny.");

        bool maZaakceptowanyWniosek = baza.Wnioski.Any(wniosek =>
            wniosek.ZwierzeId == zwierzeId && wniosek.Status == StatusWniosku.Zaakceptowany);
        if (maZaakceptowanyWniosek)
            throw new InvalidOperationException("Dla tego zwierzęcia istnieje już zaakceptowany wniosek adopcyjny.");

        if (string.IsNullOrWhiteSpace(adoptujacy.Imie) || string.IsNullOrWhiteSpace(adoptujacy.Nazwisko))
            throw new ArgumentException("Imię i nazwisko adoptującego są wymagane.");

        int noweIdAdoptujacego = baza.Osoby.Count == 0 ? 1 : baza.Osoby.Max(osoba => osoba.Id) + 1;
        int noweIdWniosku = baza.Wnioski.Count == 0 ? 1 : baza.Wnioski.Max(wniosek => wniosek.Id) + 1;

        adoptujacy.Id = noweIdAdoptujacego;
        baza.Osoby.Add(adoptujacy);

        var wniosek = new WniosekAdopcyjny
        {
            Id = noweIdWniosku,
            ZwierzeId = zwierze.Id,
            AdoptujacyId = adoptujacy.Id,
            Notatka = notatka.Trim()
        };

        wniosek.Zatwierdz(zwierze);
        zwierze.BoksId = null;
        baza.Wnioski.Add(wniosek);

        ZapewnijBoksyISynchronizuj(baza);
        _repo.Zapisz(baza);
    }

    /// <summary>Pobiera wnioski i łączy je z danymi zwierząt oraz adoptujących do prezentacji.</summary>
    public List<WniosekWidok> PobierzWnioskiWidok()
    {
        var baza = _repo.Wczytaj();
        var wynik = new List<WniosekWidok>();

        foreach (var wniosek in baza.Wnioski.OrderByDescending(wniosek => wniosek.Id))
        {
            var zwierze = baza.Zwierzeta.FirstOrDefault(element => element.Id == wniosek.ZwierzeId);
            var adoptujacy = baza.Osoby.OfType<Adoptujacy>()
                .FirstOrDefault(osoba => osoba.Id == wniosek.AdoptujacyId);

            wynik.Add(new WniosekWidok
            {
                WniosekId = wniosek.Id,
                ZwierzeId = wniosek.ZwierzeId,
                AdoptujacyId = wniosek.AdoptujacyId,
                NazwaZwierzecia = zwierze is null ? $"ID {wniosek.ZwierzeId}" : $"{zwierze.Nazwa} ({zwierze.Gatunek})",
                Imie = adoptujacy?.Imie ?? string.Empty,
                Nazwisko = adoptujacy?.Nazwisko ?? string.Empty,
                Kontakt = adoptujacy?.Kontakt ?? string.Empty,
                Adres = adoptujacy?.Adres ?? "Brak adresu",
                ZweryfikowanyDom = adoptujacy?.ZweryfikowanyDom ?? false,
                Status = wniosek.Status,
                Notatka = wniosek.Notatka
            });
        }

        return wynik;
    }

    /// <summary>Aktualizuje dane i status wniosku oraz synchronizuje status zwierzęcia i jego boks.</summary>
    public void AktualizujWniosek(
        int wniosekId,
        string imie,
        string nazwisko,
        string kontakt,
        string adres,
        bool zweryfikowanyDom,
        StatusWniosku nowyStatus,
        string notatka)
    {
        var baza = _repo.Wczytaj();
        ZapewnijBoksyISynchronizuj(baza);

        var wniosek = baza.Wnioski.FirstOrDefault(w => w.Id == wniosekId)
            ?? throw new InvalidOperationException($"Nie znaleziono wniosku o ID {wniosekId}.");

        if (string.IsNullOrWhiteSpace(imie) || string.IsNullOrWhiteSpace(nazwisko))
            throw new ArgumentException("Imię i nazwisko adoptującego są wymagane.");

        var adoptujacy = baza.Osoby.OfType<Adoptujacy>().FirstOrDefault(o => o.Id == wniosek.AdoptujacyId)
            ?? throw new InvalidOperationException($"Nie znaleziono adoptującego o ID {wniosek.AdoptujacyId}.");
        var zwierze = baza.Zwierzeta.FirstOrDefault(z => z.Id == wniosek.ZwierzeId)
            ?? throw new InvalidOperationException($"Nie znaleziono zwierzęcia o ID {wniosek.ZwierzeId}.");

        if (nowyStatus == StatusWniosku.Zaakceptowany && baza.Wnioski.Any(w =>
            w.Id != wniosekId && w.ZwierzeId == wniosek.ZwierzeId && w.Status == StatusWniosku.Zaakceptowany))
            throw new InvalidOperationException("Dla tego zwierzęcia istnieje już inny zaakceptowany wniosek adopcyjny.");
        if (nowyStatus == StatusWniosku.Zaakceptowany &&
            (zwierze.Status == StatusZwierzecia.WLeczeniu ||
             (zwierze.Status == StatusZwierzecia.Adoptowany && wniosek.Status != StatusWniosku.Zaakceptowany)))
            throw new InvalidOperationException("Nie można zatwierdzić adopcji zwierzęcia w leczeniu lub już adoptowanego.");

        adoptujacy.Imie = imie.Trim();
        adoptujacy.Nazwisko = nazwisko.Trim();
        adoptujacy.Kontakt = kontakt.Trim();
        adoptujacy.Adres = adres.Trim();
        adoptujacy.ZweryfikowanyDom = zweryfikowanyDom;

        wniosek.Status = nowyStatus;
        wniosek.Notatka = notatka.Trim();

        bool maZaakceptowanyWniosek = baza.Wnioski.Any(w =>
            w.ZwierzeId == zwierze.Id && w.Status == StatusWniosku.Zaakceptowany);
        bool maWniosekDoWeryfikacji = baza.Wnioski.Any(w =>
            w.ZwierzeId == zwierze.Id && w.Status == StatusWniosku.Weryfikacja);

        if (maZaakceptowanyWniosek)
        {
            zwierze.Status = StatusZwierzecia.Adoptowany;
            zwierze.BoksId = null;
        }
        else if (maWniosekDoWeryfikacji)
        {
            PrzydzielBoks(baza, zwierze);
            zwierze.Status = StatusZwierzecia.Zarezerwowany;
        }
        else
        {
            PrzydzielBoks(baza, zwierze);
            zwierze.Status = StatusZwierzecia.Dostepny;
        }

        ZapewnijBoksyISynchronizuj(baza);
        _repo.Zapisz(baza);
    }

    /// <summary>Sprawdza dane wizyty, dostępność zwierzęcia i kolizje zaplanowanych spotkań.</summary>
    private static void WalidujWizyte(BazaSchroniska baza, WizytaSpotkania wizyta, int? ignorowaneId = null)
    {
        if (string.IsNullOrWhiteSpace(wizyta.OdwiedzajacyImieNazwisko))
            throw new ArgumentException("Podaj imię i nazwisko odwiedzającego.");

        var zwierze = baza.Zwierzeta.FirstOrDefault(z => z.Id == wizyta.ZwierzeId)
            ?? throw new InvalidOperationException($"Nie znaleziono zwierzęcia o ID {wizyta.ZwierzeId}.");

        if (zwierze.Status == StatusZwierzecia.Adoptowany)
            throw new InvalidOperationException("Nie można zaplanować ani zmodyfikować wizyty dla zwierzęcia już adoptowanego.");

        if (wizyta.Status == StatusWizyty.Zaplanowana)
        {
            bool kolizja = baza.WizytySpotkan.Any(existing =>
                existing.Id != ignorowaneId &&
                existing.ZwierzeId == wizyta.ZwierzeId &&
                existing.Status == StatusWizyty.Zaplanowana &&
                Math.Abs((existing.DataSpotkania - wizyta.DataSpotkania).TotalMinutes) < 30);

            if (kolizja)
                throw new InvalidOperationException("Wybrane zwierzę ma już zaplanowaną wizytę w oknie ±30 min.");
        }
    }

    /// <summary>Normalizuje, waliduje i zapisuje nową wizytę w bazie.</summary>
    public void DodajWizyte(WizytaSpotkania wizyta)
    {
        var baza = _repo.Wczytaj();
        wizyta.OdwiedzajacyImieNazwisko = wizyta.OdwiedzajacyImieNazwisko.Trim();
        wizyta.Kontakt = wizyta.Kontakt.Trim();
        wizyta.Notatka = wizyta.Notatka.Trim();

        WalidujWizyte(baza, wizyta);

        wizyta.Id = baza.WizytySpotkan.Count == 0 ? 1 : baza.WizytySpotkan.Max(w => w.Id) + 1;
        baza.WizytySpotkan.Add(wizyta);
        _repo.Zapisz(baza);
    }

    /// <summary>Pobiera wizyty wraz z nazwami zwierząt i sortuje je według daty spotkania.</summary>
    public List<WizytaSpotkaniaWidok> PobierzWizytyWidok()
    {
        var baza = _repo.Wczytaj();

        return baza.WizytySpotkan
            .OrderBy(wizyta => wizyta.DataSpotkania)
            .Select(wizyta =>
            {
                var zwierze = baza.Zwierzeta.FirstOrDefault(element => element.Id == wizyta.ZwierzeId);
                return new WizytaSpotkaniaWidok
                {
                    WizytaId = wizyta.Id,
                    ZwierzeId = wizyta.ZwierzeId,
                    NazwaZwierzecia = zwierze is null ? $"ID {wizyta.ZwierzeId}" : $"{zwierze.Nazwa} ({zwierze.Gatunek})",
                    DataSpotkania = wizyta.DataSpotkania,
                    OdwiedzajacyImieNazwisko = wizyta.OdwiedzajacyImieNazwisko,
                    Kontakt = wizyta.Kontakt,
                    Status = wizyta.Status,
                    Notatka = wizyta.Notatka
                };
            })
            .ToList();
    }

    /// <summary>Waliduje i zapisuje zmiany danych istniejącej wizyty.</summary>
    public void AktualizujWizyte(int wizytaId, int zwierzeId, DateTime dataSpotkania, string imieNazwisko, string kontakt, StatusWizyty status, string notatka)
    {
        var baza = _repo.Wczytaj();
        var wizyta = baza.WizytySpotkan.FirstOrDefault(w => w.Id == wizytaId)
            ?? throw new InvalidOperationException($"Nie znaleziono wizyty o ID {wizytaId}.");

        var kandydat = new WizytaSpotkania
        {
            Id = wizytaId,
            ZwierzeId = zwierzeId,
            DataSpotkania = dataSpotkania,
            OdwiedzajacyImieNazwisko = imieNazwisko.Trim(),
            Kontakt = kontakt.Trim(),
            Status = status,
            Notatka = notatka.Trim()
        };

        WalidujWizyte(baza, kandydat, ignorowaneId: wizytaId);

        wizyta.ZwierzeId = kandydat.ZwierzeId;
        wizyta.DataSpotkania = kandydat.DataSpotkania;
        wizyta.OdwiedzajacyImieNazwisko = kandydat.OdwiedzajacyImieNazwisko;
        wizyta.Kontakt = kandydat.Kontakt;
        wizyta.Status = kandydat.Status;
        wizyta.Notatka = kandydat.Notatka;

        _repo.Zapisz(baza);
    }

    /// <summary>Usuwa wizytę o podanym identyfikatorze i zapisuje bazę.</summary>
    public void UsunWizyte(int wizytaId)
    {
        var baza = _repo.Wczytaj();
        baza.WizytySpotkan.RemoveAll(w => w.Id == wizytaId);
        _repo.Zapisz(baza);
    }
}