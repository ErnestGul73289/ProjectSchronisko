using Project;
using System.IO;
using System.Text.Json;

namespace Project;

/// <summary>Kontrakt repozytorium bazy schroniska (odseparowanie warstwy dostępu do danych).</summary>
public interface ISchroniskoRepozytorium
{
    BazaSchroniska Wczytaj();
    void Zapisz(BazaSchroniska baza);
}

/// <summary>14. Bezpieczny odczyt, zapis (z plikiem tymczasowym) i modyfikacja JSON.</summary>
public sealed class JsonSchroniskoRepozytorium : ISchroniskoRepozytorium
{
    private readonly string _sciezkaPliku;
    private readonly JsonSerializerOptions _opcje = new() { WriteIndented = true };

    public JsonSchroniskoRepozytorium(string sciezkaPliku) => _sciezkaPliku = sciezkaPliku;

    public BazaSchroniska Wczytaj()
    {
        if (!File.Exists(_sciezkaPliku))
            return new BazaSchroniska();

        string json = File.ReadAllText(_sciezkaPliku);
        return string.IsNullOrWhiteSpace(json)
            ? new BazaSchroniska()
            : JsonSerializer.Deserialize<BazaSchroniska>(json, _opcje) ?? new BazaSchroniska();
    }

    public void Zapisz(BazaSchroniska baza)
    {
        string pelnaSciezka = Path.GetFullPath(_sciezkaPliku);
        string? katalog = Path.GetDirectoryName(pelnaSciezka);
        if (!string.IsNullOrWhiteSpace(katalog))
            Directory.CreateDirectory(katalog);

        string plikTymczasowy = pelnaSciezka + ".tmp";
        string json = JsonSerializer.Serialize(baza, _opcje);

        File.WriteAllText(plikTymczasowy, json);
        File.Move(plikTymczasowy, pelnaSciezka, overwrite: true);
    }
}

/// <summary>15. Warstwa logiki biznesowej (boksy, zwierzęta, adopcje i wizyty).</summary>
public sealed class SchroniskoSerwis
{
    private readonly ISchroniskoRepozytorium _repo;

