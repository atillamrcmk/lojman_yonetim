using Lojman.Application.Scoring;
using Lojman.Application.Services;
using Lojman.Desktop.Controls;
using Lojman.Desktop.Shell;
using Lojman.Desktop.Theme;
using Lojman.Desktop.Ui;
using Lojman.Domain;
using Lojman.Domain.Models;

namespace Lojman.Desktop.Pages;

public sealed class BeyannamePage : UserControl
{
    private readonly AppShell _shell;
    private readonly UygulamaServisi _app;
    private readonly string _basvuruId;
    private Basvuru _basvuru = null!;
    private BeklemeSureci? _surec;
    private bool _dirty;
    private bool _loading;

    private readonly StatusBadge _badge = new();
    private readonly Label _titleLabel = new();
    private readonly SectionNav _nav = new();
    private readonly Panel _sectionHost = new() { Dock = DockStyle.Fill, BackColor = AppTheme.PageBg, AutoScroll = true };
    private readonly FlowLayoutPanel _sectionStack = new()
    {
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        BackColor = AppTheme.PageBg,
        Padding = new Padding(0, 0, 8, 24),
        Margin = new Padding(0),
    };
    private readonly Dictionary<string, Panel> _sections = new();
    private readonly ValidationSummary _validation = new();
    private readonly Label _loadingHint = new()
    {
        Text = "Form yükleniyor…",
        Font = AppTheme.FontBody,
        ForeColor = AppTheme.SecondaryText,
        AutoSize = true,
        Margin = new Padding(8, 12, 8, 8),
    };
    private bool _scrollingNav;
    private bool _uiReady;
    private bool _buildStarted;
    private PrimaryButton _btnKaydet = null!;
    private PrimaryButton _btnHesapla = null!;

    // Personel
    private TextBox _m01 = null!, _m02 = null!, _m03 = null!, _m04 = null!;
    private TextBox _cep = null!, _isTel = null!, _ev = null!, _tel = null!;
    private DateTimePicker _beyanTarih = null!, _esasTarih = null!;

    // Süreler
    private NumericUpDown _m05y = null!, _m05a = null!, _m05g = null!;
    private NumericUpDown _m06y = null!, _m06a = null!, _m06g = null!;
    private NumericUpDown _m07y = null!, _m07a = null!, _m07g = null!;
    private DateTimePicker _beklemeBas = null!;
    private TextBox _beklemeDayanak = null!;

    // Aile
    private ComboBox _m08 = null!, _m11 = null!, _m12 = null!, _m13 = null!;
    private NumericUpDown _m14 = null!, _m15 = null!;
    private ComboBox _m16 = null!, _m17 = null!, _m18g = null!, _m18s = null!;
    private NumericUpDown _m16oran = null!, _m17sayi = null!;
    private ComboBox _m19es = null!, _m19cocuk = null!, _m19anne = null!, _m19baba = null!, _m19kardes = null!;
    private StyledDataGridView _aileGrid = null!;

    // Gelir / konut
    private ComboBox _m09 = null!, _m10 = null!;
    private NumericUpDown _m09adet = null!, _m10adet = null!;
    private TextBox _m20 = null!;
    private bool _m20EsikUstu;
    private SecondaryButton? _btnEsikUstu;

    // Tercih / tasdik
    private ComboBox _m22 = null!;
    private TextBox _beyanSahibi = null!, _tasdik = null!;
    private StyledDataGridView _tercihGrid = null!;

    // Belgeler / kontrol
    private StyledDataGridView _belgeGrid = null!, _kontrolGrid = null!;

    // Puan
    private StyledDataGridView _puanGrid = null!;
    private Label _puanOzet = null!;

    public bool IsDirty => _dirty;

