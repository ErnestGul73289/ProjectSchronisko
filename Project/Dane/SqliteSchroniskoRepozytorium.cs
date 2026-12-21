using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;

namespace Project;

/// <summary>Odczytuje i zapisuje dane schroniska w relacyjnej bazie SQLite.</summary>
public sealed class SqliteSchroniskoRepozytorium : ISchroniskoRepozytorium
{
    private readonly string _connectionString;

    /// <summary>Tworzy repozytorium wskazujące plik SQLite z danymi schroniska.</summary>
    public SqliteSchroniskoRepozytorium(string sciezkaPliku)
    {
        string pelnaSciezka = Path.GetFullPath(sciezkaPliku);
        string? katalog = Path.GetDirectoryName(pelnaSciezka);
        if (!string.IsNullOrWhiteSpace(katalog))
            Directory.CreateDirectory(katalog);

        _connectionString = new SqliteConnectionStringBuilder { DataSource = pelnaSciezka }.ToString();

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        UtworzSchemat(connection);
    }

    /// <summary>Wczytuje wszystkie encje schroniska z bazy SQLite.</summary>
    public BazaSchroniska Wczytaj()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        UtworzSchemat(connection);

        var baza = new BazaSchroniska();
        WczytajZwierzeta(connection, baza);
        WczytajOsoby(connection, baza);
        WczytajBoksy(connection, baza);
        WczytajWnioski(connection, baza);
        WczytajWizyty(connection, baza);
        return baza;
    }

    /// <summary>Zastępuje zawartość bazy w jednej transakcji.</summary>
    public void Zapisz(BazaSchroniska baza)
    {
        ArgumentNullException.ThrowIfNull(baza);

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        UtworzSchemat(connection);

        using var transaction = connection.BeginTransaction();
        Wykonaj(connection, transaction, "DELETE FROM WizytySpotkan; DELETE FROM Wnioski; DELETE FROM Zwierzeta; DELETE FROM Osoby; DELETE FROM Boksy;");

        foreach (Zwierze zwierze in baza.Zwierzeta)
            ZapiszZwierze(connection, transaction, zwierze);
        foreach (Osoba osoba in baza.Osoby)
            ZapiszOsobe(connection, transaction, osoba);
        foreach (Boks boks in baza.Boksy)
            ZapiszBoks(connection, transaction, boks);
        foreach (WniosekAdopcyjny wniosek in baza.Wnioski)
            ZapiszWniosek(connection, transaction, wniosek);
        foreach (WizytaSpotkania wizyta in baza.WizytySpotkan)
            ZapiszWizyte(connection, transaction, wizyta);

        transaction.Commit();
    }

    private static void UtworzSchemat(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Zwierzeta (
                Id INTEGER PRIMARY KEY,
                UtworzonoUtc TEXT NOT NULL,
                Typ TEXT NOT NULL,
                Nazwa TEXT NOT NULL,
                WagaKg REAL NOT NULL,
                WiekLat INTEGER NOT NULL,
                Status INTEGER NOT NULL,
                BoksId INTEGER NULL,
                Rasa TEXT NULL,
                CzasSpaceruMin INTEGER NULL,
                Masc TEXT NULL,
                CzyNiewychodzacy INTEGER NULL
            );
            CREATE TABLE IF NOT EXISTS Osoby (
                Id INTEGER PRIMARY KEY,
                UtworzonoUtc TEXT NOT NULL,
                Typ TEXT NOT NULL,
                Imie TEXT NOT NULL,
                Nazwisko TEXT NOT NULL,
                Kontakt TEXT NOT NULL,
                Adres TEXT NULL,
                ZweryfikowanyDom INTEGER NULL
            );
            CREATE TABLE IF NOT EXISTS Boksy (
                Id INTEGER PRIMARY KEY,
                UtworzonoUtc TEXT NOT NULL,
                KodBoksu TEXT NOT NULL,
                Pojemnosc INTEGER NOT NULL,
                ZajeteMiejsca INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Wnioski (
                Id INTEGER PRIMARY KEY,
                UtworzonoUtc TEXT NOT NULL,
                ZwierzeId INTEGER NOT NULL,
                AdoptujacyId INTEGER NOT NULL,
                Status INTEGER NOT NULL,
                Notatka TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS WizytySpotkan (
                Id INTEGER PRIMARY KEY,
                UtworzonoUtc TEXT NOT NULL,
                ZwierzeId INTEGER NOT NULL,
                DataSpotkania TEXT NOT NULL,
                OdwiedzajacyImieNazwisko TEXT NOT NULL,
                Kontakt TEXT NOT NULL,
                Status INTEGER NOT NULL,
                Notatka TEXT NOT NULL
            );
            """;
        command.ExecuteNonQuery();
    }

    private static void WczytajZwierzeta(SqliteConnection connection, BazaSchroniska baza)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, UtworzonoUtc, Typ, Nazwa, WagaKg, WiekLat, Status, BoksId, Rasa, CzasSpaceruMin, Masc, CzyNiewychodzacy FROM Zwierzeta ORDER BY Id;";
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            Zwierze zwierze = reader.GetString(2) switch
            {
                "pies" => new Pies
                {
                    Rasa = reader.GetString(8),
                    CzasSpaceruMin = reader.GetInt32(9)
                },
                "kot" => new Kot
                {
                    Masc = reader.GetString(10),
                    CzyNiewychodzacy = reader.GetInt32(11) != 0
                },
                string typ => throw new InvalidDataException($"Nieobsługiwany typ zwierzęcia w bazie SQLite: {typ}.")
            };

            zwierze.Id = reader.GetInt32(0);
            zwierze.UtworzonoUtc = OdczytajDate(reader.GetString(1));
            zwierze.Nazwa = reader.GetString(3);
            zwierze.WagaKg = reader.GetDouble(4);
            zwierze.WiekLat = reader.GetInt32(5);
            zwierze.Status = (StatusZwierzecia)reader.GetInt32(6);
            zwierze.BoksId = reader.IsDBNull(7) ? null : reader.GetInt32(7);
            baza.Zwierzeta.Add(zwierze);
        }
    }

    private static void WczytajOsoby(SqliteConnection connection, BazaSchroniska baza)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, UtworzonoUtc, Typ, Imie, Nazwisko, Kontakt, Adres, ZweryfikowanyDom FROM Osoby ORDER BY Id;";
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            if (reader.GetString(2) != "adoptujacy")
                throw new InvalidDataException($"Nieobsługiwany typ osoby w bazie SQLite: {reader.GetString(2)}.");

            var osoba = new Adoptujacy
            {
                Id = reader.GetInt32(0),
                UtworzonoUtc = OdczytajDate(reader.GetString(1)),
                Imie = reader.GetString(3),
                Nazwisko = reader.GetString(4),
                Kontakt = reader.GetString(5),
                Adres = reader.GetString(6),
                ZweryfikowanyDom = reader.GetInt32(7) != 0
            };
            baza.Osoby.Add(osoba);
        }
    }

    private static void WczytajBoksy(SqliteConnection connection, BazaSchroniska baza)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, UtworzonoUtc, KodBoksu, Pojemnosc, ZajeteMiejsca FROM Boksy ORDER BY Id;";
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            var boks = new Boks
            {
                Id = reader.GetInt32(0),
                UtworzonoUtc = OdczytajDate(reader.GetString(1)),
                KodBoksu = reader.GetString(2),
                Pojemnosc = reader.GetInt32(3),
                ZajeteMiejsca = reader.GetInt32(4)
            };
            baza.Boksy.Add(boks);
        }
    }

    private static void WczytajWnioski(SqliteConnection connection, BazaSchroniska baza)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, UtworzonoUtc, ZwierzeId, AdoptujacyId, Status, Notatka FROM Wnioski ORDER BY Id;";
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            baza.Wnioski.Add(new WniosekAdopcyjny
            {
                Id = reader.GetInt32(0),
                UtworzonoUtc = OdczytajDate(reader.GetString(1)),
                ZwierzeId = reader.GetInt32(2),
                AdoptujacyId = reader.GetInt32(3),
                Status = (StatusWniosku)reader.GetInt32(4),
                Notatka = reader.GetString(5)
            });
        }
    }

    private static void WczytajWizyty(SqliteConnection connection, BazaSchroniska baza)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, UtworzonoUtc, ZwierzeId, DataSpotkania, OdwiedzajacyImieNazwisko, Kontakt, Status, Notatka FROM WizytySpotkan ORDER BY Id;";
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            baza.WizytySpotkan.Add(new WizytaSpotkania
            {
                Id = reader.GetInt32(0),
                UtworzonoUtc = OdczytajDate(reader.GetString(1)),
                ZwierzeId = reader.GetInt32(2),
                DataSpotkania = OdczytajDate(reader.GetString(3)),
                OdwiedzajacyImieNazwisko = reader.GetString(4),
                Kontakt = reader.GetString(5),
                Status = (StatusWizyty)reader.GetInt32(6),
                Notatka = reader.GetString(7)
            });
        }
    }

    private static void ZapiszZwierze(SqliteConnection connection, SqliteTransaction transaction, Zwierze zwierze)
    {
        using var command = UtworzPolecenie(connection, transaction,
            "INSERT INTO Zwierzeta (Id, UtworzonoUtc, Typ, Nazwa, WagaKg, WiekLat, Status, BoksId, Rasa, CzasSpaceruMin, Masc, CzyNiewychodzacy) VALUES (@Id, @UtworzonoUtc, @Typ, @Nazwa, @WagaKg, @WiekLat, @Status, @BoksId, @Rasa, @CzasSpaceruMin, @Masc, @CzyNiewychodzacy);");
        DodajEncje(command, zwierze);
        command.Parameters.AddWithValue("@Typ", zwierze is Pies ? "pies" : zwierze is Kot ? "kot" : throw new InvalidDataException($"Nieobsługiwany typ zwierzęcia: {zwierze.GetType().Name}."));
        command.Parameters.AddWithValue("@Nazwa", zwierze.Nazwa);
        command.Parameters.AddWithValue("@WagaKg", zwierze.WagaKg);
        command.Parameters.AddWithValue("@WiekLat", zwierze.WiekLat);
        command.Parameters.AddWithValue("@Status", (int)zwierze.Status);
        command.Parameters.AddWithValue("@BoksId", zwierze.BoksId is int boksId ? boksId : DBNull.Value);
        command.Parameters.AddWithValue("@Rasa", zwierze is Pies pies ? pies.Rasa : DBNull.Value);
        command.Parameters.AddWithValue("@CzasSpaceruMin", zwierze is Pies piesZeSpacerem ? piesZeSpacerem.CzasSpaceruMin : DBNull.Value);
        command.Parameters.AddWithValue("@Masc", zwierze is Kot kot ? kot.Masc : DBNull.Value);
        command.Parameters.AddWithValue("@CzyNiewychodzacy", zwierze is Kot kotNiewychodzacy ? kotNiewychodzacy.CzyNiewychodzacy : DBNull.Value);
        command.ExecuteNonQuery();
    }

    private static void ZapiszOsobe(SqliteConnection connection, SqliteTransaction transaction, Osoba osoba)
    {
        if (osoba is not Adoptujacy adoptujacy)
            throw new InvalidDataException($"Nieobsługiwany typ osoby: {osoba.GetType().Name}.");

        using var command = UtworzPolecenie(connection, transaction,
            "INSERT INTO Osoby (Id, UtworzonoUtc, Typ, Imie, Nazwisko, Kontakt, Adres, ZweryfikowanyDom) VALUES (@Id, @UtworzonoUtc, @Typ, @Imie, @Nazwisko, @Kontakt, @Adres, @ZweryfikowanyDom);");
        DodajEncje(command, osoba);
        command.Parameters.AddWithValue("@Typ", "adoptujacy");
        command.Parameters.AddWithValue("@Imie", adoptujacy.Imie);
        command.Parameters.AddWithValue("@Nazwisko", adoptujacy.Nazwisko);
        command.Parameters.AddWithValue("@Kontakt", adoptujacy.Kontakt);
        command.Parameters.AddWithValue("@Adres", adoptujacy.Adres);
        command.Parameters.AddWithValue("@ZweryfikowanyDom", adoptujacy.ZweryfikowanyDom ? 1 : 0);
        command.ExecuteNonQuery();
    }

    private static void ZapiszBoks(SqliteConnection connection, SqliteTransaction transaction, Boks boks)
    {
        using var command = UtworzPolecenie(connection, transaction,
            "INSERT INTO Boksy (Id, UtworzonoUtc, KodBoksu, Pojemnosc, ZajeteMiejsca) VALUES (@Id, @UtworzonoUtc, @KodBoksu, @Pojemnosc, @ZajeteMiejsca);");
        DodajEncje(command, boks);
        command.Parameters.AddWithValue("@KodBoksu", boks.KodBoksu);
        command.Parameters.AddWithValue("@Pojemnosc", boks.Pojemnosc);
        command.Parameters.AddWithValue("@ZajeteMiejsca", boks.ZajeteMiejsca);
        command.ExecuteNonQuery();
    }

    private static void ZapiszWniosek(SqliteConnection connection, SqliteTransaction transaction, WniosekAdopcyjny wniosek)
    {
        using var command = UtworzPolecenie(connection, transaction,
            "INSERT INTO Wnioski (Id, UtworzonoUtc, ZwierzeId, AdoptujacyId, Status, Notatka) VALUES (@Id, @UtworzonoUtc, @ZwierzeId, @AdoptujacyId, @Status, @Notatka);");
        DodajEncje(command, wniosek);
        command.Parameters.AddWithValue("@ZwierzeId", wniosek.ZwierzeId);
        command.Parameters.AddWithValue("@AdoptujacyId", wniosek.AdoptujacyId);
        command.Parameters.AddWithValue("@Status", (int)wniosek.Status);
        command.Parameters.AddWithValue("@Notatka", wniosek.Notatka);
        command.ExecuteNonQuery();
    }

    private static void ZapiszWizyte(SqliteConnection connection, SqliteTransaction transaction, WizytaSpotkania wizyta)
    {
        using var command = UtworzPolecenie(connection, transaction,
            "INSERT INTO WizytySpotkan (Id, UtworzonoUtc, ZwierzeId, DataSpotkania, OdwiedzajacyImieNazwisko, Kontakt, Status, Notatka) VALUES (@Id, @UtworzonoUtc, @ZwierzeId, @DataSpotkania, @OdwiedzajacyImieNazwisko, @Kontakt, @Status, @Notatka);");
        DodajEncje(command, wizyta);
        command.Parameters.AddWithValue("@ZwierzeId", wizyta.ZwierzeId);
        command.Parameters.AddWithValue("@DataSpotkania", ZapiszDate(wizyta.DataSpotkania));
        command.Parameters.AddWithValue("@OdwiedzajacyImieNazwisko", wizyta.OdwiedzajacyImieNazwisko);
        command.Parameters.AddWithValue("@Kontakt", wizyta.Kontakt);
        command.Parameters.AddWithValue("@Status", (int)wizyta.Status);
        command.Parameters.AddWithValue("@Notatka", wizyta.Notatka);
        command.ExecuteNonQuery();
    }

    private static SqliteCommand UtworzPolecenie(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        return command;
    }

    private static void DodajEncje(SqliteCommand command, EncjaBazy encja)
    {
        command.Parameters.AddWithValue("@Id", encja.Id);
        command.Parameters.AddWithValue("@UtworzonoUtc", ZapiszDate(encja.UtworzonoUtc));
    }

    private static void Wykonaj(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        using var command = UtworzPolecenie(connection, transaction, sql);
        command.ExecuteNonQuery();
    }

    private static string ZapiszDate(DateTime data) => data.ToString("O", CultureInfo.InvariantCulture);

    private static DateTime OdczytajDate(string data) => DateTime.Parse(data, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
}
