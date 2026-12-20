using System.IO;
using System.Text.Json;

namespace Project;

/// <summary>Odczytuje i zapisuje bazę schroniska w pliku JSON.</summary>
public sealed class JsonSchroniskoRepozytorium : ISchroniskoRepozytorium
{
    private readonly string _sciezkaPliku;
    private readonly JsonSerializerOptions _opcje = new() { WriteIndented = true };

    /// <summary>Tworzy repozytorium wskazujące plik JSON z danymi schroniska.</summary>
    public JsonSchroniskoRepozytorium(string sciezkaPliku) => _sciezkaPliku = sciezkaPliku;

    /// <summary>Odczytuje dane z pliku JSON albo zwraca pustą bazę, gdy plik nie istnieje.</summary>
    public BazaSchroniska Wczytaj()
    {
        if (!File.Exists(_sciezkaPliku))
            return new BazaSchroniska();

        string json = File.ReadAllText(_sciezkaPliku);
        if (string.IsNullOrWhiteSpace(json))
            return new BazaSchroniska();

        BazaSchroniska? baza = JsonSerializer.Deserialize<BazaSchroniska>(json, _opcje);
        if (baza is null)
            return new BazaSchroniska();

        return baza;
    }

    /// <summary>Zapisuje dane tymczasowo, a następnie podmienia plik bazy.</summary>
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
