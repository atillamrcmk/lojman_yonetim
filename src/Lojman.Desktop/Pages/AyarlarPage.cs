using Lojman.Application.Services;
using Lojman.Desktop.Controls;
using Lojman.Desktop.Shell;
using Lojman.Desktop.Theme;
using Lojman.Desktop.Ui;
using Lojman.Domain;
using Lojman.Infrastructure.Excel;

namespace Lojman.Desktop.Pages;

public sealed class AyarlarPage : UserControl
{
    private readonly AppShell _shell;
    private readonly Panel _scroll;
    private readonly Panel _stack;
    private readonly Label _yol;
    private readonly StyledDataGridView _yedekler;
    private readonly StyledDataGridView _katsayilar;
    private readonly StyledDataGridView _politikalar;
    private readonly StyledDataGridView _acikKonular;
    private readonly Label _teknik;
    private readonly List<Panel> _sections = new();

    public AyarlarPage(AppShell shell)
    {
        _shell = shell;
        Dock = DockStyle.Fill;
        BackColor = AppTheme.PageBg;

        var header = new PageHeader
        {
            Title = "Ayarlar ve Yedekleme",
            Subtitle = "Veri yolu, katsayılar, politikalar — parola doğrulaması yok",
        };

        _scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(AppTheme.PagePadding),
            BackColor = AppTheme.PageBg,
        };

        _stack = new Panel
        {
            Location = new Point(0, 0),
            AutoSize = false,
            BackColor = AppTheme.PageBg,
        };

