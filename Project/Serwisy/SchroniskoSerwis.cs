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
            int zajete = 0;
            foreach (var zwierze in baza.Zwierzeta)
            {
                if (zwierze.BoksId == boks.Id && zwierze.Status != StatusZwierzecia.Adoptowany)
                    zajete++;
            }

            boks.UstawZajeteMiejsca(zajete);
        }
    }

    /// <summary>Przypisuje zwierzęciu najniższy dostępny boks, jeśli nie ma prawidłowego przypisania.</summary>
    private static void PrzydzielBoks(BazaSchroniska baza, Zwierze zwierze)
    {
        foreach (var boks in baza.Boksy)
        {
            if (zwierze.BoksId == boks.Id)
                return;
        }

        Boks? wolnyBoks = null;
        foreach (var boks in baza.Boksy)
        {
            if (boks.CzyMaWolneMiejsce() && (wolnyBoks is null || boks.Id < wolnyBoks.Id))
                wolnyBoks = boks;
        }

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

        var widoki = new List<ZwierzeWidok>();
        foreach (var zwierze in baza.Zwierzeta)
        {
            string kodBoksu = "Brak";
            if (zwierze.BoksId.HasValue)
            {
                kodBoksu = $"ID {zwierze.BoksId}";
                foreach (var boks in baza.Boksy)
                {
                    if (boks.Id == zwierze.BoksId.Value)
                    {
                        kodBoksu = $"{boks.KodBoksu} (ID {boks.Id})";
                        break;
                    }
                }
            }

            widoki.Add(new ZwierzeWidok { Zwierze = zwierze, KodBoksu = kodBoksu });
        }

        return widoki;
    }

    /// <summary>Pobiera wszystkie zwierzęta zapisane w bazie.</summary>
    public List<Zwierze> PobierzZwierzeta() => _repo.Wczytaj().Zwierzeta;

    /// <summary>Pobiera zwierzęta o statusie Dostępny, które można adoptować.</summary>
    public List<Zwierze> PobierzZwierzetaDoAdopcji()
    {
        var wynik = new List<Zwierze>();
        foreach (var zwierze in _repo.Wczytaj().Zwierzeta)
        {
            if (zwierze.Status == StatusZwierzecia.Dostepny)
                wynik.Add(zwierze);
        }

        return wynik;
    }

    /// <summary>Przelicza i zwraca tekstowe zestawienie zajętości wszystkich boksów.</summary>
    public string PobierzPodsumowanieBoksow()
    {
        var baza = _repo.Wczytaj();
        ZapewnijBoksyISynchronizuj(baza);

        return string.Join(" | ", baza.Boksy
            .OrderBy(b => b.Id)
            .Select(b => $"{b.KodBoksu}: {b.ZajeteMiejsca}/{b.Pojemnosc}"));
    }

    /// <summary>Przydziela boks, nadaje identyfikator i zapisuje nowe zwierzę.</summary>
    public Boks DodajZwierze(Zwierze zwierze)
    {
        if (zwierze.Status == StatusZwierzecia.Adoptowany)
            throw new InvalidOperationException("Zwierzę może uzyskać status adoptowanego wyłącznie w procesie adopcji.");

        var baza = _repo.Wczytaj();
        ZapewnijBoksyISynchronizuj(baza);

        Boks? wolnyBoks = null;
        foreach (var boks in baza.Boksy)
        {
            if (boks.CzyMaWolneMiejsce() && (wolnyBoks is null || boks.Id < wolnyBoks.Id))
                wolnyBoks = boks;
        }

        if (wolnyBoks is null)
            throw new InvalidOperationException("Brak wolnych boksów w schronisku.");

        wolnyBoks.ZarezerwujMiejsce();
        int noweId = 1;
        foreach (var istniejaceZwierze in baza.Zwierzeta)
        {
            if (istniejaceZwierze.Id >= noweId)
                noweId = istniejaceZwierze.Id + 1;
        }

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

        int idx = -1;
        for (int i = 0; i < baza.Zwierzeta.Count; i++)
        {
            if (baza.Zwierzeta[i].Id == zmodyfikowane.Id)
            {
                idx = i;
                break;
            }
        }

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
        var usunieteWnioski = new List<WniosekAdopcyjny>();

        for (int i = baza.Wnioski.Count - 1; i >= 0; i--)
        {
            if (baza.Wnioski[i].ZwierzeId == id)
            {
                usunieteWnioski.Add(baza.Wnioski[i]);
                baza.Wnioski.RemoveAt(i);
            }
        }

        for (int i = baza.Zwierzeta.Count - 1; i >= 0; i--)
        {
            if (baza.Zwierzeta[i].Id == id)
                baza.Zwierzeta.RemoveAt(i);
        }

        for (int i = baza.WizytySpotkan.Count - 1; i >= 0; i--)
        {
            if (baza.WizytySpotkan[i].ZwierzeId == id)
                baza.WizytySpotkan.RemoveAt(i);
        }

        foreach (var wniosek in usunieteWnioski)
        {
            bool maInneWnioski = false;
            foreach (var pozostalyWniosek in baza.Wnioski)
            {
                if (pozostalyWniosek.AdoptujacyId == wniosek.AdoptujacyId)
                {
                    maInneWnioski = true;
                    break;
                }
            }

            if (!maInneWnioski)
            {
                for (int i = baza.Osoby.Count - 1; i >= 0; i--)
                {
                    if (baza.Osoby[i] is Adoptujacy && baza.Osoby[i].Id == wniosek.AdoptujacyId)
                        baza.Osoby.RemoveAt(i);
                }
            }
        }

        ZapewnijBoksyISynchronizuj(baza);
        _repo.Zapisz(baza);
    }

    /// <summary>Sumuje miesięczne koszty utrzymania zwierząt, które nie zostały adoptowane.</summary>
    public decimal ObliczLacznyKosztMiesieczny()
    {
        decimal suma = 0;
        foreach (var zwierze in PobierzZwierzeta())
        {
            if (zwierze.Status != StatusZwierzecia.Adoptowany)
                suma += zwierze.ObliczMiesiecznyKoszt();
        }

        return suma;
    }

    /// <summary>Sprawdza uprawnienia, tworzy zaakceptowany wniosek i zapisuje adopcję zwierzęcia.</summary>
    public void ZrealizujAdopcje(int zwierzeId, Adoptujacy adoptujacy, string notatka)
    {
        var baza = _repo.Wczytaj();
        ZapewnijBoksyISynchronizuj(baza);

        Zwierze? zwierze = null;
        foreach (var element in baza.Zwierzeta)
        {
            if (element.Id == zwierzeId)
            {
                zwierze = element;
                break;
            }
        }

        if (zwierze is null)
            throw new InvalidOperationException($"Nie znaleziono zwierzęcia o ID {zwierzeId}.");
        if (zwierze.Status != StatusZwierzecia.Dostepny)
            throw new InvalidOperationException("Adopcja jest możliwa tylko dla zwierzęcia o statusie Dostępny.");

        foreach (var istniejacyWniosek in baza.Wnioski)
        {
            if (istniejacyWniosek.ZwierzeId == zwierzeId && istniejacyWniosek.Status == StatusWniosku.Zaakceptowany)
                throw new InvalidOperationException("Dla tego zwierzęcia istnieje już zaakceptowany wniosek adopcyjny.");
        }

        if (string.IsNullOrWhiteSpace(adoptujacy.Imie) || string.IsNullOrWhiteSpace(adoptujacy.Nazwisko))
            throw new ArgumentException("Imię i nazwisko adoptującego są wymagane.");

        int noweIdAdoptujacego = 1;
        foreach (var osoba in baza.Osoby)
        {
            if (osoba.Id >= noweIdAdoptujacego)
                noweIdAdoptujacego = osoba.Id + 1;
        }

        int noweIdWniosku = 1;
        foreach (var istniejacyWniosek in baza.Wnioski)
        {
            if (istniejacyWniosek.Id >= noweIdWniosku)
                noweIdWniosku = istniejacyWniosek.Id + 1;
        }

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

        foreach (var wniosek in baza.Wnioski)
        {
            Zwierze? zwierze = null;
            foreach (var element in baza.Zwierzeta)
            {
                if (element.Id == wniosek.ZwierzeId)
                {
                    zwierze = element;
                    break;
                }
            }

            Adoptujacy? adoptujacy = null;
            foreach (var osoba in baza.Osoby)
            {
                if (osoba is Adoptujacy kandydat && kandydat.Id == wniosek.AdoptujacyId)
                {
                    adoptujacy = kandydat;
                    break;
                }
            }

            string nazwaZwierzecia = $"ID {wniosek.ZwierzeId}";
            if (zwierze is not null)
                nazwaZwierzecia = $"{zwierze.Nazwa} ({zwierze.Gatunek})";

            wynik.Add(new WniosekWidok
            {
                WniosekId = wniosek.Id,
                ZwierzeId = wniosek.ZwierzeId,
                AdoptujacyId = wniosek.AdoptujacyId,
                NazwaZwierzecia = nazwaZwierzecia,
                Imie = adoptujacy is null ? string.Empty : adoptujacy.Imie,
                Nazwisko = adoptujacy is null ? string.Empty : adoptujacy.Nazwisko,
                Kontakt = adoptujacy is null ? string.Empty : adoptujacy.Kontakt,
                Adres = adoptujacy is null ? "Brak adresu" : adoptujacy.Adres,
                ZweryfikowanyDom = adoptujacy is not null && adoptujacy.ZweryfikowanyDom,
                Status = wniosek.Status,
                Notatka = wniosek.Notatka
            });
        }

        for (int i = 0; i < wynik.Count; i++)
        {
            for (int j = i + 1; j < wynik.Count; j++)
            {
                if (wynik[j].WniosekId > wynik[i].WniosekId)
                {
                    WniosekWidok tymczasowy = wynik[i];
                    wynik[i] = wynik[j];
                    wynik[j] = tymczasowy;
                }
            }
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

        var statusyWnioskowZwierzecia = baza.Wnioski
            .Where(w => w.ZwierzeId == zwierze.Id)
            .Select(w => w.Status);

        if (statusyWnioskowZwierzecia.Contains(StatusWniosku.Zaakceptowany))
        {
            zwierze.Status = StatusZwierzecia.Adoptowany;
            zwierze.BoksId = null;
        }
        else if (statusyWnioskowZwierzecia.Contains(StatusWniosku.Weryfikacja))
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
            bool kolizja = baza.WizytySpotkan.Any(w =>
                w.Id != ignorowaneId &&
                w.ZwierzeId == wizyta.ZwierzeId &&
                w.Status == StatusWizyty.Zaplanowana &&
                Math.Abs((w.DataSpotkania - wizyta.DataSpotkania).TotalMinutes) < 30);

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
        var wynik = new List<WizytaSpotkaniaWidok>();

        foreach (var wizyta in baza.WizytySpotkan)
        {
            Zwierze? zwierze = null;
            foreach (var element in baza.Zwierzeta)
            {
                if (element.Id == wizyta.ZwierzeId)
                {
                    zwierze = element;
                    break;
                }
            }

            string nazwaZwierzecia = $"ID {wizyta.ZwierzeId}";
            if (zwierze is not null)
                nazwaZwierzecia = $"{zwierze.Nazwa} ({zwierze.Gatunek})";

            wynik.Add(new WizytaSpotkaniaWidok
            {
                WizytaId = wizyta.Id,
                ZwierzeId = wizyta.ZwierzeId,
                NazwaZwierzecia = nazwaZwierzecia,
                DataSpotkania = wizyta.DataSpotkania,
                OdwiedzajacyImieNazwisko = wizyta.OdwiedzajacyImieNazwisko,
                Kontakt = wizyta.Kontakt,
                Status = wizyta.Status,
                Notatka = wizyta.Notatka
            });
        }

        for (int i = 0; i < wynik.Count; i++)
        {
            for (int j = i + 1; j < wynik.Count; j++)
            {
                if (wynik[j].DataSpotkania < wynik[i].DataSpotkania)
                {
                    WizytaSpotkaniaWidok tymczasowa = wynik[i];
                    wynik[i] = wynik[j];
                    wynik[j] = tymczasowa;
                }
            }
        }

        return wynik;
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