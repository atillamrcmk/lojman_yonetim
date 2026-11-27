using Lojman.Desktop.Controls;
using Lojman.Desktop.Shell;
using Lojman.Desktop.Theme;
using Lojman.Infrastructure.Excel;

namespace Lojman.Desktop.Pages;

public sealed class AktarimWizard : Form
{
    private readonly AppShell _shell;
    private readonly ListeAktarici _aktarici = new();
    private int _step;
    private readonly Panel _host;
    private readonly Label _stepLabel;
    private readonly PrimaryButton _btnNext;
    private readonly SecondaryButton _btnBack;

    private string? _dosya;
    private AktarimOnizleme? _onizleme;
    private ComboBox? _sayfa;
    private NumericUpDown? _baslikSatiri;
    private ComboBox? _colSicil;
    private ComboBox? _colAd;
    private ComboBox? _colPuan;
    private ComboBox? _colHizmet;
    private ComboBox? _colYil;
    private StyledDataGridView? _preview;
    private Label? _ozet;
    private readonly Dictionary<string, string> _esleme = new(StringComparer.OrdinalIgnoreCase);

    public AktarimWizard(AppShell shell)
    {
        _shell = shell;
        Text = "Excel'den Aktar";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(780, 560);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        AppTheme.ApplyFormDefaults(this);
        BackColor = AppTheme.Content;

        _stepLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 40,
            Font = AppTheme.FontSection,
            Padding = new Padding(20, 12, 0, 0),
            Text = "1 / 4 — Dosya seç",
        };
        _host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20) };

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 56, Padding = new Padding(20, 10, 20, 10) };
        _btnNext = new PrimaryButton { Text = "İleri" };
        _btnNext.Click += (_, _) => Ileri();
        _btnBack = new SecondaryButton { Text = "Geri", Enabled = false };
        _btnBack.Click += (_, _) => Geri();
        var btnIptal = new SecondaryButton { Text = "İptal" };
        btnIptal.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        flow.Controls.Add(_btnNext);
        flow.Controls.Add(_btnBack);
        flow.Controls.Add(btnIptal);
        foreach (Control c in flow.Controls) c.Margin = new Padding(8, 0, 0, 0);
        bottom.Controls.Add(flow);

        Controls.Add(_host);
        Controls.Add(bottom);
        Controls.Add(_stepLabel);
        ShowStep();
    }

    private void ShowStep()
    {
        _host.Controls.Clear();
        _btnBack.Enabled = _step > 0;
        switch (_step)
        {
            case 0:
                _stepLabel.Text = "1 / 4 — Dosya seç";
                _btnNext.Text = "İleri";
                StepDosya();
                break;
            case 1:
                _stepLabel.Text = "2 / 4 — Sütunları kontrol et";
                _btnNext.Text = "İleri";
                StepSutun();
                break;
            case 2:
                _stepLabel.Text = "3 / 4 — Önizleme";
                _btnNext.Text = "İleri";
                StepOnizleme();
                break;
            case 3:
                _stepLabel.Text = "4 / 4 — Aktar";
                _btnNext.Text = "Aktar";
                StepAktar();
                break;
        }
    }

    private void StepDosya()
    {
        var lbl = new Label
        {
            Text = _dosya is null ? "Geçmiş personel/puan listesi (.xlsx) seçin. Kaynak dosya değiştirilmez." : _dosya,
            AutoSize = false,
            Dock = DockStyle.Top,
            Height = 48,
            ForeColor = AppTheme.Text,
        };
        var btn = new PrimaryButton { Text = "Dosya Seç…", Dock = DockStyle.Top, Height = 40 };
        btn.Click += (_, _) =>
        {
            using var ofd = new OpenFileDialog { Filter = "Excel|*.xlsx;*.xlsm" };
            if (ofd.ShowDialog(this) != DialogResult.OK) return;
            _dosya = ofd.FileName;
            lbl.Text = _dosya;
            _sayfa = null;
            RefreshSayfaSecimi();
        };

        _sayfa = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 280 };
        AppTheme.StyleCombo(_sayfa);
        _baslikSatiri = new NumericUpDown { Minimum = 1, Maximum = 50, Value = 1, Width = 80 };
        if (_dosya is not null) RefreshSayfaSecimi();

        var fSayfa = new FormField { Label = "Sayfa", Width = 300, Input = _sayfa };
        var fBaslik = new FormField { Label = "Başlık satırı", Width = 140, Input = _baslikSatiri };
        var opts = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 90, WrapContents = false };
        opts.Controls.Add(fSayfa);
        opts.Controls.Add(fBaslik);

        _host.Controls.Add(opts);
        _host.Controls.Add(btn);
        _host.Controls.Add(lbl);
    }

    private void RefreshSayfaSecimi()
    {
        if (_sayfa is null || _dosya is null) return;
        _sayfa.Items.Clear();
        foreach (var s in _aktarici.SayfalariListele(_dosya))
            _sayfa.Items.Add(s);
        if (_sayfa.Items.Count > 0) _sayfa.SelectedIndex = 0;
    }

    private void StepSutun()
    {
        HazirlaOnizleme();
        var info = new Label
        {
            Text = "Önerilen eşleştirmeyi kontrol edin. Bilinmeyen alan tahminle zorlanmaz. Sicil yoksa ad yalnız öneridir.",
            Dock = DockStyle.Top,
            Height = 44,
            ForeColor = AppTheme.SecondaryText,
        };

        var basliklar = _onizleme?.Basliklar.ToList() ?? new List<string>();
        _colSicil = MakeCol(basliklar, "SicilNo");
        _colAd = MakeCol(basliklar, "AdSoyad");
        _colPuan = MakeCol(basliklar, "ToplamPuan", optional: true);
        _colHizmet = MakeCol(basliklar, "HizmetSuresi", optional: true);
        _colYil = MakeCol(basliklar, "DegerlendirmeYili", optional: true);

        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true };
        flow.Controls.Add(new FormField { Label = "Sicil", Width = 260, Input = _colSicil });
        flow.Controls.Add(new FormField { Label = "Ad Soyad", Width = 260, Input = _colAd });
        flow.Controls.Add(new FormField { Label = "Puan (isteğe bağlı)", Width = 260, Input = _colPuan });
        flow.Controls.Add(new FormField { Label = "Hizmet süresi (isteğe bağlı)", Width = 260, Input = _colHizmet });
        flow.Controls.Add(new FormField { Label = "Yıl (isteğe bağlı)", Width = 260, Input = _colYil });

        if (_onizleme?.MukerrerAktarim == true)
        {
            var warn = new Label
            {
                Text = "Bu dosya daha önce aktarılmış görünüyor. Tekrar aktarım mükerrer kayıt üretebilir.",
                Dock = DockStyle.Top,
                Height = 36,
                ForeColor = Color.FromArgb(122, 47, 47),
                BackColor = Color.FromArgb(252, 232, 230),
                Padding = new Padding(8),
            };
            _host.Controls.Add(flow);
            _host.Controls.Add(warn);
            _host.Controls.Add(info);
        }
        else
        {
            _host.Controls.Add(flow);
            _host.Controls.Add(info);
        }
    }

    private ComboBox MakeCol(List<string> basliklar, string alan, bool optional = false)
    {
        var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 240 };
        AppTheme.StyleCombo(cb);
        if (optional) cb.Items.Add("(yok)");
        foreach (var h in basliklar) cb.Items.Add(h);

        var oneri = _onizleme?.Oneriler.FirstOrDefault(o => o.OnerilenAlan == alan && o.Guven >= 0.65);
        if (oneri is not null)
        {
            var idx = cb.Items.IndexOf(oneri.KaynakBaslik);
            if (idx >= 0) cb.SelectedIndex = idx;
        }
        else if (cb.Items.Count > 0)
            cb.SelectedIndex = 0;
        return cb;
    }

    private void HazirlaOnizleme()
    {
        if (_dosya is null) return;
        var sayfa = _sayfa?.SelectedItem?.ToString();
        var baslik = (int)(_baslikSatiri?.Value ?? 1);
        _onizleme = _aktarici.Onizle(_dosya, sayfa, baslik, null, _shell.App.Store.Depo.Aktarimlar);
    }

    private void StepOnizleme()
    {
        UygulaEsleme();
        HazirlaOnizleme();
        _preview = new StyledDataGridView { Dock = DockStyle.Fill };
        _preview.Columns.Add("Sicil", "Sicil");
        _preview.Columns.Add("Ad", "Ad Soyad");
        _preview.Columns.Add("Puan", "Kaynak puan");
        _preview.Columns.Add("Durum", "Durum");

        foreach (var s in (_onizleme?.Satirlar ?? Array.Empty<AktarimSatiri>()).Take(50))
        {
            var sicil = s.Degerler.GetValueOrDefault("SicilNo") ?? "";
            var ad = s.Degerler.GetValueOrDefault("AdSoyad") ?? "";
            var puan = s.Degerler.GetValueOrDefault("ToplamPuan") ?? "";
            var varMi = _shell.App.Store.Depo.Personeller
                .Any(p => p.SicilNo.Trim().Equals(sicil.Trim(), StringComparison.OrdinalIgnoreCase));
            var durum = string.IsNullOrWhiteSpace(sicil) ? "Sicil yok — birleştirilmez"
                : varMi ? "Sicil mevcut — puan eklenebilir" : "Yeni personel";
            _preview.Rows.Add(sicil, ad, puan, durum);
        }

        var lbl = new Label
        {
            Text = $"Önizleme (ilk 50 / {_onizleme?.Satirlar.Count ?? 0}). Onaylamadan ana veriye yazılmaz.",
            Dock = DockStyle.Top,
            Height = 36,
            ForeColor = AppTheme.SecondaryText,
        };
        _host.Controls.Add(_preview);
        _host.Controls.Add(lbl);
    }

    private void UygulaEsleme()
    {
        _esleme.Clear();
        void Map(ComboBox? cb, string alan)
        {
            if (cb?.SelectedItem is null) return;
            var v = cb.SelectedItem.ToString();
            if (string.IsNullOrWhiteSpace(v) || v == "(yok)") return;
            _esleme[alan] = v;
        }
        Map(_colSicil, "SicilNo");
        Map(_colAd, "AdSoyad");
        Map(_colPuan, "ToplamPuan");
        Map(_colHizmet, "HizmetSuresi");
        Map(_colYil, "DegerlendirmeYili");

        if (_dosya is null) return;
        var sayfa = _sayfa?.SelectedItem?.ToString();
        var baslik = (int)(_baslikSatiri?.Value ?? 1);
        _onizleme = _aktarici.Onizle(_dosya, sayfa, baslik, _esleme, _shell.App.Store.Depo.Aktarimlar);
    }

    private void StepAktar()
    {
        _ozet = new Label
        {
            Dock = DockStyle.Fill,
            Font = AppTheme.FontBody,
            ForeColor = AppTheme.Text,
            Text = "Aktar düğmesine basınca önce yedek alınır; personel ve varsa kaynak puanlar yazılır. Kaynak Excel değiştirilmez. Otomatik kişi birleştirme yoktur.",
        };
        _host.Controls.Add(_ozet);
    }

    private void Ileri()
    {
        if (_step == 0)
        {
            if (_dosya is null)
            {
                MessageBox.Show(this, "Geçerli bir Excel dosyası seçin.", "Aktarım",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            HazirlaOnizleme();
            if (_onizleme is null || _onizleme.Satirlar.Count == 0)
            {
                MessageBox.Show(this, "Okunabilir satır bulunamadı.", "Aktarım",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _step = 1;
            ShowStep();
            return;
        }
        if (_step == 1)
        {
            if (_colSicil?.SelectedItem is null || _colAd?.SelectedItem is null ||
                _colSicil.SelectedItem.ToString() == "(yok)" || _colAd.SelectedItem.ToString() == "(yok)")
            {
                MessageBox.Show(this, "Sicil ve Ad Soyad eşleştirmesi gerekli.", "Aktarım",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _step = 2;
            ShowStep();
            return;
        }
        if (_step == 2)
        {
            _step = 3;
            ShowStep();
            return;
        }

        try { _shell.App.YedekAl(); } catch { /* yedek opsiyonel uyarı */ }

        UygulaEsleme();
        var rows = new List<(string, string, decimal?, string?, int?, int)>();
        foreach (var s in _onizleme?.Satirlar ?? Array.Empty<AktarimSatiri>())
        {
            var sicil = s.Degerler.GetValueOrDefault("SicilNo") ?? "";
            var ad = s.Degerler.GetValueOrDefault("AdSoyad") ?? "";
            var puan = ListeAktarici.OndalikParse(s.Degerler.GetValueOrDefault("ToplamPuan"));
            var hizmet = s.Degerler.GetValueOrDefault("HizmetSuresi");
            int? yil = null;
            if (int.TryParse(s.Degerler.GetValueOrDefault("DegerlendirmeYili"), out var y)) yil = y;
            rows.Add((sicil, ad, puan, hizmet, yil, s.SatirNo));
        }

        var sonuc = _shell.App.Aktarim.PersonelVePuanAktar(rows, _dosya ?? "excel", _onizleme?.DosyaHash);
        _shell.ShowToastSuccess($"Aktarım: {sonuc.BasariliSayisi} başarılı, {sonuc.HataliSayisi} hatalı ({sonuc.Durum}).");
        DialogResult = DialogResult.OK;
        Close();
    }

    private void Geri()
    {
        if (_step <= 0) return;
        _step--;
        ShowStep();
    }
}