        // —— Veri dosyası ——
        var secYol = MakeSection("Veri dosyası", 170, out var yolBody);
        _yol = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = false,
            Height = 36,
            Font = AppTheme.FontBody,
            ForeColor = AppTheme.Text,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = DataPath(),
        };
        var yolFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 96,
            WrapContents = true,
            Padding = new Padding(0, 4, 0, 0),
        };
        var btnYedek = new PrimaryButton
        {
            Text = "Yedek Al",
            AutoSize = true,
            MinimumSize = new Size(120, AppTheme.ButtonHeight),
            Margin = new Padding(0, 0, 10, 8),
        };
        btnYedek.Click += (_, _) => YedekAl();
        var btnGeri = new SecondaryButton
        {
            Text = "Yedekten Geri Yükle",
            AutoSize = true,
            MinimumSize = new Size(180, AppTheme.ButtonHeight),
            Margin = new Padding(0, 0, 10, 8),
        };
        btnGeri.Click += (_, _) => GeriYukle();
        var btnSifirla = new SecondaryButton
        {
            Text = "Tüm Verileri Sıfırla",
            AutoSize = true,
            MinimumSize = new Size(180, AppTheme.ButtonHeight),
            Margin = new Padding(0, 0, 0, 8),
        };
        btnSifirla.Click += (_, _) => VerileriSifirla();
        yolFlow.Controls.Add(btnYedek);
        yolFlow.Controls.Add(btnGeri);
        yolFlow.Controls.Add(btnSifirla);
        // Dock.Top: ilk eklenen kenara en yakın (üstte)
        yolBody.Controls.Add(_yol);
        yolBody.Controls.Add(yolFlow);

        // —— Yedekler ——
        var secYedek = MakeSection("Yedekler", 200, out var yedekBody);
        _yedekler = MakeGrid(140);
        _yedekler.Columns.Add("Dosya", "Dosya");
        _yedekler.Columns.Add("Tarih", "Tarih");
        _yedekler.Columns["Dosya"]!.FillWeight = 70;
        _yedekler.Columns["Tarih"]!.FillWeight = 30;
        yedekBody.Controls.Add(_yedekler);

        // —— Katsayılar ——
        var secKat = MakeSection("Memur maaş katsayıları", 230, out var katBody);
        var katHead = ButtonBar();
        var btnKatsayi = new SecondaryButton
        {
            Text = "Katsayı Ekle",
            AutoSize = true,
            MinimumSize = new Size(140, AppTheme.ButtonHeight),
            Margin = new Padding(0, 0, 0, 8),
        };
        btnKatsayi.Click += (_, _) => KatsayiEkle();
        katHead.Controls.Add(btnKatsayi);
        _katsayilar = MakeGrid(140);
        _katsayilar.Columns.Add("Baslangic", "Başlangıç");
        _katsayilar.Columns.Add("Bitis", "Bitiş");
        _katsayilar.Columns.Add("Deger", "Değer");
        _katsayilar.Columns.Add("Dayanak", "Kaynak / Dayanak");
        _katsayilar.Columns["Dayanak"]!.FillWeight = 40;
        // Dock.Top başlık çubuğu üstte, grid Fill
        katBody.Controls.Add(_katsayilar);
        katBody.Controls.Add(katHead);

        // —— Politikalar ——
        var secPol = MakeSection("Hesaplama politikaları", 280, out var polBody);
        var polHead = ButtonBar();
        var btnPol = new SecondaryButton
        {
            Text = "Seçili Politikayı Doğrula",
            AutoSize = true,
            MinimumSize = new Size(200, AppTheme.ButtonHeight),
            Margin = new Padding(0, 0, 10, 8),
        };
        btnPol.Click += (_, _) => PolitikaDogrula();
        var btnPolHepsi = new SecondaryButton
        {
            Text = "Önerilenleri Doğrula (tümü)",
            AutoSize = true,
            MinimumSize = new Size(220, AppTheme.ButtonHeight),
            Margin = new Padding(0, 0, 0, 8),
        };
        btnPolHepsi.Click += (_, _) => OnerilenPolitikalariDogrula();
        polHead.Controls.Add(btnPol);
        polHead.Controls.Add(btnPolHepsi);
        _politikalar = MakeGrid(180);
        _politikalar.Columns.Add("Kod", "Kod");
        _politikalar.Columns.Add("Aciklama", "Açıklama");
        _politikalar.Columns.Add("Yontem", "Seçilen yöntem");
        _politikalar.Columns.Add("Durum", "Durum");
        _politikalar.Columns.Add("Dayanak", "Dayanak");
        _politikalar.Columns["Kod"]!.FillWeight = 18;
        _politikalar.Columns["Aciklama"]!.FillWeight = 32;
        _politikalar.Columns["Yontem"]!.FillWeight = 20;
        _politikalar.Columns["Durum"]!.FillWeight = 12;
        _politikalar.Columns["Dayanak"]!.FillWeight = 18;
        polBody.Controls.Add(_politikalar);
        polBody.Controls.Add(polHead);

        // —— Açık konular ——
        var secAk = MakeSection("Açık konular", 220, out var akBody);
        _acikKonular = MakeGrid(160);
        _acikKonular.Columns.Add("Kod", "Kod");
        _acikKonular.Columns.Add("Baslik", "Başlık");
        _acikKonular.Columns.Add("Durum", "Durum");
        _acikKonular.Columns["Baslik"]!.FillWeight = 60;
        akBody.Controls.Add(_acikKonular);

        // —— Teknik ——
        var secTek = MakeSection("Teknik bilgi", 140, out var tekBody);
        _teknik = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            Font = AppTheme.FontBody,
            ForeColor = AppTheme.SecondaryText,
        };
        tekBody.Controls.Add(_teknik);

        foreach (var s in new[] { secYol, secYedek, secKat, secPol, secAk, secTek })
            _stack.Controls.Add(s);

        _scroll.Controls.Add(_stack);
        _scroll.Resize += (_, _) => LayoutStack();
        _scroll.HandleCreated += (_, _) => ScheduleLayout();
        VisibleChanged += (_, _) => { if (Visible) ScheduleLayout(); };

        Controls.Add(_scroll);
        Controls.Add(header);
        Yenile();
    }

    private void ScheduleLayout()
    {
        if (!IsHandleCreated)
            return;
        BeginInvoke(LayoutStack);
    }

    private static FlowLayoutPanel ButtonBar() => new()
    {
        Dock = DockStyle.Top,
        Height = 52,
        WrapContents = true,
        Padding = new Padding(0, 0, 0, 4),
    };

    private static StyledDataGridView MakeGrid(int height) => new()
    {
        Dock = DockStyle.Fill,
        Height = height,
    };

    private Panel MakeSection(string title, int minHeight, out Panel body)
    {
        var card = new Panel
        {
            BackColor = AppTheme.Content,
            Padding = new Padding(20, 16, 20, 16),
            MinimumSize = new Size(480, minHeight),
            Margin = new Padding(0),
        };
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(AppTheme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };

        var lbl = new Label
        {
            Text = title,
            Font = AppTheme.FontSection,
            ForeColor = AppTheme.PrimaryDark,
            Dock = DockStyle.Top,
            Height = 36,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, 0, 0, 6),
        };

        body = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Content,
            Padding = new Padding(0),
        };

        // Dock: önce Fill, sonra Top → başlık üstte
        card.Controls.Add(body);
        card.Controls.Add(lbl);
        _sections.Add(card);
        return card;
    }

    private void LayoutStack()
    {
        if (!_scroll.IsHandleCreated) return;
        var pad = _scroll.Padding;
        var avail = Math.Max(520,
            _scroll.ClientSize.Width - pad.Horizontal - SystemInformation.VerticalScrollBarWidth - 8);
        var y = 0;
        const int gap = 16;

        foreach (var card in _sections)
        {
            var h = Math.Max(card.MinimumSize.Height, card.Height);
            // Grid'li kartlar: içerik yüksekliğini koru
            if (card.Controls.OfType<Panel>().FirstOrDefault(p => p.Dock == DockStyle.Fill) is { } body)
            {
                var grid = body.Controls.OfType<StyledDataGridView>().FirstOrDefault();
                if (grid is not null)
                    h = Math.Max(card.MinimumSize.Height, 36 + 52 + grid.Height + card.Padding.Vertical + 8);
            }
            card.SetBounds(0, y, avail, h);
            y += h + gap;
        }

        _stack.Size = new Size(avail, Math.Max(y, _scroll.ClientSize.Height - pad.Vertical));
        _stack.Location = new Point(pad.Left, pad.Top);

        if (_yol is not null)
            _yol.Width = Math.Max(200, avail - 48);
    }

    private string DataPath()
    {
        if (_shell.App.Store is ExcelDataStore eds)
            return eds.DosyaYolu;
        return "(bellek / bilinmeyen depo)";
    }

    private void Yenile()
    {
        _yol.Text = DataPath();
        _yedekler.Rows.Clear();
        if (_shell.App.Yedek is not null)
        {
            foreach (var f in _shell.App.Yedek.YedekleriListele())
            {
                var fi = new FileInfo(f);
                _yedekler.Rows.Add(fi.Name, fi.LastWriteTime.ToString("dd.MM.yyyy HH:mm"));
            }
        }

        _katsayilar.Rows.Clear();
        foreach (var k in _shell.App.Store.Depo.Katsayilar.OrderByDescending(x => x.GecerlilikBaslangic))
            _katsayilar.Rows.Add(k.GecerlilikBaslangic.ToString("dd.MM.yyyy"),
                k.GecerlilikBitis?.ToString("dd.MM.yyyy") ?? "—",
                k.Deger.ToString("0.######"),
                k.Dayanak);

        _politikalar.Rows.Clear();
        foreach (var p in _shell.App.Politikalar.Listele())
            _politikalar.Rows.Add(p.PolitikaKodu, p.Aciklama, p.SecilenYontem ?? "—",
                UiHelpers.PolitikaDurumMetni(p.Durum), p.Dayanak ?? "—");

        _acikKonular.Rows.Clear();
        foreach (var a in _shell.App.Store.Depo.AcikKonular)
            _acikKonular.Rows.Add(a.KonuKodu, a.Baslik, UiHelpers.AcikKonuDurumMetni(a.Durum));

        _teknik.Text =
            $".NET: {Environment.Version}\n" +
            $"Kullanıcı: {Environment.UserName}\n" +
            $"Hata günlüğü: {HataGunlugu.DosyaYolu}\n" +
            $"Şema: {_shell.App.Store.Depo.SistemBilgileri.FirstOrDefault(s => s.Anahtar == "SemaSurumu")?.Deger ?? "—"}";

        ScheduleLayout();
    }

    private void YedekAl()
    {
        try
        {
            var yol = _shell.App.YedekAl();
            if (yol is null)
            {
                _shell.ShowToastError("Yedek servisi yapılandırılmamış.");
                return;
            }
            _shell.ShowToastSuccess($"Yedek alındı: {Path.GetFileName(yol)}");
            Yenile();
        }
        catch (Exception ex)
        {
            _shell.ShowToastError(ex.Message);
        }
    }

    private void VerileriSifirla()
    {
        var r1 = MessageBox.Show(_shell,
            "Tüm başvurular, personel, lojman ve puan kayıtları silinecek.\n\n" +
            "İşlemden önce otomatik yedek alınır.\nDevam etmek istiyor musunuz?",
            "Verileri sıfırla",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);
        if (r1 != DialogResult.Yes) return;

        var r2 = MessageBox.Show(_shell,
            "Son onay: Bu işlem geri alınamaz (yalnız yedekten dönülebilir).\n\n" +
            "Verileri gerçekten sıfırla?",
            "Son onay",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Stop,
            MessageBoxDefaultButton.Button2);
        if (r2 != DialogResult.Yes) return;

        try
        {
            _shell.App.VerileriSifirla(onceYedekAl: true);
            _shell.ShowToastSuccess("Veriler sıfırlandı. Yeni kurulum gibi boş başladı.");
            Yenile();
            _shell.Navigate("basvurular");
        }
        catch (Exception ex)
        {
            HataGunlugu.Yaz(ex, "VerileriSifirla");
            _shell.ShowToastError(ex.Message);
        }
    }

    private void GeriYukle()
    {
        if (_shell.App.Yedek is null) return;
        if (_yedekler.CurrentRow?.Cells["Dosya"].Value is not string ad) return;
        var tam = _shell.App.Yedek.YedekleriListele().FirstOrDefault(f => Path.GetFileName(f) == ad);
        if (tam is null) return;
        var r = MessageBox.Show(_shell,
            "Mevcut veri yedekle üzerine yazılacak. Devam?",
            "Geri yükle", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (r != DialogResult.Yes) return;
        try
        {
            _shell.App.Yedek.GeriYukle(tam);
            _shell.App.Ac();
            _shell.ShowToastSuccess("Yedek geri yüklendi.");
            Yenile();
        }
        catch (Exception ex)
        {
            HataGunlugu.Yaz(ex, "GeriYukle");
            _shell.ShowToastError(ex.Message);
        }
    }

    private void KatsayiEkle()
    {
        using var dlg = new Form
        {
            Text = "Katsayı Ekle",
            ClientSize = new Size(480, 480),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = AppTheme.Content,
            Padding = new Padding(16),
        };
        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
        };
        var tarihRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        var fBas = FormField.Date("Geçerlilik başlangıç", out var bas, 200);
        bas.Checked = true;
        var fBit = FormField.Date("Geçerlilik bitiş (opsiyonel)", out var bit, 220);
        tarihRow.Controls.Add(fBas);
        tarihRow.Controls.Add(fBit);
        var fDeg = FormField.TextInput("Değer", out var deger, 160);
        var fDay = FormField.TextInput("Kaynak / Dayanak (zorunlu)", out var dayanak, 400);
        var ok = new PrimaryButton { Text = "Kaydet", Margin = new Padding(0, 12, 0, 0) };
        stack.Controls.Add(tarihRow);
        stack.Controls.Add(fDeg);
        stack.Controls.Add(fDay);
        stack.Controls.Add(ok);
        dlg.Controls.Add(stack);
        ok.Click += (_, _) =>
        {
            var d = UiHelpers.ParseDec(deger.Text);
            if (d is null || string.IsNullOrWhiteSpace(dayanak.Text) || !bas.Checked)
            {
                MessageBox.Show(dlg, "Başlangıç tarihi, değer ve dayanak zorunlu.", "Eksik",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                _shell.App.Basvurular.KatsayiEkle(
                    DateOnly.FromDateTime(bas.Value.Date),
                    UiHelpers.ToDateOnly(bit),
                    d.Value,
                    dayanak.Text.Trim());
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (IslemHatasi ex)
            {
                MessageBox.Show(dlg, ex.Message, "İşlem", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        if (dlg.ShowDialog(_shell) == DialogResult.OK)
        {
            Yenile();
            _shell.ShowToastSuccess("Katsayı eklendi.");
        }
    }

    private void OnerilenPolitikalariDogrula()
    {
        using var dlg = new Form
        {
            Text = "Önerilen politikalar",
            ClientSize = new Size(460, 280),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = AppTheme.Content,
            Padding = new Padding(16),
        };
        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
        };
        var bilgi = new Label
        {
            Text = "Tüm politikalar önerilen yöntemlerle doğrulanır (AY12_GUN360, 2 hane vb.).",
            AutoSize = true,
            MaximumSize = new Size(400, 0),
            Font = AppTheme.FontBody,
            ForeColor = AppTheme.Text,
            Margin = new Padding(0, 0, 0, 12),
        };
        var fD = FormField.TextInput("Dayanak (zorunlu)", out var dayanak, 400);
        dayanak.Text = "Liste karşılaştırması / işlem kolaylığı";
        var ok = new PrimaryButton { Text = "Doğrula", Margin = new Padding(0, 12, 0, 0) };
        stack.Controls.Add(bilgi);
        stack.Controls.Add(fD);
        stack.Controls.Add(ok);
        dlg.Controls.Add(stack);
        ok.Click += (_, _) =>
        {
            try
            {
                var n = _shell.App.Politikalar.OnerilenleriDogrula(dayanak.Text.Trim(), Environment.UserName);
                dlg.Tag = n;
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (IslemHatasi ex)
            {
                MessageBox.Show(dlg, ex.Message, "İşlem", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        if (dlg.ShowDialog(_shell) != DialogResult.OK) return;
        Yenile();
        var n = dlg.Tag is int x ? x : 0;
        _shell.ShowToastSuccess(n == 0
            ? "Politikalar zaten önerilenlerle doğrulanmış."
            : $"{n} politika önerilen yöntemle doğrulandı.");
    }

    private void PolitikaDogrula()
    {
        if (_politikalar.CurrentRow?.Cells["Kod"].Value is not string kod) return;
        var p = _shell.App.Politikalar.Getir(kod);
        if (p is null) return;
        var secenekler = p.Secenekler.Split('|', StringSplitOptions.RemoveEmptyEntries);

        using var dlg = new Form
        {
            Text = $"Politika: {kod}",
            ClientSize = new Size(460, 360),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = AppTheme.Content,
            Padding = new Padding(16),
        };
        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
        };
        var fY = FormField.Combo("Yöntem", out var yontem, 360);
        yontem.Items.AddRange(secenekler.Cast<object>().ToArray());
        if (yontem.Items.Count > 0) yontem.SelectedIndex = 0;
        var fD = FormField.TextInput("Dayanak (zorunlu)", out var dayanak, 400);
        var ok = new PrimaryButton { Text = "Doğrula", Margin = new Padding(0, 12, 0, 0) };
        stack.Controls.Add(fY);
        stack.Controls.Add(fD);
        stack.Controls.Add(ok);
        dlg.Controls.Add(stack);
        ok.Click += (_, _) =>
        {
            try
            {
                _shell.App.Politikalar.Dogrula(kod, yontem.SelectedItem?.ToString() ?? "", dayanak.Text.Trim(), Environment.UserName);
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (IslemHatasi ex)
            {
                MessageBox.Show(dlg, ex.Message, "İşlem", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        if (dlg.ShowDialog(_shell) == DialogResult.OK)
        {
            Yenile();
            _shell.ShowToastSuccess("Politika doğrulandı.");
        }
    }
}
