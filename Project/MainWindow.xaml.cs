using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Project;

/// <summary>16. Główne okno aplikacji WPF.</summary>
public partial class MainWindow : Window
{
    private readonly SchroniskoSerwis _serwis;
    private List<ZwierzeWidok> _wszystkieWidokiZwierzat = [];
    private List<WniosekWidok> _wszystkieWnioski = [];

    private int? _edytowaneId;
    private int? _edytowanyWniosekId;
    private int? _edytowanaWizytaId;

    /// <summary>Inicjalizuje okno, serwis danych i początkową zawartość kontrolek.</summary>
    public MainWindow()
    {
        InitializeComponent();

        string sciezka =
#if DEBUG
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\..\schronisko.json"));
#else
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ProjectSchronisko", "schronisko.json");
#endif

#if !DEBUG
        if (!File.Exists(sciezka))
        {
            string plikStartowy = Path.Combine(AppContext.BaseDirectory, "schronisko.json");
            if (!File.Exists(plikStartowy))
                throw new FileNotFoundException("Nie znaleziono początkowego pliku danych schroniska.", plikStartowy);

            Directory.CreateDirectory(Path.GetDirectoryName(sciezka)!);
            File.Copy(plikStartowy, sciezka);
        }
#endif

        _serwis = new SchroniskoSerwis(new JsonSchroniskoRepozytorium(sciezka));

        StatusComboBox.ItemsSource = PobierzStatusyZwierzat(false);
        StatusComboBox.SelectedIndex = 0;

        WniosekStatusComboBox.ItemsSource = Enum.GetValues<StatusWniosku>();
        WniosekStatusComboBox.SelectedItem = StatusWniosku.Zaakceptowany;

        WizytaStatusComboBox.ItemsSource = Enum.GetValues<StatusWizyty>();
        WizytaStatusComboBox.SelectedIndex = 0;

        WizytaDataPicker.SelectedDate = DateTime.Today.AddDays(1);

        OdswiezWszystko();
    }

    /// <summary>Pobiera aktualne dane z serwisu i odświeża listy, filtry oraz podsumowania.</summary>
    private void OdswiezWszystko()
    {
        _wszystkieWidokiZwierzat = _serwis.PobierzZwierzetaWidok();
        ZastosujFiltrZwierzat();

        SumaKosztowTextBlock.Text = $"Łączny koszt miesięczny: {_serwis.ObliczLacznyKosztMiesieczny():C}";
        PodsumowanieBoksowTextBlock.Text = $"Boksy: {_serwis.PobierzPodsumowanieBoksow()}";

        int? wybraneZwierzeDoWizytyId = null;
        if (WizytaZwierzeComboBox.SelectedItem is Zwierze wybraneZwierze)
            wybraneZwierzeDoWizytyId = wybraneZwierze.Id;

        var zwierzetaDoWizyt = new List<Zwierze>();
        foreach (ZwierzeWidok widok in _wszystkieWidokiZwierzat)
        {
            if (widok.Zwierze.Status != StatusZwierzecia.Adoptowany)
                zwierzetaDoWizyt.Add(widok.Zwierze);
        }

        var dostepneDoAdopcji = _serwis.PobierzZwierzetaDoAdopcji();

        AdopcjaZwierzeComboBox.ItemsSource = dostepneDoAdopcji;
        if (dostepneDoAdopcji.Count > 0)
            AdopcjaZwierzeComboBox.SelectedIndex = 0;

        WizytaZwierzeComboBox.ItemsSource = zwierzetaDoWizyt;
        WizytaZwierzeComboBox.SelectedItem = null;
        if (wybraneZwierzeDoWizytyId.HasValue)
        {
            foreach (Zwierze zwierze in zwierzetaDoWizyt)
            {
                if (zwierze.Id == wybraneZwierzeDoWizytyId.Value)
                {
                    WizytaZwierzeComboBox.SelectedItem = zwierze;
                    break;
                }
            }
        }

        if (WizytaZwierzeComboBox.SelectedItem is null && _edytowanaWizytaId is null && zwierzetaDoWizyt.Count > 0)
            WizytaZwierzeComboBox.SelectedIndex = 0;

        _wszystkieWnioski = _serwis.PobierzWnioskiWidok();
        ZastosujFiltrWnioskow();

        ListaWizyt.ItemsSource = _serwis.PobierzWizytyWidok();
    }

