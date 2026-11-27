using Lojman.Desktop.Controls;
using Lojman.Desktop.Shell;
using Lojman.Desktop.Theme;
using Lojman.Desktop.Ui;
using Lojman.Domain.Models;

namespace Lojman.Desktop.Pages;

public sealed class SiralamaPage : UserControl
{
    private const string TumYillar = "Tüm yıllar (özet)";
    private readonly AppShell _shell;
    private readonly ComboBox _yil;
    private readonly TextBox _arama;
    private readonly ComboBox _filtre;
    private readonly Label _bilgi;
    private readonly StyledDataGridView _resmi;
    private readonly StyledDataGridView _disi;
    private readonly EmptyState _empty;

    public SiralamaPage(AppShell shell)
    {
        _shell = shell;
        Dock = DockStyle.Fill;
        BackColor = AppTheme.PageBg;

        var header = new PageHeader
        {
            Title = "Puan Sıralaması",
            Subtitle = "Her yıl kendi cetvelidir. 2 yıldır bekleyen kişi bu yıl yenileyince bu yılın listesinde çıkar.",
        };

        _yil = new ComboBox
        {
            Width = 170,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = AppTheme.FontBody,
        };
        AppTheme.StyleCombo(_yil);
        DoldurYillar();

        var btnYenile = new PrimaryButton { Text = "Sıralamayı Yenile" };
        btnYenile.Click += (_, _) => Yenile();
        var btnExcel = new SecondaryButton { Text = "Excel Çıktısı" };
        btnExcel.Click += (_, _) => ExcelCikti();
        var btnKarsilastir = new SecondaryButton { Text = "Puan Karşılaştır" };
        btnKarsilastir.Click += (_, _) =>
        {
            using var dlg = new KarsilastirmaDialog(_shell);
            dlg.ShowDialog(_shell);
        };
        var yilWrap = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        yilWrap.Controls.Add(new Label
        {
            Text = "Cetvel yılı",
            AutoSize = true,
            Padding = new Padding(0, 10, 6, 0),
            ForeColor = AppTheme.SecondaryText,
        });
        yilWrap.Controls.Add(_yil);
        header.SetActions(yilWrap, btnKarsilastir, btnExcel, btnYenile);

        var filter = new Panel
        {
            Dock = DockStyle.Top,
            Height = 100,
            BackColor = AppTheme.Content,
            Padding = new Padding(AppTheme.PagePadding, 8, AppTheme.PagePadding, 8),
        };
        _arama = new TextBox { Width = 240, PlaceholderText = "Ad / sicil ara…" };
        AppTheme.StyleTextBox(_arama);
        _filtre = new ComboBox { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
        AppTheme.StyleCombo(_filtre);
        _filtre.Items.AddRange(new object[] { "Tümü", "Resmi cetvel", "Liste dışı" });
        _filtre.SelectedIndex = 0;
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            WrapContents = false,
        };
        flow.Controls.Add(_arama);
        flow.Controls.Add(_filtre);
        foreach (Control c in flow.Controls) c.Margin = new Padding(0, 0, 10, 0);

        _bilgi = new Label
        {
            Dock = DockStyle.Fill,
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.SecondaryText,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = BilgiMetni(),
        };
        filter.Controls.Add(_bilgi);
        filter.Controls.Add(flow);

        _arama.TextChanged += (_, _) => Yenile();
        _filtre.SelectedIndexChanged += (_, _) => Yenile();
        _yil.SelectedIndexChanged += (_, _) =>
        {
            _bilgi.Text = BilgiMetni();
            Yenile();
        };

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(AppTheme.PagePadding) };
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 360,
        };

        _resmi = MakeGrid(true);
        _disi = MakeGrid(false);
        _empty = new EmptyState
        {
            TitleText = "Bu seçimde sıralama yok",
            BodyText = "Yılı değiştirin veya başvuruyu hesaplayın. “Tüm yıllar” ile her cetveli bir arada görebilirsiniz.",
        };

        var resmiHost = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Content };
        var resmiLbl = new Label
        {
            Text = "Sıralama listesi",
            Dock = DockStyle.Top,
            Height = 32,
            Font = AppTheme.FontSection,
            Padding = new Padding(12, 8, 0, 0),
        };
        resmiHost.Controls.Add(_resmi);
        resmiHost.Controls.Add(_empty);
        resmiHost.Controls.Add(resmiLbl);

        var disiHost = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Content };
        var disiLbl = new Label
        {
            Text = "Liste dışı (henüz toplam puan yok)",
            Dock = DockStyle.Top,
            Height = 32,
            Font = AppTheme.FontSection,
            Padding = new Padding(12, 8, 0, 0),
            ForeColor = AppTheme.SecondaryText,
        };
        disiHost.Controls.Add(_disi);
        disiHost.Controls.Add(disiLbl);

        split.Panel1.Controls.Add(resmiHost);
        split.Panel2.Controls.Add(disiHost);
        body.Controls.Add(split);

        Controls.Add(body);
        Controls.Add(filter);
        Controls.Add(header);
        Yenile();
    }

    private void DoldurYillar()
    {
        _yil.Items.Clear();
        var yillar = _shell.App.Store.Depo.Basvurular
            .Where(b => b.Durum != Domain.BasvuruDurumu.Iptal)
            .Select(b => b.DegerlendirmeYili)
            .Distinct()
            .OrderByDescending(y => y)
            .ToList();
        if (yillar.Count == 0)
            yillar.Add(DateTime.Now.Year);
        foreach (var y in yillar)
            _yil.Items.Add(y.ToString());
        _yil.Items.Add(TumYillar);
        _yil.SelectedIndex = 0;
    }

    private string BilgiMetni()
    {
        if (_yil.SelectedItem?.ToString() == TumYillar)
            return "Özet: Tüm yılların sıralaması alt alta. Resmi işlemde ilgili yılı seçip o yılın cetvelini kullanın. "
                 + "Bekleme puanı ilk başvuru tarihinden hesaba esas tarihe kadar işler (2 yıl beklediyse puan artar).";
        return "Bu yılın cetveli. Geçen yıl başvurup bu yıl yenileyenler bu listede yer alır. "
             + "İlk başvuru tarihi değişmez; bekleme süresi uzadıkça (h) puanı artar. "
             + "Tüm yılları bir arada görmek için “Tüm yıllar (özet)” seçin.";
    }

    private static StyledDataGridView MakeGrid(bool resmi)
    {
        var g = new StyledDataGridView();
        g.Columns.Add("Yil", "Yıl");
        g.Columns.Add("Sira", "Sıra");
        g.Columns.Add("Sicil", "Sicil");
        g.Columns.Add("Ad", "Ad Soyad");
        g.Columns.Add("Gorev", "Görev Yeri");
        g.Columns.Add("Puan", "Toplam Puan");
        g.Columns.Add("Hizmet", "Hizmet");
        g.Columns.Add("IlkBasvuru", "İlk başvuru");
        g.Columns.Add("Bekleme", "Bekleme");
        g.Columns.Add("Durum", "Durum");
        g.Columns.Add("AdCekme", "Ad Çekme");
        g.Columns.Add("Not", "Not");
        g.Columns["Yil"]!.FillWeight = 50;
        g.Columns["Sira"]!.FillWeight = 45;
        g.Columns["IlkBasvuru"]!.FillWeight = 80;
        g.Columns["Bekleme"]!.FillWeight = 120;
        if (!resmi)
            g.Columns["Sira"]!.Visible = false;
        return g;
    }

    private void Yenile()
    {
        var tum = _yil.SelectedItem?.ToString() == TumYillar;
        List<SiraCetveliSatiri> cetvel;
        List<SiraCetveliSatiri> disi;
        if (tum)
            (cetvel, disi) = _shell.App.Siralama.TumYillarOzeti();
        else
        {
            var yil = int.TryParse(_yil.SelectedItem?.ToString(), out var y) ? y : DateTime.Now.Year;
            (cetvel, disi) = _shell.App.Siralama.YilCetveli(yil);
        }

        var q = _arama.Text.Trim().ToLowerInvariant();
        var filtre = _filtre.SelectedItem?.ToString();

        _resmi.Rows.Clear();
        _disi.Rows.Clear();
        _resmi.Columns["Yil"]!.Visible = tum;
        _disi.Columns["Yil"]!.Visible = tum;

        if (filtre is null or "Tümü" or "Resmi cetvel")
        {
            foreach (var s in cetvel)
            {
                if (!Esles(s, q)) continue;
                var siraGoster = s.AdCekmeGerekli ? "—" : s.Sira.ToString();
                var personel = _shell.App.Store.Depo.Personeller.FirstOrDefault(p => p.PersonelId == s.PersonelId);
                _resmi.Rows.Add(
                    s.DegerlendirmeYili > 0 ? s.DegerlendirmeYili.ToString() : "",
                    siraGoster,
                    personel?.SicilNo ?? "",
                    s.AdSoyad,
                    s.GorevYeri,
                    s.ToplamPuan?.ToString("0.##"),
                    s.HizmetSuresi,
                    s.IlkBasvuruTarihi ?? "—",
                    KisaltBekleme(s.BeklemeSuresi),
                    UiHelpers.SiralamaDurumMetni(s.Durum),
                    s.AdCekmeGerekli ? "Gerekli" : "",
                    s.Not);
            }
        }

        if (filtre is null or "Tümü" or "Liste dışı")
        {
            foreach (var s in disi)
            {
                if (!Esles(s, q)) continue;
                var personel = _shell.App.Store.Depo.Personeller.FirstOrDefault(p => p.PersonelId == s.PersonelId);
                _disi.Rows.Add(
                    s.DegerlendirmeYili > 0 ? s.DegerlendirmeYili.ToString() : "",
                    "",
                    personel?.SicilNo ?? "",
                    s.AdSoyad,
                    s.GorevYeri,
                    s.ToplamPuan?.ToString("0.##") ?? "—",
                    s.HizmetSuresi,
                    s.IlkBasvuruTarihi ?? "—",
                    KisaltBekleme(s.BeklemeSuresi),
                    UiHelpers.SiralamaDurumMetni(s.Durum),
                    "",
                    s.Not);
            }
        }

        var bos = _resmi.Rows.Count == 0;
        _empty.Visible = bos;
        _resmi.Visible = !bos;
    }

    private static string KisaltBekleme(string? metin)
    {
        if (string.IsNullOrWhiteSpace(metin)) return "—";
        // "bekleme başlangıcı 15.03.2025 – 01.04.2025: 0 yıl 0 ay 17 gün" → kısa göster
        var idx = metin.IndexOf(':');
        if (idx > 0 && idx < metin.Length - 1)
            return metin[(idx + 1)..].Trim();
        return metin;
    }

    private static bool Esles(SiraCetveliSatiri s, string q)
    {
        if (string.IsNullOrEmpty(q)) return true;
        return (s.AdSoyad ?? "").ToLowerInvariant().Contains(q)
               || (s.GorevYeri ?? "").ToLowerInvariant().Contains(q);
    }

    private void ExcelCikti()
    {
        try
        {
            if (_yil.SelectedItem?.ToString() == TumYillar)
            {
                _shell.ShowToastInfo("Excel için tek bir yıl seçin (ör. 2026).");
                return;
            }
            var yil = int.TryParse(_yil.SelectedItem?.ToString(), out var y) ? y : DateTime.Now.Year;
            var cetvel = _shell.App.Siralama.Kaydet(yil);
            if (_shell.App.Rapor is null)
            {
                _shell.ShowToastError("Rapor servisi yok.");
                return;
            }
            using var sfd = new SaveFileDialog
            {
                Filter = "Excel|*.xlsx",
                FileName = $"sira_cetveli_{yil}.xlsx",
            };
            if (sfd.ShowDialog(_shell) != DialogResult.OK) return;
            _shell.App.Rapor.SiraCetveliYaz(cetvel, sfd.FileName);
            _shell.ShowToastSuccess("Excel kaydedildi.");
        }
        catch (Exception ex)
        {
            HataGunlugu.Yaz(ex, "SiralamaExcel");
            _shell.ShowToastError(ex.Message);
        }
    }
}