    public BeyannamePage(AppShell shell, string basvuruId)
    {
        _shell = shell;
        _app = shell.App;
        _basvuruId = basvuruId;
        Dock = DockStyle.Fill;
        BackColor = AppTheme.PageBg;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        typeof(Panel).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(_sectionHost, true);

        var top = new Panel
        {
            Dock = DockStyle.Top,
            Height = 118,
            BackColor = AppTheme.Content,
            Padding = new Padding(AppTheme.PagePadding, 12, AppTheme.PagePadding, 8),
        };
        _titleLabel.Font = AppTheme.FontTitle;
        _titleLabel.ForeColor = AppTheme.Text;
        _titleLabel.AutoSize = true;
        _titleLabel.Location = new Point(AppTheme.PagePadding, 8);
        _badge.Location = new Point(AppTheme.PagePadding, 48);
        var ipucu = new Label
        {
            Text = "★ Zorunlu = puanı etkiler. Diğer alanlar boşsa “Hayır / 0” kabul edilir. Kaydet ve Hesapla kontrolleri de işaretler.",
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.SecondaryText,
            AutoSize = false,
            Location = new Point(AppTheme.PagePadding, 82),
            Size = new Size(920, 28),
        };
        top.Controls.Add(_titleLabel);
        top.Controls.Add(_badge);
        top.Controls.Add(ipucu);

        var bottom = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 64,
            BackColor = AppTheme.Content,
            Padding = new Padding(AppTheme.PagePadding, 12, AppTheme.PagePadding, 12),
        };
        var btnKaydet = new PrimaryButton { Text = "Kaydet", Enabled = false };
        btnKaydet.Click += (_, _) => Kaydet(false);
        var btnHesapla = new PrimaryButton { Text = "Kaydet ve Hesapla", Enabled = false };
        btnHesapla.Click += (_, _) => Kaydet(true);
        var btnGeri = new SecondaryButton { Text = "Geri" };
        btnGeri.Click += (_, _) => _shell.Navigate("basvurular");
        _btnKaydet = btnKaydet;
        _btnHesapla = btnHesapla;
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
        };
        foreach (var b in new Control[] { btnKaydet, btnHesapla, btnGeri })
        {
            b.Margin = new Padding(0, 0, 10, 0);
            flow.Controls.Add(b);
        }
        bottom.Controls.Add(flow);
        bottom.Paint += (_, e) =>
        {
            using var pen = new Pen(AppTheme.Border);
            e.Graphics.DrawLine(pen, 0, 0, bottom.Width, 0);
        };

        _nav.SetSections(new (string, string)[]
        {
            ("personel", "1. Kimlik ve tarihler"),
            ("hizmet", "2. Hizmet / sıra bekleme ★"),
            ("aile", "3. Aile / engel / gazi ★"),
            ("gelir", "4. Gelir ve konut ★"),
            ("tercih", "5. Tercih (opsiyonel)"),
            ("belge", "6. Belge (opsiyonel)"),
            ("puan", "7. Puan sonucu"),
        });
        _nav.SectionChanged += (_, key) =>
        {
            if (!_uiReady) return;
            ScrollToSection(key);
        };

        _sectionHost.Controls.Add(_sectionStack);
        _sectionHost.Resize += (_, _) =>
        {
            if (_uiReady || _sections.Count > 0)
                SyncStackWidth();
        };
        _sectionHost.Scroll += (_, _) => UpdateNavFromScroll();

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0) };
        var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 8) };
        content.Controls.Add(_sectionHost);
        content.Controls.Add(_validation);
        body.Controls.Add(content);
        body.Controls.Add(_nav);

        Controls.Add(body);
        Controls.Add(bottom);
        Controls.Add(top);

        // Başlık anında; ağır kontroller ilk paint sonrası kademeli
        LoadHeader();
        HandleCreated += (_, _) => BeginBuildUi();
        VisibleChanged += (_, _) =>
        {
            if (Visible && IsHandleCreated)
                BeginBuildUi();
        };
    }

    private void LoadHeader()
    {
        try
        {
            _basvuru = _app.Basvurular.BasvuruGetir(_basvuruId);
            _surec = _app.Store.Depo.BeklemeSurecleri.FirstOrDefault(s => s.BeklemeSureciId == _basvuru.BeklemeSureciId);
            _titleLabel.Text = $"{_basvuru.DegerlendirmeYili} Beyannamesi — {_basvuru.M01_AdSoyad}";
            _badge.SetKind(StatusBadge.FromBasvuruDurum(_basvuru.Durum.ToString()), UiHelpers.DurumMetni(_basvuru.Durum));
        }
        catch (Exception ex)
        {
            HataGunlugu.Yaz(ex, "BeyannameHeader");
            _titleLabel.Text = "Beyanname";
        }
    }

    private void BeginBuildUi()
    {
        if (_buildStarted || IsDisposed) return;
        _buildStarted = true;
        _sectionStack.Controls.Add(_loadingHint);
        // İlk paint’e izin ver, sonra bölümleri ekle
        BeginInvoke(BuildUiDeferred);
    }

    private void BuildUiDeferred()
    {
        if (IsDisposed) return;

        var steps = new (string Key, Func<Panel> Build)[]
        {
            ("personel", BuildPersonel),
            ("hizmet", BuildHizmet),
            ("aile", BuildAile),
            ("gelir", BuildGelir),
            ("tercih", BuildTercih),
            ("belge", BuildBelge),
            ("puan", BuildPuan),
        };

        void AddStep(int i)
        {
            if (IsDisposed) return;
            if (i >= steps.Length)
            {
                _sectionStack.Controls.Remove(_loadingHint);
                _loadingHint.Dispose();
                SyncStackWidth();
                LoadData();
                _uiReady = true;
                _btnKaydet.Enabled = true;
                _btnHesapla.Enabled = true;
                _nav.SelectKey("personel");
                return;
            }

            var (key, build) = steps[i];
            _sectionStack.SuspendLayout();
            try
            {
                var panel = build();
                _sections[key] = panel;
                panel.Visible = true;
                _sectionStack.Controls.Add(panel);
                var w = Math.Max(320, _sectionHost.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 12);
                if (_sectionStack.Width != w) _sectionStack.Width = w;
                FormLayout.ApplySectionWidth(panel, w);
                if (i == 0)
                    _sectionStack.Controls.SetChildIndex(_loadingHint, _sectionStack.Controls.Count - 1);
            }
            finally
            {
                _sectionStack.ResumeLayout(true);
            }

            // Her bölümden sonra mesaj döngüsüne dön → donma yok
            BeginInvoke(() => AddStep(i + 1));
        }

        AddStep(0);
    }

    private void SyncStackWidth()
    {
        if (!_sectionHost.IsHandleCreated || _sectionHost.ClientSize.Width <= 0) return;
        var w = Math.Max(320, _sectionHost.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 12);
        _sectionStack.SuspendLayout();
        try
        {
            if (_sectionStack.Width != w)
                _sectionStack.Width = w;
            foreach (var panel in _sections.Values)
                FormLayout.ApplySectionWidth(panel, w);
        }
        finally
        {
            _sectionStack.ResumeLayout(true);
        }
    }

    private void ScrollToSection(string key)
    {
        if (!_sections.TryGetValue(key, out var panel)) return;
        _scrollingNav = true;
        try
        {
            var y = Math.Max(0, panel.Top + _sectionStack.Top - 8);
            _sectionHost.AutoScrollPosition = new Point(0, y);
        }
        finally
        {
            _scrollingNav = false;
        }
    }

    private void UpdateNavFromScroll()
    {
        if (_scrollingNav || _sections.Count == 0) return;
        var viewTop = -_sectionHost.AutoScrollPosition.Y + 24;
        string? best = null;
        var bestDist = int.MaxValue;
        foreach (var (key, panel) in _sections)
        {
            var top = panel.Top + _sectionStack.Top;
            var dist = Math.Abs(top - viewTop);
            if (top <= viewTop + 80 && dist < bestDist)
            {
                bestDist = dist;
                best = key;
            }
        }
        best ??= _sections.Keys.First();
        if (!string.Equals(_nav.SelectedKey, best, StringComparison.Ordinal))
            _nav.SelectKey(best);
    }

    private Panel BuildPersonel()
    {
        var p = FormLayout.CreateSection("Personel Bilgileri", out var stack);
        var r1 = FormLayout.FieldRow();
        r1.Controls.Add(FormField.TextInput("1. Ad Soyad", out _m01, 300));
        r1.Controls.Add(FormField.TextInput("2. Sicil No", out _m02, 300));
        stack.Controls.Add(r1);
        var r1b = FormLayout.FieldRow();
        r1b.Controls.Add(FormField.TextInput("3. Görev Unvanı", out _m03, 300));
        r1b.Controls.Add(FormField.TextInput("4. Görev Yeri", out _m04, 300));
        stack.Controls.Add(r1b);

        var r2 = FormLayout.FieldRow();
        r2.Controls.Add(FormField.TextInput("Cep Telefonu", out _cep, 200));
        r2.Controls.Add(FormField.TextInput("İş Telefonu", out _isTel, 200));
        r2.Controls.Add(FormField.TextInput("Telefon", out _tel, 200));
        stack.Controls.Add(r2);

        var r3 = FormLayout.FieldRow();
        var fEv = FormField.TextInput("Ev Adresi", out _ev, 640);
        r3.Controls.Add(fEv);
        stack.Controls.Add(r3);

        var r4 = FormLayout.FieldRow();
        var fBeyan = FormField.Date("★ Bu yıl formu verdiği gün", out _beyanTarih, 260);
        fBeyan.ShowHelp = true;
        fBeyan.KosulYardimiIstendi += (_, _) => UiHelpers.ShowHelp(FindForm()!, "Beyanname tarihi",
            "Bu yıl beyannameyi verdiği / imzaladığı gün. Her yıl yenilenir.");
        var fEsas = FormField.Date("★ Puanın kesildiği gün (cetvel tarihi)", out _esasTarih, 280);
        fEsas.ShowHelp = true;
        fEsas.KosulYardimiIstendi += (_, _) => UiHelpers.ShowHelp(FindForm()!, "Hesaba esas tarih",
            "Kurumun puan cetvelini kestiği gün (ör. nisan).\n" +
            "Bekleme puanı: sıraya ilk girdiği günden BU güne kadar.");
        r4.Controls.Add(fBeyan);
        r4.Controls.Add(fEsas);
        stack.Controls.Add(r4);
        stack.Controls.Add(FormLayout.EmptyHint(
            "Sıraya ilk girdiği tarih → sonraki bölümde. Geçen yıl girmişse “Yeni Yıl İçin Yenile” kullanın."));

        WireDirty(_m01, _m02, _m03, _m04, _cep, _isTel, _tel, _ev);
        _beyanTarih.ValueChanged += MarkDirty;
        _esasTarih.ValueChanged += (s, e) =>
        {
            if (_loading) return;
            MarkDirty(s, e);
            SyncBeklemeSuresiUi();
        };
        return p;
    }

    private Panel BuildHizmet()
    {
        var p = FormLayout.CreateSection("Hizmet ve Bekleme", out var stack);

        var r1 = FormLayout.FieldRow();
        r1.Controls.Add(SureField("★ 5. Kamu hizmet süresi (puan +5/yıl)", out _m05y, out _m05a, out _m05g));
        stack.Controls.Add(r1);

        var r2 = FormLayout.FieldRow();
        r2.Controls.Add(SureField("★ 6. Önceki lojman kullanımı (puan −3/yıl; yoksa 0)", out _m06y, out _m06a, out _m06g));
        stack.Controls.Add(r2);

        var r3 = FormLayout.FieldRow();
        var fM07 = SureField(
            "7. Bekleme süresi (otomatik: sıra → kesim tarihi)",
            out _m07y, out _m07a, out _m07g,
            yardim:
            "Puan bu kutuya yazdığınızdan değil, “sıraya ilk girdiği gün” ile “puanın kesildiği gün” arasındaki süreden hesaplanır.\n" +
            "İki tarih doluysa süre otomatik yazılır ve kilitlenir. Elle yazılan eski değer ezilir.");
        r3.Controls.Add(fM07);
        stack.Controls.Add(r3);
        stack.Controls.Add(FormLayout.EmptyHint(
            "Bekleme puanı için yukarıdaki Yıl/Ay/Gün’ü doldurmayın — Kimlik’teki kesim tarihi + aşağıdaki sıra tarihi yeter."));

        var r4 = FormLayout.FieldRow();
        var fBas = FormField.Date("★ Sıraya ilk girdiği gün", out _beklemeBas, 260);
        fBas.ShowHelp = true;
        fBas.KosulYardimiIstendi += (_, _) => UiHelpers.ShowHelp(FindForm()!, "Sıraya giriş",
            "Lojman sırasına ilk girdiği tarih. Bir kez yazılır; yıllık yenilemede değişmez.\n" +
            "Bekleme puanı buradan puanın kesildiği güne kadar artar.");
        r4.Controls.Add(fBas);
        r4.Controls.Add(FormField.TextInput("Dayanak (opsiyonel)", out _beklemeDayanak, 280));
        stack.Controls.Add(r4);

        WireDirtyNums(_m05y, _m05a, _m05g, _m06y, _m06a, _m06g);
        _beklemeBas.ValueChanged += (s, e) =>
        {
            if (_loading) return;
            MarkDirty(s, e);
            SyncBeklemeSuresiUi();
        };
        _beklemeDayanak.TextChanged += MarkDirty;
        return p;
    }

    private Panel BuildAile()
    {
        var p = FormLayout.CreateSection("Aile ve Özel Durumlar", out var stack);

        // Alt grup kutusu yok — doğrudan satırlar (kesilme / üst üste binme olmasın)
        stack.Controls.Add(FormLayout.SectionHeading("Aile Bilgileri"));
        var a1 = FormLayout.FieldRow();
        a1.Controls.Add(FormField.Combo("★ 8. Medeni hal (eş = +6 puan)", out _m08, 300));
        UiHelpers.FillMedeniHal(_m08);
        a1.Controls.Add(FormField.Numeric("★ 14. Çocuk sayısı (her çocuk +3, en çok 2)", out _m14, 300, 20));
        stack.Controls.Add(a1);
        var a2 = FormLayout.FieldRow();
        a2.Controls.Add(FormField.Numeric("★ 15. Diğer aile ferdi (her biri +1)", out _m15, 300, 20));
        a2.Controls.Add(EhField("13. Eş çalışıyor mu? (bilgi — puan değil)", out _m13, width: 300));
        stack.Controls.Add(a2);

        stack.Controls.Add(FormLayout.SectionHeading("Engellilik ★ (varsa +40)"));
        var b1 = FormLayout.FieldRow();
        b1.Controls.Add(EhField("★ 16. Personel engelli mi? (≥%40 = +40)", out _m16, help: true, width: 300));
        b1.Controls.Add(FormField.Numeric("Engel oranı %", out _m16oran, 140, 100));
        stack.Controls.Add(b1);
        var b2 = FormLayout.FieldRow();
        b2.Controls.Add(EhField("★ 17. Engelli aile ferdi var mı?", out _m17, help: true, width: 300));
        b2.Controls.Add(FormField.Numeric("Engelli aile ferdi sayısı", out _m17sayi, 180, 20));
        stack.Controls.Add(b2);

        stack.Controls.Add(FormLayout.SectionHeading("Gazi / şehit yakını ★ (varsa +40)"));
        var c1 = FormLayout.FieldRow();
        c1.Controls.Add(EhField("★ 18. Gaziyim", out _m18g, help: true, width: 220));
        c1.Controls.Add(EhField("★ 18. Şehit yakınıyım", out _m18s, help: true, width: 220));
        stack.Controls.Add(c1);
        var c2 = FormLayout.FieldRow();
        c2.Controls.Add(EhField("19. Eş", out _m19es, width: 140));
        c2.Controls.Add(EhField("19. Çocuk", out _m19cocuk, width: 140));
        c2.Controls.Add(EhField("19. Anne", out _m19anne, width: 140));
        c2.Controls.Add(EhField("19. Baba", out _m19baba, width: 140));
        c2.Controls.Add(EhField("19. Kardeş", out _m19kardes, width: 140));
        stack.Controls.Add(c2);

        stack.Controls.Add(FormLayout.SectionHeading("Diğer (puan değil — boşsa Hayır)"));
        var d1 = FormLayout.FieldRow();
        d1.Controls.Add(EhField("11. Disiplin cezası", out _m11, width: 280));
        d1.Controls.Add(EhField("12. Mahkûmiyet", out _m12, width: 280));
        stack.Controls.Add(d1);

        _aileGrid = new StyledDataGridView();
        _aileGrid.Columns.Add("Yakinlik", "Yakınlık");
        _aileGrid.Columns.Add("Ad", "Ad Soyad");
        _aileGrid.Columns.Add("Dogum", "Doğum");
        _aileGrid.Columns.Add("Durum", "Doğrulama");
        var aileBtn = new SecondaryButton { Text = "Aile Ferdi Ekle", MinimumSize = new Size(140, 34) };
        aileBtn.Click += (_, _) => AileFerdiEkle();
        stack.Controls.Add(FormLayout.TableBlock("21. Aile Fertleri", _aileGrid, aileBtn, gridHeight: 140));
        stack.Controls.Add(FormLayout.EmptyHint("Kayıt yoksa buraya aile fertlerini ekleyin. Boş tablo puanı sıfırlamaz."));

        _m08.SelectedIndexChanged += MarkDirty;
        foreach (var c in new[] { _m11, _m12, _m13, _m16, _m17, _m18g, _m18s, _m19es, _m19cocuk, _m19anne, _m19baba, _m19kardes })
            c.SelectedIndexChanged += MarkDirty;
        WireDirtyNums(_m14, _m15, _m16oran, _m17sayi);
        return p;
    }

    private Panel BuildGelir()
    {
        var p = FormLayout.CreateSection("Gelir ve Konut Bilgileri", out var stack);

        var r1 = FormLayout.FieldRow();
        r1.Controls.Add(EhField("★ 9. Belediye içinde konut var mı? (her biri −15)", out _m09, help: true, width: 340));
        r1.Controls.Add(FormField.Numeric("Adet", out _m09adet, 100, 20));
        stack.Controls.Add(r1);

        var r2 = FormLayout.FieldRow();
        r2.Controls.Add(EhField("★ 10. Başka yerde konut var mı? (her biri −10)", out _m10, help: true, width: 320));
        r2.Controls.Add(FormField.Numeric("Adet", out _m10adet, 100, 20));
        stack.Controls.Add(r2);

        var r3 = FormLayout.FieldRow();
        var fGelir = FormField.TextInput("★ 20. Yıllık gelir TL (eşik üstü −1)", out _m20, 280);
        fGelir.ShowHelp = true;
        fGelir.KosulYardimiIstendi += (_, _) => UiHelpers.ShowHelp(FindForm()!, "Gelir",
            "Yıllık gelir. Eşik: 15.000 × memur maaş katsayısı (Ayarlar).\n" +
            "Eşik üstüyse alttaki düğmeye basın; cetvel (g) puanına −1 işlenir.");
        r3.Controls.Add(fGelir);
        stack.Controls.Add(r3);
        _btnEsikUstu = new SecondaryButton
        {
            Text = "Eşik üstü (−1 puan işle)",
            AutoSize = true,
            MinimumSize = new Size(220, 36),
            Margin = new Padding(0, 2, 0, 8),
        };
        _btnEsikUstu.Click += (_, _) =>
        {
            _m20EsikUstu = !_m20EsikUstu;
            EsikButonunuGuncelle();
            MarkDirty(null, EventArgs.Empty);
            Kaydet(true);
        };
        stack.Controls.Add(_btnEsikUstu);
        stack.Controls.Add(FormLayout.EmptyHint(
            "Eşik üstündeyse düğmeye basın; −1 puana işlenir ve hesap yenilenir. Tekrar basınca işaret kalkar."));

        _m09.SelectedIndexChanged += MarkDirty;
        _m10.SelectedIndexChanged += MarkDirty;
        WireDirtyNums(_m09adet, _m10adet);
        _m20.TextChanged += MarkDirty;
        return p;
    }

    private Panel BuildTercih()
    {
        var p = FormLayout.CreateSection("Tercihler, Beyan ve Tasdik", out var stack);

        _tercihGrid = new StyledDataGridView();
        _tercihGrid.Columns.Add("Sira", "Sıra");
        _tercihGrid.Columns.Add("Semt", "Semt");
        _tercihGrid.Columns.Add("Alan", "Brüt m²");
        _tercihGrid.Columns.Add("Oda", "Oda");
        var btn = new SecondaryButton { Text = "Tercih Ekle", MinimumSize = new Size(120, 34) };
        btn.Click += (_, _) => TercihEkle();
        stack.Controls.Add(FormLayout.TableBlock("22. Konut tercihleri", _tercihGrid, btn, gridHeight: 130));

        var r1 = FormLayout.FieldRow();
        r1.Controls.Add(EhField("22. Bodrum kat ister", out _m22, width: 180));
        r1.Controls.Add(FormField.TextInput("Beyan sahibi", out _beyanSahibi, 240));
        r1.Controls.Add(FormField.TextInput("Tasdik eden amir", out _tasdik, 240));
        stack.Controls.Add(r1);

        _m22.SelectedIndexChanged += MarkDirty;
        _beyanSahibi.TextChanged += MarkDirty;
        _tasdik.TextChanged += MarkDirty;
        return p;
    }

    private Panel BuildBelge()
    {
        var p = FormLayout.CreateSection("Belgeler ve Kontrol", out var stack);

        _belgeGrid = new StyledDataGridView();
        _belgeGrid.Columns.Add("Tur", "Belge Türü");
        _belgeGrid.Columns.Add("Tarih", "Tarih/Sayı");
        _belgeGrid.Columns.Add("Durum", "Doğrulama");
        var btnBelge = new SecondaryButton { Text = "Belge Ekle", MinimumSize = new Size(120, 34) };
        btnBelge.Click += (_, _) => BelgeEkle();
        stack.Controls.Add(FormLayout.TableBlock("Belgeler", _belgeGrid, btnBelge, gridHeight: 130));

        _kontrolGrid = new StyledDataGridView();
        _kontrolGrid.Columns.Add("Bolum", "Bölüm");
        _kontrolGrid.Columns.Add("Durum", "Durum");
        var btnKontrol = new SecondaryButton { Text = "Tüm Kontrolleri İşaretle", MinimumSize = new Size(180, 34) };
        btnKontrol.Click += (_, _) =>
        {
            try
            {
                UseWaitCursor = true;
                _app.BeginUpdate();
                try
                {
                    KaydetAlanlar();
                    _app.Basvurular.TumKontrolleriIsaretle(_basvuruId);
                }
                finally
                {
                    _app.EndUpdate();
                    UseWaitCursor = false;
                }
                _dirty = false;
                LoadData();
                _shell.ShowToastSuccess("Kontroller işaretlendi.");
            }
            catch (Exception ex)
            {
                UseWaitCursor = false;
                _shell.ShowToastError(ex.Message);
            }
        };
        stack.Controls.Add(FormLayout.TableBlock("Kontrol listesi", _kontrolGrid, btnKontrol, gridHeight: 200));
        return p;
    }

    private Panel BuildPuan()
    {
        var p = FormLayout.CreateSection("Puan Dökümü", out var stack);
        _puanOzet = new Label
        {
            AutoSize = true,
            Font = AppTheme.FontBody,
            ForeColor = AppTheme.Text,
            Text = "Henüz hesaplanmadı.",
            Margin = new Padding(0, 0, 0, 8),
            MaximumSize = new Size(800, 0),
        };
        stack.Controls.Add(_puanOzet);

        var btn = new SecondaryButton { Text = "Ayrıntılı Puan Dökümü", MinimumSize = new Size(180, 36), Margin = new Padding(0, 0, 0, 8) };
        btn.Click += (_, _) =>
        {
            using var dlg = new PuanDokumuDialog(_shell, _basvuruId);
            dlg.ShowDialog(FindForm());
        };
        stack.Controls.Add(btn);

        _puanGrid = new StyledDataGridView();
        _puanGrid.Columns.Add("Bent", "Kalem");
        _puanGrid.Columns.Add("Aciklama", "Açıklama");
        _puanGrid.Columns.Add("Girdi", "Kullanılan bilgi");
        _puanGrid.Columns.Add("Puan", "Puan");
        _puanGrid.Columns.Add("Durum", "Durum");
        _puanGrid.Columns.Add("Not", "Not");
        stack.Controls.Add(FormLayout.TableBlock("Puan kalemleri", _puanGrid, gridHeight: 280));
        return p;
    }

    private void ShowSection(string key) => ScrollToSection(key);

    private void LoadData()
    {
        _loading = true;
        _basvuru = _app.Basvurular.BasvuruGetir(_basvuruId);
        _surec = _app.Store.Depo.BeklemeSurecleri.FirstOrDefault(s => s.BeklemeSureciId == _basvuru.BeklemeSureciId);

        _titleLabel.Text = $"{_basvuru.DegerlendirmeYili} Beyannamesi — {_basvuru.M01_AdSoyad}";
        _badge.SetKind(StatusBadge.FromBasvuruDurum(_basvuru.Durum.ToString()), UiHelpers.DurumMetni(_basvuru.Durum));

        _m01.Text = _basvuru.M01_AdSoyad ?? "";
        _m02.Text = _basvuru.M02_SicilNo ?? "";
        _m03.Text = _basvuru.M03_GorevUnvani ?? "";
        _m04.Text = _basvuru.M04_GorevYeri ?? "";
        _cep.Text = _basvuru.CepTelefonu ?? "";
        _isTel.Text = _basvuru.IsTelefonu ?? "";
        _tel.Text = _basvuru.Telefon ?? "";
        _ev.Text = _basvuru.EvAdresi ?? "";
        UiHelpers.SetDate(_beyanTarih, _basvuru.BeyannameTarihi);
        UiHelpers.SetDate(_esasTarih, _basvuru.HesabaEsasTarih);

        SetSure(_m05y, _m05a, _m05g, _basvuru.M05_Yil, _basvuru.M05_Ay, _basvuru.M05_Gun);
        SetSure(_m06y, _m06a, _m06g, _basvuru.M06_Yil, _basvuru.M06_Ay, _basvuru.M06_Gun);
        UiHelpers.SetDate(_beklemeBas, _surec?.BeklemeBaslangicTarihi ?? _surec?.IlkBasvuruTarihi);
        _beklemeDayanak.Text = _surec?.BaslangicDayanagi ?? "";
        // M07: tarihler varsa onlardan; yoksa kayıtlı beyan
        SyncBeklemeSuresiUi();
        if (!_beklemeBas.Checked || !_esasTarih.Checked)
            SetSure(_m07y, _m07a, _m07g, _basvuru.M07_Yil, _basvuru.M07_Ay, _basvuru.M07_Gun);

        UiHelpers.SetMedeniHal(_m08, _basvuru.M08_MedeniHal);
        _m14.Value = _basvuru.M14_CocukSayisi ?? 0;
        _m15.Value = _basvuru.M15_AileFerdiSayisi ?? 0;
        UiHelpers.SetEvetHayir(_m11, _basvuru.M11_DisiplinCezasi ?? EvetHayir.Hayir);
        UiHelpers.SetEvetHayir(_m12, _basvuru.M12_Mahkumiyet ?? EvetHayir.Hayir);
        UiHelpers.SetEvetHayir(_m13, _basvuru.M13_EsKapsamdaCalisiyor ?? EvetHayir.Hayir);
        UiHelpers.SetEvetHayir(_m16, _basvuru.M16_Engelli ?? EvetHayir.Hayir);
        _m16oran.Value = _basvuru.M16_EngelOrani ?? 0;
        UiHelpers.SetEvetHayir(_m17, _basvuru.M17_Var ?? EvetHayir.Hayir);
        _m17sayi.Value = _basvuru.M17_Sayi ?? 0;
        UiHelpers.SetEvetHayir(_m18g, _basvuru.M18_Gazi ?? EvetHayir.Hayir);
        UiHelpers.SetEvetHayir(_m18s, _basvuru.M18_SehitYakini ?? EvetHayir.Hayir);
        UiHelpers.SetEvetHayir(_m19es, _basvuru.M19_Es ?? EvetHayir.Hayir);
        UiHelpers.SetEvetHayir(_m19cocuk, _basvuru.M19_Cocuk ?? EvetHayir.Hayir);
        UiHelpers.SetEvetHayir(_m19anne, _basvuru.M19_Anne ?? EvetHayir.Hayir);
        UiHelpers.SetEvetHayir(_m19baba, _basvuru.M19_Baba ?? EvetHayir.Hayir);
        UiHelpers.SetEvetHayir(_m19kardes, _basvuru.M19_Kardes ?? EvetHayir.Hayir);

        UiHelpers.SetEvetHayir(_m09, _basvuru.M09_Var ?? EvetHayir.Hayir);
        _m09adet.Value = _basvuru.M09_Adet ?? 0;
        UiHelpers.SetEvetHayir(_m10, _basvuru.M10_Var ?? EvetHayir.Hayir);
        _m10adet.Value = _basvuru.M10_Adet ?? 0;
        _m20.Text = _basvuru.M20_YillikGelir?.ToString("0.##") ?? "";
        _m20EsikUstu = _basvuru.M20_EsikUstu;
        EsikButonunuGuncelle();

        UiHelpers.SetEvetHayir(_m22, _basvuru.M22_BodrumIster ?? EvetHayir.Hayir);
        _beyanSahibi.Text = _basvuru.BeyanSahibi ?? "";
        _tasdik.Text = _basvuru.TasdikEdenAmir ?? "";

        YenileAile();
        YenileTercih();
        YenileBelgeKontrol();
        YenilePuanOzet();
        GuncelleHesaplaButonu();
        _dirty = false;
        _loading = false;
    }

    private void EsikButonunuGuncelle()
    {
        if (_btnEsikUstu is null) return;
        _btnEsikUstu.Text = _m20EsikUstu
            ? "Eşik üstü işaretli (−1 uygulandı, kaldırmak için bas)"
            : "Eşik üstü (−1 puan işle)";
    }

    private void GuncelleHesaplaButonu()
    {
        if (_btnHesapla is null) return;
        var hesapVar = _basvuru.Durum == BasvuruDurumu.Onaylandi
            || _app.Basvurular.SonHesaplama(_basvuruId) is not null;
        _btnHesapla.Text = hesapVar ? "Güncelle ve Yeniden Hesapla" : "Kaydet ve Hesapla";
    }

    private void KaydetAlanlar()
    {
        _app.Basvurular.BasvuruGuncelle(_basvuruId, b =>
        {
            b.M01_AdSoyad = _m01.Text.Trim();
            b.M02_SicilNo = _m02.Text.Trim();
            b.M03_GorevUnvani = NullIfEmpty(_m03.Text);
            b.M04_GorevYeri = NullIfEmpty(_m04.Text);
            b.CepTelefonu = NullIfEmpty(_cep.Text);
            b.IsTelefonu = NullIfEmpty(_isTel.Text);
            b.Telefon = NullIfEmpty(_tel.Text);
            b.EvAdresi = NullIfEmpty(_ev.Text);
            b.BeyannameTarihi = UiHelpers.ToDateOnly(_beyanTarih);
            b.HesabaEsasTarih = UiHelpers.ToDateOnly(_esasTarih);
            b.M05_Yil = (int)_m05y.Value; b.M05_Ay = (int)_m05a.Value; b.M05_Gun = (int)_m05g.Value;
            b.M06_Yil = (int)_m06y.Value; b.M06_Ay = (int)_m06a.Value; b.M06_Gun = (int)_m06g.Value;
            SyncBeklemeSuresiUi();
            b.M07_Yil = (int)_m07y.Value; b.M07_Ay = (int)_m07a.Value; b.M07_Gun = (int)_m07g.Value;
            b.M08_MedeniHal = UiHelpers.GetMedeniHal(_m08);
            b.M11_DisiplinCezasi = UiHelpers.GetEvetHayir(_m11);
            b.M12_Mahkumiyet = UiHelpers.GetEvetHayir(_m12);
            b.M13_EsKapsamdaCalisiyor = UiHelpers.GetEvetHayir(_m13);
            b.M14_CocukSayisi = (int)_m14.Value;
            b.M15_AileFerdiSayisi = (int)_m15.Value;
            b.M16_Engelli = UiHelpers.GetEvetHayir(_m16) ?? EvetHayir.Hayir;
            b.M16_EngelOrani = (int)_m16oran.Value;
            b.M17_Var = UiHelpers.GetEvetHayir(_m17) ?? EvetHayir.Hayir;
            b.M17_Sayi = (int)_m17sayi.Value;
            b.M18_Gazi = UiHelpers.GetEvetHayir(_m18g) ?? EvetHayir.Hayir;
            b.M18_SehitYakini = UiHelpers.GetEvetHayir(_m18s) ?? EvetHayir.Hayir;
            b.M19_Es = UiHelpers.GetEvetHayir(_m19es) ?? EvetHayir.Hayir;
            b.M19_Cocuk = UiHelpers.GetEvetHayir(_m19cocuk) ?? EvetHayir.Hayir;
            b.M19_Anne = UiHelpers.GetEvetHayir(_m19anne) ?? EvetHayir.Hayir;
            b.M19_Baba = UiHelpers.GetEvetHayir(_m19baba) ?? EvetHayir.Hayir;
            b.M19_Kardes = UiHelpers.GetEvetHayir(_m19kardes) ?? EvetHayir.Hayir;
            b.M09_Var = UiHelpers.GetEvetHayir(_m09) ?? EvetHayir.Hayir;
            b.M09_Adet = (int)_m09adet.Value;
            b.M10_Var = UiHelpers.GetEvetHayir(_m10) ?? EvetHayir.Hayir;
            b.M10_Adet = (int)_m10adet.Value;
            b.M20_YillikGelir = UiHelpers.ParseDec(_m20.Text);
            b.M20_EsikUstu = _m20EsikUstu;
            b.M22_BodrumIster = UiHelpers.GetEvetHayir(_m22);
            b.BeyanSahibi = NullIfEmpty(_beyanSahibi.Text);
            b.TasdikEdenAmir = NullIfEmpty(_tasdik.Text);
        });

        if (_surec is not null && _beklemeBas.Checked)
        {
            try
            {
                _app.Basvurular.BeklemeBaslangiciniBelirle(
                    _surec.BeklemeSureciId,
                    DateOnly.FromDateTime(_beklemeBas.Value.Date),
                    _beklemeDayanak.Text.Trim(),
                    "");
            }
            catch (IslemHatasi)
            {
                // İnceleme gerekli vb. — alanlar yine de basvuruda kaldı
            }
        }
    }

    private void Kaydet(bool hesapla)
    {
        if (!_uiReady)
        {
            _shell.ShowToastInfo("Form henüz yükleniyor…");
            return;
        }

        try
        {
            var eksikler = ZorunluEksikler();
            if (hesapla && eksikler.Count > 0)
            {
                _validation.SetItems(eksikler);
                _shell.ShowToastInfo("Puan için ★ zorunlu alanları doldurun.");
                return;
            }

            UseWaitCursor = true;
            _app.BeginUpdate();
            try
            {
                KaydetAlanlar();
                if (hesapla)
                    _app.Basvurular.TumKontrolleriIsaretle(_basvuruId);
                _dirty = false;
                if (hesapla)
                {
                    var (_, sonuc) = _app.Basvurular.Hesapla(_basvuruId, Environment.UserName);
                    if (sonuc.Toplam is { } toplam)
                    {
                        var ek = sonuc.Durum == HesaplamaDurumu.Kesin ? "" : " (uyarılara bakın)";
                        var baslik = _btnHesapla.Text.StartsWith("Güncelle", StringComparison.Ordinal)
                            ? "Puan güncellendi"
                            : "Toplam puan";
                        _shell.ShowToastSuccess($"{baslik}: {toplam:0.##}{ek}");
                    }
                    else
                        _shell.ShowToastInfo("Puan üretildi ama toplam yok — döküme bakın.");
                }
                else
                {
                    _shell.ShowToastSuccess("Kaydedildi.");
                }
            }
            finally
            {
                _app.EndUpdate();
                UseWaitCursor = false;
            }

            LoadData();
            _validation.SetItems(Array.Empty<string>());
            if (hesapla)
            {
                _nav.SelectKey("puan");
                ScrollToSection("puan");
            }
        }
        catch (IslemHatasi ex)
        {
            _validation.SetItems(new[] { ex.Message });
            _shell.ShowToastError(ex.Message);
        }
        catch (Exception ex)
        {
            HataGunlugu.Yaz(ex, "BeyannameKaydet");
            _shell.ShowToastError("Kayıt sırasında hata. Günlüğe yazıldı.");
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    private List<string> ZorunluEksikler()
    {
        var list = new List<string>();
        if (!_beyanTarih.Checked) list.Add("★ Bu yıl formu verdiği gün");
        if (!_esasTarih.Checked) list.Add("★ Puanın kesildiği gün (cetvel tarihi)");
        if (!_beklemeBas.Checked && (_surec is null || _surec.IlkBasvuruTarihi.Year < 1990))
            list.Add("★ Sıraya ilk girdiği gün");
        if (_esasTarih.Checked && _beklemeBas.Checked &&
            _esasTarih.Value.Date == _beklemeBas.Value.Date &&
            _basvuru.DegerlendirmeYili > _beklemeBas.Value.Year)
        {
            list.Add(
                "★ Puanın kesildiği gün sıraya girişle aynı → bekleme puanı 0 olur. " +
                $"{_basvuru.DegerlendirmeYili} cetveli için kesim tarihini güncelleyin.");
        }
        if (_m08.SelectedItem is null || string.IsNullOrWhiteSpace(_m08.Text))
            list.Add("★ Medeni hal");
        if (string.IsNullOrWhiteSpace(_m20.Text))
            list.Add("★ Yıllık gelir (yoksa 0 yazın)");
        return list;
    }

    private void YenileAile()
    {
        _aileGrid.Rows.Clear();
        foreach (var f in _app.Store.Depo.AileFertleri.Where(x => x.BasvuruId == _basvuruId))
            _aileGrid.Rows.Add(f.Yakinlik.ToString(), f.AdSoyad, f.DogumTarihi?.ToString("dd.MM.yyyy"), f.DogrulamaDurumu.ToString());
    }

    private void YenileTercih()
    {
        _tercihGrid.Rows.Clear();
        foreach (var t in _app.Store.Depo.Tercihler.Where(x => x.BasvuruId == _basvuruId).OrderBy(x => x.SiraNo))
            _tercihGrid.Rows.Add(t.SiraNo, t.Semt, t.BrutAlanM2, t.OdaSayisi);
    }

    private void YenileBelgeKontrol()
    {
        _belgeGrid.Rows.Clear();
        foreach (var b in _app.Store.Depo.Belgeler.Where(x => x.BasvuruId == _basvuruId))
            _belgeGrid.Rows.Add(b.BelgeTuru.ToString(), b.TarihSayi, b.DogrulamaDurumu.ToString());

        _basvuru = _app.Basvurular.BasvuruGetir(_basvuruId);
        _kontrolGrid.Rows.Clear();
        foreach (var k in _basvuru.Kontroller)
            _kontrolGrid.Rows.Add(UiHelpers.KontrolBolumMetni(k.Bolum), k.Durum switch
            {
                KontrolDurumu.KontrolEdildi => "Kontrol Edildi",
                KontrolDurumu.KontrolBekliyor => "Kontrol Bekliyor",
                KontrolDurumu.Eksik => "Eksik",
                KontrolDurumu.Hatali => "Hatalı",
                _ => k.Durum.ToString()
            });
    }

    private void YenilePuanOzet()
    {
        _puanGrid.Rows.Clear();
        var h = _app.Basvurular.SonHesaplama(_basvuruId);
        if (h is null)
        {
            _puanOzet.Text = "Henüz hesaplanmadı. Kaydet ve Hesapla ile üretin.";
            return;
        }
        _puanOzet.Text = h.Durum == HesaplamaDurumu.Kesin
            ? $"Durum: Kesin — Toplam: {h.ToplamPuan:0.##}  ({h.HesaplamaZamani:dd.MM.yyyy HH:mm})"
            : $"Durum: Kesin değil — {h.Uyarilar}";
        foreach (var k in h.Kalemler)
            _puanGrid.Rows.Add(k.Bent, k.Aciklama, k.Girdi, k.Puan?.ToString("0.##") ?? "—",
                UiHelpers.PuanKalemDurumMetni(k.Durum), k.Not);
    }

    private void AileFerdiEkle()
    {
        using var dlg = new Form
        {
            Text = "Aile Ferdi",
            ClientSize = new Size(420, 360),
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
            Padding = new Padding(4),
        };
        var fAd = FormField.TextInput("Ad Soyad", out var ad, 340);
        var fYak = FormField.Combo("Yakınlık", out var yak, 200);
        yak.Items.AddRange(new object[] { "Es", "Cocuk", "Anne", "Baba", "Diger" });
        yak.SelectedIndex = 0;
        var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 12, 0, 0) };
        var ok = new PrimaryButton { Text = "Ekle" };
        buttons.Controls.Add(ok);
        stack.Controls.Add(fAd);
        stack.Controls.Add(fYak);
        stack.Controls.Add(buttons);
        dlg.Controls.Add(stack);
        ok.Click += (_, _) =>
        {
            if (!Enum.TryParse<Yakinlik>(yak.SelectedItem?.ToString(), out var y))
                y = Yakinlik.Diger;
            _app.Basvurular.FertEkle(_basvuruId, new AileFerdi
            {
                Yakinlik = y,
                AdSoyad = ad.Text.Trim(),
            });
            dlg.DialogResult = DialogResult.OK;
            dlg.Close();
        };
        if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
        {
            YenileAile();
            _shell.ShowToastSuccess("Aile ferdi eklendi.");
        }
    }

    private void TercihEkle()
    {
        using var dlg = new Form
        {
            Text = "Konut tercihi ekle",
            ClientSize = new Size(460, 420),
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
            Padding = new Padding(4),
        };
        var fSemt = FormField.TextInput("Semt / bölge", out var semt, 380);
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 8) };
        var fAlan = FormField.TextInput("Brüt m²", out var alan, 160);
        var fOda = FormField.TextInput("Oda sayısı", out var oda, 160);
        row.Controls.Add(fAlan);
        row.Controls.Add(fOda);
        var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 8, 0, 0) };
        var ok = new PrimaryButton { Text = "Ekle", Margin = new Padding(0, 0, 8, 0) };
        var iptal = new SecondaryButton { Text = "İptal" };
        iptal.Click += (_, _) => { dlg.DialogResult = DialogResult.Cancel; dlg.Close(); };
        buttons.Controls.Add(ok);
        buttons.Controls.Add(iptal);
        stack.Controls.Add(fSemt);
        stack.Controls.Add(row);
        stack.Controls.Add(buttons);
        dlg.Controls.Add(stack);
        ok.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(semt.Text))
            {
                MessageBox.Show(dlg, "Semt / bölge girin.", "Eksik", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var sira = _app.Store.Depo.Tercihler.Count(t => t.BasvuruId == _basvuruId) + 1;
            decimal? m2 = null;
            if (!string.IsNullOrWhiteSpace(alan.Text))
                m2 = UiHelpers.ParseDec(alan.Text);
            _app.Store.Depo.Tercihler.Add(new Tercih
            {
                TercihId = Domain.IdUretici.Yeni(Domain.IdOnEkleri.Tercih,
                    Domain.IdUretici.SonrakiSira(_app.Store.Depo.Tercihler.Select(x => x.TercihId), Domain.IdOnEkleri.Tercih)),
                BasvuruId = _basvuruId,
                SiraNo = sira,
                Semt = semt.Text.Trim(),
                BrutAlanM2 = m2,
                OdaSayisi = string.IsNullOrWhiteSpace(oda.Text) ? null : oda.Text.Trim(),
            });
            _app.Kaydet();
            dlg.DialogResult = DialogResult.OK;
            dlg.Close();
        };
        if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
        {
            YenileTercih();
            MarkDirty(null, EventArgs.Empty);
            _shell.ShowToastSuccess("Tercih eklendi.");
        }
    }

    private void BelgeEkle()
    {
        _app.Basvurular.BelgeEkle(_basvuruId, new Belge
        {
            BelgeTuru = BelgeTuru.Diger,
            TarihSayi = DateTime.Today.ToString("dd.MM.yyyy"),
        });
        YenileBelgeKontrol();
        _shell.ShowToastSuccess("Belge eklendi.");
    }

    public void FocusField(string alanKodu)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["M01"] = "personel", ["M02"] = "personel", ["M03"] = "personel", ["M04"] = "personel",
            ["M05"] = "hizmet", ["M06"] = "hizmet", ["M07"] = "hizmet", ["BEKLEME"] = "hizmet",
            ["M08"] = "aile", ["M11"] = "aile", ["M12"] = "aile", ["M13"] = "aile",
            ["M14"] = "aile", ["M15"] = "aile", ["M16"] = "aile", ["M17"] = "aile",
            ["M18"] = "aile", ["M19"] = "aile",
            ["M09"] = "gelir", ["M10"] = "gelir", ["M20"] = "gelir", ["KATSAYI"] = "gelir",
            ["M22"] = "tercih",
        };
        if (map.TryGetValue(alanKodu, out var sec))
        {
            _nav.SelectKey(sec);
            ScrollToSection(sec);
        }
    }

    private void MarkDirty(object? s, EventArgs e)
    {
        if (!_loading) _dirty = true;
    }

    private void WireDirty(params TextBox[] boxes)
    {
        foreach (var b in boxes) b.TextChanged += MarkDirty;
    }

    private void WireDirtyNums(params NumericUpDown[] nums)
    {
        foreach (var n in nums) n.ValueChanged += MarkDirty;
    }

    private static string? NullIfEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static void SetSure(NumericUpDown y, NumericUpDown a, NumericUpDown g, int? yy, int? aa, int? gg)
    {
        y.Value = yy ?? 0;
        a.Value = aa ?? 0;
        g.Value = gg ?? 0;
    }

    /// <summary>
    /// Bekleme puanı sıra→kesim tarihlerinden; M07 kutusu yalnızca gösterim / yedek beyan.
    /// </summary>
    private void SyncBeklemeSuresiUi()
    {
        if (_m07y is null || _esasTarih is null || _beklemeBas is null) return;

        if (_beklemeBas.Checked && _esasTarih.Checked)
        {
            var bas = DateOnly.FromDateTime(_beklemeBas.Value.Date);
            var bit = DateOnly.FromDateTime(_esasTarih.Value.Date);
            if (bas <= bit)
            {
                var sure = SureHesap.TakvimFarki(bas, bit, bitisDahil: false);
                var prev = _loading;
                _loading = true;
                try
                {
                    _m07y.Value = Math.Clamp(sure.Yil, 0, (int)_m07y.Maximum);
                    _m07a.Value = Math.Clamp(sure.Ay, 0, (int)_m07a.Maximum);
                    _m07g.Value = Math.Clamp(sure.Gun, 0, (int)_m07g.Maximum);
                }
                finally
                {
                    _loading = prev;
                }
            }
            SetM07Enabled(false);
        }
        else
        {
            SetM07Enabled(true);
        }
    }

    private void SetM07Enabled(bool enabled)
    {
        _m07y.ReadOnly = !enabled;
        _m07a.ReadOnly = !enabled;
        _m07g.ReadOnly = !enabled;
        _m07y.Increment = enabled ? 1 : 0;
        _m07a.Increment = enabled ? 1 : 0;
        _m07g.Increment = enabled ? 1 : 0;
    }

    private FormField SureField(string label, out NumericUpDown y, out NumericUpDown a, out NumericUpDown g,
        string? yardim = null)
    {
        var wrap = new FormField { Label = label, Width = 440, ShowHelp = true };
        var metin = yardim ??
            "Beyan edilen yıl/ay/gün ile dönemlerden hesaplanan süre ayrı tutulur. Fark varsa sessizce üzerine yazılmaz.";
        wrap.KosulYardimiIstendi += (_, _) => UiHelpers.ShowHelp(FindForm()!, label, metin);

        var panel = new TableLayoutPanel
        {
            ColumnCount = 6,
            RowCount = 1,
            Dock = DockStyle.Fill,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 36));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        y = Num(80); a = Num(70); g = Num(70);
        void AddPair(string t, NumericUpDown n, int col)
        {
            var lbl = new Label
            {
                Text = t,
                Dock = DockStyle.Fill,
                Font = AppTheme.FontSmall,
                ForeColor = AppTheme.Text,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(col == 0 ? 0 : 6, 0, 2, 0),
            };
            n.Dock = DockStyle.Fill;
            n.Margin = new Padding(0, 2, 4, 2);
            panel.Controls.Add(lbl, col, 0);
            panel.Controls.Add(n, col + 1, 0);
        }
        AddPair("Yıl", y, 0);
        AddPair("Ay", a, 2);
        AddPair("Gün", g, 4);
        wrap.Input = panel;
        return wrap;
    }

    private static NumericUpDown Num(int w) => new()
    {
        Width = w,
        Height = 30,
        Maximum = 100,
        Minimum = 0,
        Font = AppTheme.FontBody,
        ForeColor = AppTheme.Text,
        BackColor = AppTheme.Content,
        BorderStyle = BorderStyle.FixedSingle,
        Margin = new Padding(0),
    };

    private FormField EhField(string label, out ComboBox cb, bool help = false, int width = 200)
    {
        var f = FormField.Combo(label, out cb, width);
        UiHelpers.FillEvetHayir(cb);
        if (help)
        {
            f.ShowHelp = true;
            f.KosulYardimiIstendi += (_, _) => UiHelpers.ShowHelp(FindForm()!, label,
                "Eksik cevap ile Hayır/Sıfır/Yok aynı değildir. Belge koşulu varsa ilgili belgeyi ekleyin.");
        }
        return f;
    }
}