    /// <summary>Filtruje listę zwierząt tekstem wpisanym w pole wyszukiwania.</summary>
    private void ZastosujFiltrZwierzat()
    {
        string fraza = FiltrZwierzatTextBox.Text.Trim();
        if (string.IsNullOrEmpty(fraza))
        {
            ListaZwierzat.ItemsSource = _wszystkieWidokiZwierzat;
            return;
        }

        var przefiltrowaneZwierzeta = new List<ZwierzeWidok>();
        foreach (ZwierzeWidok widok in _wszystkieWidokiZwierzat)
        {
            if (widok.OpisNaLiscie.Contains(fraza, StringComparison.OrdinalIgnoreCase))
                przefiltrowaneZwierzeta.Add(widok);
        }

        ListaZwierzat.ItemsSource = przefiltrowaneZwierzeta;
    }

    /// <summary>Filtruje wnioski po opisie, kontakcie lub notatce.</summary>
    private void ZastosujFiltrWnioskow()
    {
        string fraza = FiltrWnioskowTextBox.Text.Trim();
        if (string.IsNullOrEmpty(fraza))
        {
            ListaWnioskow.ItemsSource = _wszystkieWnioski;
            return;
        }

        var przefiltrowaneWnioski = new List<WniosekWidok>();
        foreach (WniosekWidok wniosek in _wszystkieWnioski)
        {
            bool pasuje = wniosek.OpisNaLiscie.Contains(fraza, StringComparison.OrdinalIgnoreCase) ||
                wniosek.Kontakt.Contains(fraza, StringComparison.OrdinalIgnoreCase) ||
                wniosek.Notatka.Contains(fraza, StringComparison.OrdinalIgnoreCase);

            if (pasuje)
                przefiltrowaneWnioski.Add(wniosek);
        }

        ListaWnioskow.ItemsSource = przefiltrowaneWnioski;
    }

    /// <summary>Tworzy listę dostępnych statusów zwierząt i opcjonalnie pomija status adopcji.</summary>
    private static List<StatusZwierzecia> PobierzStatusyZwierzat(bool pokazAdoptowany)
    {
        var statusy = new List<StatusZwierzecia>();
        foreach (StatusZwierzecia status in Enum.GetValues<StatusZwierzecia>())
        {
            if (pokazAdoptowany || status != StatusZwierzecia.Adoptowany)
                statusy.Add(status);
        }

        return statusy;
    }

    /// <summary>Odświeża listę zwierząt, gdy użytkownik zmieni tekst filtra.</summary>
    private void FiltrZwierzatTextBox_TextChanged(object sender, TextChangedEventArgs e) => ZastosujFiltrZwierzat();

    /// <summary>Odświeża listę wniosków, gdy użytkownik zmieni tekst filtra.</summary>
    private void FiltrWnioskowTextBox_TextChanged(object sender, TextChangedEventArgs e) => ZastosujFiltrWnioskow();