    public SchroniskoSerwis(ISchroniskoRepozytorium repo) => _repo = repo;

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
            int zajete = baza.Zwierzeta.Count(z => z.BoksId == boks.Id && z.Status != StatusZwierzecia.Adoptowany);
            boks.UstawZajeteMiejsca(zajete);
        }
    }

    private static void PrzydzielBoks(BazaSchroniska baza, Zwierze zwierze)
    {
        if (zwierze.BoksId.HasValue && baza.Boksy.Any(b => b.Id == zwierze.BoksId.Value))
            return;

        var wolnyBoks = baza.Boksy
            .Where(b => b.CzyMaWolneMiejsce())
            .OrderBy(b => b.Id)
            .FirstOrDefault()
            ?? throw new InvalidOperationException("Brak wolnych boksów w schronisku.");

        zwierze.BoksId = wolnyBoks.Id;
        wolnyBoks.ZarezerwujMiejsce();
    }

    public List<ZwierzeWidok> PobierzZwierzetaWidok()
    {
        var baza = _repo.Wczytaj();
        ZapewnijBoksyISynchronizuj(baza);

        return baza.Zwierzeta.Select(z =>
        {
            var boks = baza.Boksy.FirstOrDefault(b => b.Id == z.BoksId);
            string kod = z.BoksId.HasValue
                ? (boks != null ? $"{boks.KodBoksu} (ID {boks.Id})" : $"ID {z.BoksId}")
                : "Brak";

            return new ZwierzeWidok { Zwierze = z, KodBoksu = kod };
        }).ToList();
    }

    public List<Zwierze> PobierzZwierzeta() => _repo.Wczytaj().Zwierzeta;

    public List<Zwierze> PobierzZwierzetaDoAdopcji() =>
        _repo.Wczytaj().Zwierzeta.Where(z => z.Status == StatusZwierzecia.Dostepny).ToList();

    public string PobierzPodsumowanieBoksow()
    {
        var baza = _repo.Wczytaj();
        ZapewnijBoksyISynchronizuj(baza);

        return string.Join(" | ", baza.Boksy
            .OrderBy(b => b.Id)
            .Select(b => $"{b.KodBoksu}: {b.ZajeteMiejsca}/{b.Pojemnosc}"));
    }

    public Boks DodajZwierze(Zwierze zwierze)
    {
        if (zwierze.Status == StatusZwierzecia.Adoptowany)
            throw new InvalidOperationException("Zwierzę może uzyskać status adoptowanego wyłącznie w procesie adopcji.");

        var baza = _repo.Wczytaj();
        ZapewnijBoksyISynchronizuj(baza);

        var wolnyBoks = baza.Boksy
            .Where(b => b.CzyMaWolneMiejsce())
            .OrderBy(b => b.Id)
            .FirstOrDefault()
            ?? throw new InvalidOperationException("Brak wolnych boksów w schronisku.");

        wolnyBoks.ZarezerwujMiejsce();
        zwierze.Id = baza.Zwierzeta.Count == 0 ? 1 : baza.Zwierzeta.Max(z => z.Id) + 1;
        zwierze.BoksId = wolnyBoks.Id;
        baza.Zwierzeta.Add(zwierze);

        _repo.Zapisz(baza);
        return wolnyBoks;
    }

    public void AktualizujZwierze(Zwierze zmodyfikowane)
    {
        var baza = _repo.Wczytaj();
        ZapewnijBoksyISynchronizuj(baza);

        int idx = baza.Zwierzeta.FindIndex(z => z.Id == zmodyfikowane.Id);
        if (idx == -1) throw new InvalidOperationException($"Brak zwierzęcia o ID {zmodyfikowane.Id}.");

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

    public void UsunZwierze(int id)
    {
        var baza = _repo.Wczytaj();
        baza.Zwierzeta.RemoveAll(z => z.Id == id);

        var usunieteWnioski = baza.Wnioski.Where(w => w.ZwierzeId == id).ToList();
        baza.Wnioski.RemoveAll(w => w.ZwierzeId == id);
        baza.WizytySpotkan.RemoveAll(w => w.ZwierzeId == id);

        foreach (int adoptujacyId in usunieteWnioski.Select(w => w.AdoptujacyId).Distinct())
        {
            if (!baza.Wnioski.Any(w => w.AdoptujacyId == adoptujacyId))
                baza.Osoby.RemoveAll(o => o is Adoptujacy && o.Id == adoptujacyId);
        }

        ZapewnijBoksyISynchronizuj(baza);
        _repo.Zapisz(baza);
    }

    public decimal ObliczLacznyKosztMiesieczny() =>
        PobierzZwierzeta()
            .Where(z => z.Status != StatusZwierzecia.Adoptowany)
            .Sum(z => z.ObliczMiesiecznyKoszt());

    public void ZrealizujAdopcje(int zwierzeId, Adoptujacy adoptujacy, string notatka)
    {
        var baza = _repo.Wczytaj();
        ZapewnijBoksyISynchronizuj(baza);

        var zwierze = baza.Zwierzeta.FirstOrDefault(z => z.Id == zwierzeId)
            ?? throw new InvalidOperationException($"Nie znaleziono zwierzęcia o ID {zwierzeId}.");
        if (zwierze.Status != StatusZwierzecia.Dostepny)
            throw new InvalidOperationException("Adopcja jest możliwa tylko dla zwierzęcia o statusie Dostępny.");

        if (baza.Wnioski.Any(w => w.ZwierzeId == zwierzeId && w.Status == StatusWniosku.Zaakceptowany))
            throw new InvalidOperationException("Dla tego zwierzęcia istnieje już zaakceptowany wniosek adopcyjny.");

        if (string.IsNullOrWhiteSpace(adoptujacy.Imie) || string.IsNullOrWhiteSpace(adoptujacy.Nazwisko))
            throw new ArgumentException("Imię i nazwisko adoptującego są wymagane.");

        adoptujacy.Id = baza.Osoby.Count == 0 ? 1 : baza.Osoby.Max(o => o.Id) + 1;
        baza.Osoby.Add(adoptujacy);

        var wniosek = new WniosekAdopcyjny
        {
            Id = baza.Wnioski.Count == 0 ? 1 : baza.Wnioski.Max(w => w.Id) + 1,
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

    public List<WniosekWidok> PobierzWnioskiWidok()
    {
        var baza = _repo.Wczytaj();
        return baza.Wnioski
            .OrderByDescending(w => w.Id)
            .Select(w =>
            {
                var z = baza.Zwierzeta.FirstOrDefault(x => x.Id == w.ZwierzeId);
                var o = baza.Osoby.OfType<Adoptujacy>().FirstOrDefault(x => x.Id == w.AdoptujacyId);

                return new WniosekWidok
                {
                    WniosekId = w.Id,
                    ZwierzeId = w.ZwierzeId,
                    AdoptujacyId = w.AdoptujacyId,
                    NazwaZwierzecia = z != null ? $"{z.Nazwa} ({z.Gatunek})" : $"ID {w.ZwierzeId}",
                    Imie = o?.Imie ?? string.Empty,
                    Nazwisko = o?.Nazwisko ?? string.Empty,
                    Kontakt = o?.Kontakt ?? string.Empty,
                    Adres = o?.Adres ?? "Brak adresu",
                    ZweryfikowanyDom = o?.ZweryfikowanyDom ?? false,
                    Status = w.Status,
                    Notatka = w.Notatka
                };
            })
            .ToList();
    }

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

    public List<WizytaSpotkaniaWidok> PobierzWizytyWidok()
    {
        var baza = _repo.Wczytaj();
        return baza.WizytySpotkan
            .OrderBy(w => w.DataSpotkania)
            .Select(w =>
            {
                var z = baza.Zwierzeta.FirstOrDefault(x => x.Id == w.ZwierzeId);
                return new WizytaSpotkaniaWidok
                {
                    WizytaId = w.Id,
                    ZwierzeId = w.ZwierzeId,
                    NazwaZwierzecia = z != null ? $"{z.Nazwa} ({z.Gatunek})" : $"ID {w.ZwierzeId}",
                    DataSpotkania = w.DataSpotkania,
                    OdwiedzajacyImieNazwisko = w.OdwiedzajacyImieNazwisko,
                    Kontakt = w.Kontakt,
                    Status = w.Status,
                    Notatka = w.Notatka
                };
            })
            .ToList();
    }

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

    public void UsunWizyte(int wizytaId)
    {
        var baza = _repo.Wczytaj();
        baza.WizytySpotkan.RemoveAll(w => w.Id == wizytaId);
        _repo.Zapisz(baza);
    }
}