    /// <summary>Odczytuje formularz zwierzęcia i buduje odpowiedni obiekt psa albo kota.</summary>
    private Zwierze ZbudujZFormularza(int id = 0)
    {
        string gatunek = (GatunekComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Pies";
        if (!double.TryParse(WagaTextBox.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double waga))
            throw new FormatException("Niepoprawna waga.");
        if (!int.TryParse(WiekTextBox.Text, out int wiek))
            throw new FormatException("Niepoprawny wiek.");

        var status = StatusComboBox.SelectedItem is StatusZwierzecia s ? s : StatusZwierzecia.Dostepny;
        string cecha = string.IsNullOrWhiteSpace(CechaTextBox.Text) ? "Standard" : CechaTextBox.Text.Trim();

        Zwierze zwierze = gatunek == "Kot" ? new Kot { Masc = cecha } : new Pies { Rasa = cecha };
        zwierze.Id = id;
        zwierze.Nazwa = NazwaTextBox.Text;
        zwierze.WagaKg = waga;
        zwierze.WiekLat = wiek;
        zwierze.Status = status;
        return zwierze;
    }

    /// <summary>Dodaje zwierzę z formularza, odświeża widok i informuje o wyniku.</summary>
    private void Dodaj_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var boks = _serwis.DodajZwierze(ZbudujZFormularza());
            OdswiezWszystko();
            WyczyscFormularz();
            MessageBox.Show($"Dodano zwierzę do boksu {boks.KodBoksu} (ID {boks.Id}).", "Sukces", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Błąd", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    /// <summary>Zapisuje zmiany formularza dla wybranego zwierzęcia.</summary>
    private void ZapiszZmiany_Click(object sender, RoutedEventArgs e)
    {
        if (_edytowaneId is null) { MessageBox.Show("Wybierz zwierzę z listy."); return; }
        try
        {
            _serwis.AktualizujZwierze(ZbudujZFormularza(_edytowaneId.Value));
            OdswiezWszystko();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Błąd", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    /// <summary>Usuwa wybrane zwierzę wraz z powiązanymi danymi i odświeża widok.</summary>
    private void Usun_Click(object sender, RoutedEventArgs e)
    {
        if (ListaZwierzat.SelectedItem is not ZwierzeWidok widok) return;
        _serwis.UsunZwierze(widok.Zwierze.Id);
        OdswiezWszystko();
        WyczyscFormularz();
    }

    /// <summary>Wypełnia formularz danymi wybranego zwierzęcia, aby można je było edytować.</summary>
    private void ListaZwierzat_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ListaZwierzat.SelectedItem is not ZwierzeWidok widok) return;
        var z = widok.Zwierze;
        _edytowaneId = z.Id;
        NazwaTextBox.Text = z.Nazwa;
        WagaTextBox.Text = z.WagaKg.ToString(CultureInfo.InvariantCulture);
        WiekTextBox.Text = z.WiekLat.ToString();
        StatusComboBox.ItemsSource = PobierzStatusyZwierzat(z.Status == StatusZwierzecia.Adoptowany);
        StatusComboBox.SelectedItem = z.Status;
        StatusComboBox.IsEnabled = z.Status != StatusZwierzecia.Adoptowany;

        if (z is Pies p) { GatunekComboBox.SelectedIndex = 0; CechaTextBox.Text = p.Rasa; }
        else if (z is Kot k) { GatunekComboBox.SelectedIndex = 1; CechaTextBox.Text = k.Masc; }
    }

    /// <summary>Tworzy adopcję na podstawie formularza i wybranego zwierzęcia.</summary>
    private void ZatwierdzAdopcje_Click(object sender, RoutedEventArgs e)
    {
        if (AdopcjaZwierzeComboBox.SelectedItem is not Zwierze wybrane)
        {
            MessageBox.Show("Wybierz zwierzę dostępne do adopcji.");
            return;
        }

        try
        {
            var adoptujacy = new Adoptujacy
            {
                Imie = AdopcjaImieTextBox.Text.Trim(),
                Nazwisko = AdopcjaNazwiskoTextBox.Text.Trim(),
                Kontakt = AdopcjaKontaktTextBox.Text.Trim(),
                Adres = AdopcjaAdresTextBox.Text.Trim(),
                ZweryfikowanyDom = AdopcjaZweryfikowanyCheckBox.IsChecked == true
            };

            _serwis.ZrealizujAdopcje(wybrane.Id, adoptujacy, AdopcjaNotatkaTextBox.Text);
            OdswiezWszystko();
            WyczyscFormularzAdopcji();
            MessageBox.Show($"Adopcja zwierzęcia {wybrane.Nazwa} została zapisana.", "Sukces", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Błąd", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    /// <summary>Wczytuje dane wybranego wniosku do formularza i panelu szczegółów.</summary>
    private void ListaWnioskow_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ListaWnioskow.SelectedItem is not WniosekWidok w) return;

        _edytowanyWniosekId = w.WniosekId;
        AdopcjaImieTextBox.Text = w.Imie;
        AdopcjaNazwiskoTextBox.Text = w.Nazwisko;
        AdopcjaKontaktTextBox.Text = w.Kontakt;
        AdopcjaAdresTextBox.Text = w.Adres;
        AdopcjaZweryfikowanyCheckBox.IsChecked = w.ZweryfikowanyDom;
        WniosekStatusComboBox.SelectedItem = w.Status;
        AdopcjaNotatkaTextBox.Text = w.Notatka;

        string domTekst = w.ZweryfikowanyDom ? "Tak" : "Nie";
        string uwagi = string.IsNullOrWhiteSpace(w.Notatka) ? "Brak" : w.Notatka;

        SzczegolyWnioskuTextBlock.Text =
            $"Wniosek #{w.WniosekId} ({w.Status})\n" +
            $"Zwierzę: {w.NazwaZwierzecia}\n" +
            $"Adoptujący: {w.Imie} {w.Nazwisko}\n" +
            $"Adres pobytu zwierzęcia: {w.Adres}\n" +
            $"Kontakt: {w.Kontakt}\n" +
            $"Dom zweryfikowany: {domTekst}\n" +
            $"Notatka: {uwagi}";
    }

    /// <summary>Zapisuje zmiany wybranego wniosku i pokazuje komunikat o wyniku.</summary>
    private void ZapiszZmianyWniosku_Click(object sender, RoutedEventArgs e)
    {
        if (_edytowanyWniosekId is null)
        {
            MessageBox.Show("Wybierz wniosek z listy po prawej stronie, aby go zmodyfikować.");
            return;
        }

        try
        {
            var status = WniosekStatusComboBox.SelectedItem is StatusWniosku s ? s : StatusWniosku.Zaakceptowany;
            _serwis.AktualizujWniosek(
                _edytowanyWniosekId.Value,
                AdopcjaImieTextBox.Text,
                AdopcjaNazwiskoTextBox.Text,
                AdopcjaKontaktTextBox.Text,
                AdopcjaAdresTextBox.Text,
                AdopcjaZweryfikowanyCheckBox.IsChecked == true,
                status,
                AdopcjaNotatkaTextBox.Text);

            OdswiezWszystko();
            MessageBox.Show($"Wniosek #{_edytowanyWniosekId.Value} został zaktualizowany.", "Sukces", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Błąd", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    /// <summary>Łączy datę i godzinę z formularza, sprawdzając poprawność obu wartości.</summary>
    private DateTime PobierzDateIGodzineWizyty()
    {
        if (WizytaDataPicker.SelectedDate is null)
            throw new FormatException("Wybierz datę wizyty.");

        if (!TimeSpan.TryParseExact(WizytaGodzinaTextBox.Text.Trim(), ["hh\\:mm", "h\\:mm"], CultureInfo.InvariantCulture, out var godzina))
            throw new FormatException("Podaj godzinę w formacie HH:mm (np. 14:30).");

        return WizytaDataPicker.SelectedDate.Value.Date + godzina;
    }

    /// <summary>Tworzy wizytę z formularza, zapisuje ją i odświeża listę spotkań.</summary>
    private void DodajWizyte_Click(object sender, RoutedEventArgs e)
    {
        if (WizytaZwierzeComboBox.SelectedItem is not Zwierze z) { MessageBox.Show("Wybierz zwierzę do spotkania."); return; }

        try
        {
            _serwis.DodajWizyte(new WizytaSpotkania
            {
                ZwierzeId = z.Id,
                DataSpotkania = PobierzDateIGodzineWizyty(),
                OdwiedzajacyImieNazwisko = WizytaOsobaTextBox.Text,
                Kontakt = WizytaKontaktTextBox.Text,
                Status = WizytaStatusComboBox.SelectedItem is StatusWizyty st ? st : StatusWizyty.Zaplanowana,
                Notatka = WizytaNotatkaTextBox.Text
            });

            OdswiezWszystko();
            WyczyscFormularzWizyty();
            MessageBox.Show("Wizyta została zapisana.", "Sukces", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Błąd", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    /// <summary>Zapisuje zmienione dane wybranej wizyty.</summary>
    private void AktualizujWizyte_Click(object sender, RoutedEventArgs e)
    {
        if (_edytowanaWizytaId is null) { MessageBox.Show("Wybierz wizytę z listy, aby ją zmodyfikować."); return; }
        if (WizytaZwierzeComboBox.SelectedItem is not Zwierze z) { MessageBox.Show("Wybierz zwierzę."); return; }

        try
        {
            var status = WizytaStatusComboBox.SelectedItem is StatusWizyty st ? st : StatusWizyty.Zaplanowana;
            _serwis.AktualizujWizyte(
                _edytowanaWizytaId.Value,
                z.Id,
                PobierzDateIGodzineWizyty(),
                WizytaOsobaTextBox.Text,
                WizytaKontaktTextBox.Text,
                status,
                WizytaNotatkaTextBox.Text);

            OdswiezWszystko();
            MessageBox.Show("Wizyta została zaktualizowana.", "Sukces", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Błąd", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    /// <summary>Usuwa wybraną wizytę i aktualizuje listę spotkań.</summary>
    private void UsunWizyte_Click(object sender, RoutedEventArgs e)
    {
        if (_edytowanaWizytaId is null) return;
        _serwis.UsunWizyte(_edytowanaWizytaId.Value);
        OdswiezWszystko();
        WyczyscFormularzWizyty();
    }

    /// <summary>Wczytuje dane wybranej wizyty do formularza edycji.</summary>
    private void ListaWizyt_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ListaWizyt.SelectedItem is not WizytaSpotkaniaWidok w) return;

        _edytowanaWizytaId = w.WizytaId;
        WizytaDataPicker.SelectedDate = w.DataSpotkania.Date;
        WizytaGodzinaTextBox.Text = w.DataSpotkania.ToString("HH:mm");
        WizytaOsobaTextBox.Text = w.OdwiedzajacyImieNazwisko;
        WizytaKontaktTextBox.Text = w.Kontakt;
        WizytaStatusComboBox.SelectedItem = w.Status;
        WizytaNotatkaTextBox.Text = w.Notatka;

        if (WizytaZwierzeComboBox.ItemsSource is IEnumerable<Zwierze> lista)
        {
            foreach (Zwierze zwierze in lista)
            {
                if (zwierze.Id == w.ZwierzeId)
                {
                    WizytaZwierzeComboBox.SelectedItem = zwierze;
                    break;
                }
            }
        }
    }

    /// <summary>Obsługuje przycisk czyszczenia formularza zwierzęcia.</summary>
    private void Wyczysc_Click(object sender, RoutedEventArgs e) => WyczyscFormularz();

    /// <summary>Przywraca domyślne wartości formularza zwierzęcia i kończy edycję rekordu.</summary>
    private void WyczyscFormularz()
    {
        _edytowaneId = null;
        NazwaTextBox.Clear();
        WagaTextBox.Text = "10";
        WiekTextBox.Text = "2";
        CechaTextBox.Text = "Mieszaniec";
        StatusComboBox.ItemsSource = PobierzStatusyZwierzat(false);
        StatusComboBox.IsEnabled = true;
        StatusComboBox.SelectedIndex = 0;
        ListaZwierzat.SelectedItem = null;
    }

    /// <summary>Obsługuje przycisk czyszczenia formularza adopcji.</summary>
    private void WyczyscAdopcje_Click(object sender, RoutedEventArgs e) => WyczyscFormularzAdopcji();

    /// <summary>Czyści dane adoptującego i wniosku oraz resetuje panel szczegółów.</summary>
    private void WyczyscFormularzAdopcji()
    {
        _edytowanyWniosekId = null;
        AdopcjaImieTextBox.Clear();
        AdopcjaNazwiskoTextBox.Clear();
        AdopcjaKontaktTextBox.Clear();
        AdopcjaAdresTextBox.Clear();
        AdopcjaZweryfikowanyCheckBox.IsChecked = false;
        WniosekStatusComboBox.SelectedItem = StatusWniosku.Zaakceptowany;
        AdopcjaNotatkaTextBox.Clear();
        ListaWnioskow.SelectedItem = null;
        SzczegolyWnioskuTextBlock.Text = "Wybierz wniosek z listy powyżej, aby zobaczyć dane i adres adoptującego.";
    }

    /// <summary>Obsługuje przycisk czyszczenia formularza wizyty.</summary>
    private void WyczyscWizyte_Click(object sender, RoutedEventArgs e) => WyczyscFormularzWizyty();

    /// <summary>Przywraca domyślne wartości pól wizyty i kończy edycję wybranego spotkania.</summary>
    private void WyczyscFormularzWizyty()
    {
        _edytowanaWizytaId = null;
        WizytaDataPicker.SelectedDate = DateTime.Today.AddDays(1);
        WizytaGodzinaTextBox.Text = "14:00";
        WizytaOsobaTextBox.Clear();
        WizytaKontaktTextBox.Clear();
        WizytaStatusComboBox.SelectedIndex = 0;
        WizytaNotatkaTextBox.Clear();
        ListaWizyt.SelectedItem = null;
    }
}