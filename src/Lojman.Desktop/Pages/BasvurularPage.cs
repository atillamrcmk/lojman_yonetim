using System.Drawing.Drawing2D;
using Lojman.Application.Services;
using Lojman.Desktop.Controls;
using Lojman.Desktop.Shell;
using Lojman.Desktop.Theme;
using Lojman.Desktop.Ui;
using Lojman.Domain;
using Lojman.Domain.Models;

namespace Lojman.Desktop.Pages;

public sealed class BasvurularPage : UserControl
{
    private readonly AppShell _shell;
    private readonly UygulamaServisi _app;
    private readonly ComboBox _yil;
    private readonly TextBox _arama;
    private readonly ComboBox _durumFiltre;
    private readonly StyledDataGridView _grid;
    private readonly EmptyState _empty;
    private readonly Label _countLbl;
    private readonly Panel _alertBox;
    private readonly Label _alertText;
    private readonly LinkLabel _alertLink;
    private readonly Panel _detail;
    private readonly Label _dName;
    private readonly Label _dMeta;
    private readonly StatusBadge _dBadge;
    private readonly Label _dScoreValue;
    private readonly Label _dIlk;
    private readonly Label _dBeyan;
    private readonly Label _dEsas;
    private readonly Label _dEmptyHint;
    private string? _seciliId;
    private bool _filtreEksikMod;
    private readonly System.Windows.Forms.Timer _aramaTimer;

    public BasvurularPage(AppShell shell)
    {
        _shell = shell;
        _app = shell.App;
        Dock = DockStyle.Fill;
        BackColor = AppTheme.PageBg;
        _aramaTimer = new System.Windows.Forms.Timer { Interval = 280 };
        _aramaTimer.Tick += (_, _) =>
        {
            _aramaTimer.Stop();
            YenileListe();
        };

        var header = new PageHeader
        {
            Title = "Başvurular",
            Subtitle = "Aziziye Açık Ceza İnfaz Kurumu",
        };
        var btnYeni = new PrimaryButton { Text = "+  Yeni Başvuru" };
        btnYeni.Click += (_, _) => YeniBasvuru();
        var btnAktar = new SecondaryButton { Text = "Excel'den Aktar", MinimumSize = new Size(140, AppTheme.ButtonHeight) };
        btnAktar.Click += (_, _) =>
        {
            using var w = new AktarimWizard(_shell);
            if (w.ShowDialog(_shell) == DialogResult.OK)
                YenileListe();
        };
        header.SetActions(btnAktar, btnYeni);

        // Filtre satırı
        var filter = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            BackColor = Color.Transparent,
            Padding = new Padding(AppTheme.PagePadding, 0, AppTheme.PagePadding, 8),
        };
        _yil = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 90,
            Height = 34,
        };
        AppTheme.StyleCombo(_yil);
        for (var y = DateTime.Now.Year + 1; y >= 2020; y--)
            _yil.Items.Add(y);
        _yil.SelectedItem = DateTime.Now.Year;
        if (_yil.SelectedIndex < 0 && _yil.Items.Count > 0) _yil.SelectedIndex = 0;

        _arama = new TextBox
        {
            Width = 320,
            Height = 34,
            PlaceholderText = "Sicil veya ad soyad ara",
        };
        AppTheme.StyleTextBox(_arama);

        _durumFiltre = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 160,
            Height = 34,
        };
        AppTheme.StyleCombo(_durumFiltre);
        _durumFiltre.Items.AddRange(new object[]
        {
            "Tüm durumlar", "Onaylandı", "Kontrol Bekliyor", "Eksik Bilgi",
            "Hesaplandı", "Taslak", "İptal",
        });
        _durumFiltre.SelectedIndex = 0;

        var filterFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
        };
        filterFlow.Controls.Add(_yil);
        filterFlow.Controls.Add(_arama);
        filterFlow.Controls.Add(_durumFiltre);
        foreach (Control c in filterFlow.Controls) c.Margin = new Padding(0, 4, 10, 0);
        filter.Controls.Add(filterFlow);

        _yil.SelectedIndexChanged += (_, _) => YenileListe();
        _arama.TextChanged += (_, _) =>
        {
            _aramaTimer.Stop();
            _aramaTimer.Start();
        };
        _durumFiltre.SelectedIndexChanged += (_, _) =>
        {
            _filtreEksikMod = false;
            YenileListe();
        };

        // Ana gövde: tablo kartı + özet
        var body = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(AppTheme.PagePadding, 4, AppTheme.PagePadding, 12),
            BackColor = AppTheme.PageBg,
        };

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 12,
            BackColor = AppTheme.PageBg,
            Panel1MinSize = 100,
            Panel2MinSize = 100,
        };

        // Sol kart
        var card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(1) };
        var cardInner = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Content, Padding = new Padding(16, 12, 16, 8) };

        var cardTitle = new Label
        {
            Text = "Yıllık Başvurular",
            Font = AppTheme.FontSection,
            ForeColor = AppTheme.Text,
            Dock = DockStyle.Top,
            Height = 36,
            TextAlign = ContentAlignment.MiddleLeft,
        };

        _grid = new StyledDataGridView();
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Id", Visible = false });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Sicil", HeaderText = "Sicil", FillWeight = 70 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "AdSoyad", HeaderText = "Ad Soyad", FillWeight = 130 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "GorevYeri", HeaderText = "Görev Yeri", FillWeight = 120 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Durum", HeaderText = "Durum", FillWeight = 100 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Puan", HeaderText = "Puan", FillWeight = 70 });
        _grid.Columns["Puan"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        _grid.SelectionChanged += (_, _) => GuncelleDetay();
        _grid.CellDoubleClick += (_, _) => AcSecili();
        _grid.CellPainting += Grid_CellPainting;
        _grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete) { BasvuruSil(); e.Handled = true; }
        };

        _empty = new EmptyState
        {
            TitleText = "Henüz başvuru yok",
            BodyText = "İlk başvuruyu ekleyerek beyanname sürecini başlatın.",
            Visible = false,
        };
        var emptyBtn = new PrimaryButton { Text = "İlk Başvuruyu Ekle" };
        emptyBtn.Click += (_, _) => YeniBasvuru();
        _empty.SetAction(emptyBtn);

        var gridHost = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Content };
        gridHost.Controls.Add(_grid);
        gridHost.Controls.Add(_empty);

        // Kart altı: sayaç + diğer işlemler
        var cardFooter = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 44,
            BackColor = AppTheme.Content,
            Padding = new Padding(4, 6, 4, 0),
        };
        _countLbl = new Label
        {
            Dock = DockStyle.Left,
            AutoSize = false,
            Width = 220,
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.SecondaryText,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = "0 başvuru gösteriliyor",
        };
        var btnDiger = new SecondaryButton
        {
            Text = "Diğer İşlemler ▾",
            MinimumSize = new Size(130, 32),
            Dock = DockStyle.Right,
        };
        btnDiger.Click += (_, _) =>
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Onayla", null, (_, _) => Onayla());
            menu.Items.Add("Listeyi Yenile", null, (_, _) => YenileListe());
            menu.Items.Add("Filtreleri Temizle", null, (_, _) =>
            {
                _arama.Clear();
                _durumFiltre.SelectedIndex = 0;
                _filtreEksikMod = false;
                YenileListe();
            });
            menu.Show(btnDiger, new Point(0, btnDiger.Height));
        };
        cardFooter.Controls.Add(_countLbl);
        cardFooter.Controls.Add(btnDiger);

        // Uyarı kutusu
        _alertBox = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 44,
            Visible = false,
            BackColor = AppTheme.AlertBg,
            Padding = new Padding(12, 0, 12, 0),
            Margin = new Padding(0, 8, 0, 0),
        };
        _alertBox.Paint += (_, e) =>
        {
            using var pen = new Pen(AppTheme.AlertBorder);
            e.Graphics.DrawRectangle(pen, 0, 0, _alertBox.Width - 1, _alertBox.Height - 1);
        };
        _alertText = new Label
        {
            Dock = DockStyle.Fill,
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.AlertFg,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = "",
        };
        _alertLink = new LinkLabel
        {
            Dock = DockStyle.Right,
            AutoSize = false,
            Width = 120,
            TextAlign = ContentAlignment.MiddleRight,
            Font = AppTheme.FontSmall,
            Text = "Kayıtları göster",
            LinkColor = AppTheme.LinkBrown,
            ActiveLinkColor = AppTheme.ActionGreen,
            LinkBehavior = LinkBehavior.HoverUnderline,
        };
        _alertLink.LinkClicked += (_, _) =>
        {
            _filtreEksikMod = true;
            _durumFiltre.SelectedIndex = 0;
            YenileListe();
        };
        _alertBox.Controls.Add(_alertText);
        _alertBox.Controls.Add(_alertLink);

        // Dock: Title üst, Footer en alt, Alert onun üstü, Grid ortada
        cardInner.Controls.Add(gridHost);
        cardInner.Controls.Add(cardFooter); // ilk Bottom = en alt
        cardInner.Controls.Add(_alertBox);  // ikinci Bottom = footer üstü
        cardInner.Controls.Add(cardTitle);
        card.Controls.Add(cardInner);
        split.Panel1.Controls.Add(card);

        // Sağ özet paneli
        _detail = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(1) };
        var detailInner = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Content,
            Padding = new Padding(18, 16, 18, 16),
        };

        var detailHead = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.Transparent };
        _dName = new Label
        {
            AutoSize = false,
            Font = new Font("Segoe UI Semibold", 13f, FontStyle.Bold),
            ForeColor = AppTheme.Text,
            Location = new Point(0, 2),
            Size = new Size(180, 24),
            Text = "—",
        };
        _dMeta = new Label
        {
            AutoSize = false,
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.SecondaryText,
            Location = new Point(0, 28),
            Size = new Size(180, 20),
            Text = "",
        };
        _dBadge = new StatusBadge { Location = new Point(190, 4) };
        _dBadge.SetKind(BadgeKind.Neutral, "—");
        detailHead.Controls.Add(_dName);
        detailHead.Controls.Add(_dMeta);
        detailHead.Controls.Add(_dBadge);
        detailHead.Resize += (_, _) =>
        {
            _dName.Width = Math.Max(100, detailHead.Width - 120);
            _dMeta.Width = _dName.Width;
            _dBadge.Left = detailHead.Width - _dBadge.Width;
        };

        var scoreCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 78,
            BackColor = AppTheme.ScoreCardBg,
            Padding = new Padding(14, 10, 14, 10),
            Margin = new Padding(0, 8, 0, 8),
        };
        scoreCard.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = AppTheme.RoundRect(new Rectangle(0, 0, scoreCard.Width - 1, scoreCard.Height - 1), 8);
            using var brush = new SolidBrush(AppTheme.ScoreCardBg);
            e.Graphics.FillPath(brush, path);
        };
        var scoreLbl = new Label
        {
            Text = "Toplam Puan",
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.SecondaryText,
            AutoSize = true,
            Location = new Point(14, 12),
            BackColor = Color.Transparent,
        };
        _dScoreValue = new Label
        {
            Text = "—",
            Font = AppTheme.FontScore,
            ForeColor = AppTheme.PrimaryDark,
            AutoSize = true,
            Location = new Point(12, 30),
            BackColor = Color.Transparent,
        };
        scoreCard.Controls.Add(scoreLbl);
        scoreCard.Controls.Add(_dScoreValue);

        var dates = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 100,
            ColumnCount = 2,
            RowCount = 3,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 8, 0, 0),
        };
        dates.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        dates.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        dates.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        dates.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        dates.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        _dIlk = AddDateRow(dates, 0, "İlk Başvuru");
        _dBeyan = AddDateRow(dates, 1, "Beyan Tarihi");
        _dEsas = AddDateRow(dates, 2, "Hesaba Esas Tarih");

        var note = new Label
        {
            Dock = DockStyle.Top,
            Height = 40,
            Font = new Font("Segoe UI", 9f, FontStyle.Italic),
            ForeColor = AppTheme.SecondaryText,
            Text = "Yıllık yenilemede ilk başvuru tarihi korunur.",
            Padding = new Padding(0, 6, 0, 0),
        };

        _dEmptyHint = new Label
        {
            Dock = DockStyle.Top,
            Height = 1,
            Visible = false,
        };

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(0, 8, 0, 0),
        };
        var btnAc = new PrimaryButton { Text = "Başvuruyu Aç", Width = 240, MinimumSize = new Size(240, AppTheme.ButtonHeight) };
        btnAc.Click += (_, _) => AcSecili();
        var btnPuan = new SecondaryButton { Text = "Puan Dökümü", Width = 240, MinimumSize = new Size(240, AppTheme.ButtonHeight) };
        btnPuan.Click += (_, _) => PuanDokumu();
        var btnYenile = new SecondaryButton { Text = "Yeni Yıl İçin Yenile", Width = 240, MinimumSize = new Size(240, AppTheme.ButtonHeight) };
        btnYenile.Click += (_, _) => YenileBasvuru();
        var btnSil = new SecondaryButton { Text = "Başvuruyu Sil", Width = 240, MinimumSize = new Size(240, AppTheme.ButtonHeight) };
        btnSil.Click += (_, _) => BasvuruSil();
        var btnCikti = new LinkLabel
        {
            Text = "Beyanname Çıktısı",
            AutoSize = true,
            Font = AppTheme.FontBody,
            LinkColor = AppTheme.LinkBrown,
            ActiveLinkColor = AppTheme.ActionGreen,
            LinkBehavior = LinkBehavior.AlwaysUnderline,
            Margin = new Padding(4, 10, 0, 0),
        };
        btnCikti.LinkClicked += (_, _) => BeyannameCikti();
        foreach (Control b in new Control[] { btnAc, btnPuan, btnYenile, btnSil, btnCikti })
        {
            b.Margin = new Padding(0, 0, 0, 8);
            actions.Controls.Add(b);
        }

        var ozetTitle = new Label
        {
            Text = "Başvuru Özeti",
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.SecondaryText,
            Dock = DockStyle.Top,
            Height = 22,
        };

        // Dock.Top: Controls koleksiyonunda ilk = en üst
        AddDockTop(detailInner, ozetTitle, detailHead, scoreCard, dates, note, actions);

        _detail.Controls.Add(detailInner);
        split.Panel2.Controls.Add(_detail);

        body.Controls.Add(split);
        Controls.Add(body);
        Controls.Add(filter);
        Controls.Add(header);

        void UygulaSplit()
        {
            try
            {
                var w = split.ClientSize.Width;
                if (w < 400) return;
                split.Panel1MinSize = Math.Min(400, w / 2);
                split.Panel2MinSize = Math.Min(AppTheme.DetailWidth - 40, w / 3);
                var hedef = w - AppTheme.DetailWidth - split.SplitterWidth;
                var min = split.Panel1MinSize;
                var max = w - split.Panel2MinSize - split.SplitterWidth;
                if (max < min) return;
                split.SplitterDistance = Math.Clamp(hedef, min, max);
            }
            catch { /* boyut hazır değil */ }
        }
        Load += (_, _) => UygulaSplit();
        split.SizeChanged += (_, _) => UygulaSplit();

        YenileListe();
    }

    /// <summary>Dock.Top sırası: dizi başı en üstte.</summary>
    private static void AddDockTop(Panel host, params Control[] topToBottom)
    {
        host.Controls.Clear();
        foreach (var c in topToBottom)
            c.Dock = DockStyle.Top;
        // WinForms Dock.Top: son eklenen en üste yerleşir → ters sırada ekle
        for (var i = topToBottom.Length - 1; i >= 0; i--)
            host.Controls.Add(topToBottom[i]);
    }

    private static Label AddDateRow(TableLayoutPanel host, int row, string label)
    {
        var left = new Label
        {
            Text = label,
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.SecondaryText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
        };
        var right = new Label
        {
            Text = "—",
            Font = AppTheme.FontBody,
            ForeColor = AppTheme.Text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
        };
        host.Controls.Add(left, 0, row);
        host.Controls.Add(right, 1, row);
        return right;
    }

    private static readonly Font DurumBadgeFont = new("Segoe UI Semibold", 9f, FontStyle.Bold);

    private void Grid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        if (_grid.Columns[e.ColumnIndex].Name != "Durum") return;
        e.Handled = true;
        e.PaintBackground(e.CellBounds, true);

        var text = e.FormattedValue?.ToString() ?? "";
        var kind = StatusBadge.FromDurumMetni(text);
        var (fg, bg) = StatusBadge.Colors(kind);
        var size = TextRenderer.MeasureText(text, DurumBadgeFont);
        var w = Math.Max(72, size.Width + 18);
        var h = 24;
        var x = e.CellBounds.X + 10;
        var y = e.CellBounds.Y + (e.CellBounds.Height - h) / 2;
        var rect = new Rectangle(x, y, w, h);
        e.Graphics!.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = AppTheme.RoundRect(rect, h / 2);
        using var brush = new SolidBrush(bg);
        e.Graphics.FillPath(brush, path);
        TextRenderer.DrawText(e.Graphics, text, DurumBadgeFont,
            rect, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private int SeciliYil() =>
        _yil.SelectedItem is int y ? y : DateTime.Now.Year;

    public void Yenile() => YenileListe();

    private void YenileListe()
    {
        var yil = SeciliYil();
        var q = _arama.Text.Trim();
        var durumFiltre = _durumFiltre.SelectedItem?.ToString();

        _grid.SuspendLayout();
        _grid.Rows.Clear();
        var rows = _app.Store.Depo.Basvurular
            .Where(b => b.DegerlendirmeYili == yil)
            .OrderBy(b => b.M01_AdSoyad)
            .ToList();

        var sonHesap = _app.Store.Depo.Hesaplamalar
            .GroupBy(h => h.BasvuruId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(h => h.HesaplamaZamani).First());

        var qLower = string.IsNullOrEmpty(q) ? null : q.ToLowerInvariant();
        var eksikToplam = 0;
        foreach (var b in rows)
        {
            var gosterim = UiHelpers.BasvuruGosterimDurumu(b, _app);
            if (gosterim is "Eksik Bilgi" or "Kontrol Bekliyor")
                eksikToplam++;

            if (_filtreEksikMod)
            {
                if (gosterim is not ("Eksik Bilgi" or "Kontrol Bekliyor"))
                    continue;
            }
            else if (!string.IsNullOrEmpty(durumFiltre) && durumFiltre != "Tüm durumlar")
            {
                if (!string.Equals(gosterim, durumFiltre, StringComparison.OrdinalIgnoreCase))
                    continue;
            }

            if (qLower is not null)
            {
                var haystack = $"{b.M02_SicilNo} {b.M01_AdSoyad}".ToLowerInvariant();
                if (!haystack.Contains(qLower))
                    continue;
            }

            sonHesap.TryGetValue(b.BasvuruId, out var hesap);
            var puanText = UiHelpers.PuanMetni(hesap);

            _grid.Rows.Add(
                b.BasvuruId,
                b.M02_SicilNo,
                b.M01_AdSoyad,
                b.M04_GorevYeri ?? "",
                gosterim,
                puanText);
        }
        _grid.ResumeLayout();

        var bos = _grid.Rows.Count == 0;
        _empty.Visible = bos;
        _grid.Visible = !bos;
        _countLbl.Text = $"{_grid.Rows.Count} başvuru gösteriliyor";

        if (eksikToplam > 0 && !_filtreEksikMod)
        {
            _alertBox.Visible = true;
            _alertText.Text = $"{eksikToplam} başvuruda kontrol veya bilgi eksikliği var";
        }
        else
        {
            _alertBox.Visible = false;
        }

        GuncelleDetay();
    }

    private Basvuru? SeciliBasvuru()
    {
        if (_grid.CurrentRow is null) return null;
        var id = _grid.CurrentRow.Cells["Id"].Value?.ToString();
        if (string.IsNullOrEmpty(id)) return null;
        return _app.Store.Depo.Basvurular.FirstOrDefault(b => b.BasvuruId == id);
    }

    private void GuncelleDetay()
    {
        var b = SeciliBasvuru();
        _seciliId = b?.BasvuruId;
        if (b is null)
        {
            _dName.Text = "—";
            _dMeta.Text = "";
            _dBadge.SetKind(BadgeKind.Neutral, "—");
            _dScoreValue.Text = "—";
            _dIlk.Text = "—";
            _dBeyan.Text = "—";
            _dEsas.Text = "—";
            return;
        }

        var surec = _app.Store.Depo.BeklemeSurecleri.FirstOrDefault(s => s.BeklemeSureciId == b.BeklemeSureciId);
        var gosterim = UiHelpers.BasvuruGosterimDurumu(b, _app);
        var hesap = _app.Basvurular.SonHesaplama(b.BasvuruId);

        _dName.Text = b.M01_AdSoyad;
        _dMeta.Text = $"{b.M02_SicilNo}  ·  {b.DegerlendirmeYili}";
        _dBadge.SetKind(StatusBadge.FromDurumMetni(gosterim), gosterim);
        _dScoreValue.Text = hesap?.ToplamPuan is decimal p && hesap.Durum == HesaplamaDurumu.Kesin
            ? p.ToString("0.00")
            : (hesap?.ToplamPuan is decimal p2 ? p2.ToString("0.00") + "*" : "—");

        _dIlk.Text = surec?.IlkBasvuruTarihi.ToString("dd.MM.yyyy") ?? "—";
        _dBeyan.Text = b.BeyannameTarihi?.ToString("dd.MM.yyyy") ?? "—";
        _dEsas.Text = b.HesabaEsasTarih?.ToString("dd.MM.yyyy") ?? "—";
    }

    private void YeniBasvuru()
    {
        using var dlg = new YeniBasvuruDialog(_shell);
        if (dlg.ShowDialog(_shell) == DialogResult.OK && dlg.OlusturulanBasvuruId is not null)
        {
            YenileListe();
            _shell.OpenBeyanname(dlg.OlusturulanBasvuruId);
        }
    }

    private void AcSecili()
    {
        var b = SeciliBasvuru();
        if (b is null)
        {
            _shell.ShowToastInfo("Önce bir başvuru seçin.");
            return;
        }
        _shell.OpenBeyanname(b.BasvuruId);
    }

    private void BasvuruSil()
    {
        var b = SeciliBasvuru();
        if (b is null)
        {
            _shell.ShowToastInfo("Önce bir başvuru seçin.");
            return;
        }

        if (MessageBox.Show(_shell,
                $"{b.M01_AdSoyad} ({b.DegerlendirmeYili}) silinsin mi?",
                "Başvuru sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        try
        {
            _app.Basvurular.BasvuruSil(b.BasvuruId);
            _seciliId = null;
            YenileListe();
            _shell.ShowToastSuccess("Başvuru silindi.");
        }
        catch (Exception ex)
        {
            _shell.ShowToastError(ex.Message);
        }
    }

    private void YenileBasvuru()
    {
        var b = SeciliBasvuru();
        if (b is null) return;
        var yeniYil = b.DegerlendirmeYili + 1;
        var zatenVar = _app.Store.Depo.Basvurular.Any(x =>
            x.BeklemeSureciId == b.BeklemeSureciId
            && x.DegerlendirmeYili == yeniYil
            && x.Durum != BasvuruDurumu.Iptal);

        var mesaj = zatenVar
            ? $"{b.M01_AdSoyad} için {yeniYil} kaydı var. Geçen yıl beyanıyla güncellensin mi?"
            : $"{b.M01_AdSoyad} → {yeniYil} yılına yenilensin mi?\n(Sıraya giriş tarihi aynı kalır; puan bu yıl için yeniden kesilir.)";

        if (MessageBox.Show(_shell, mesaj, "Yıllık yenileme",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        try
        {
            var yeni = _app.Basvurular.Yenile(b.BasvuruId, yeniYil);
            _shell.ShowToastSuccess(zatenVar
                ? $"{yeniYil} başvurusu önceki beyandan güncellendi."
                : $"{yeniYil} yenileme başvurusu oluşturuldu.");
            if (!_yil.Items.Contains(yeniYil))
                _yil.Items.Insert(0, yeniYil);
            _yil.SelectedItem = yeniYil;
            YenileListe();
            _shell.OpenBeyanname(yeni.BasvuruId);
        }
        catch (IslemHatasi ex)
        {
            _shell.ShowToastError(ex.Message);
        }
    }

    private void PuanDokumu()
    {
        var b = SeciliBasvuru();
        if (b is null) return;
        using var dlg = new PuanDokumuDialog(_shell, b.BasvuruId);
        dlg.ShowDialog(_shell);
    }

    private void BeyannameCikti()
    {
        var b = SeciliBasvuru();
        if (b is null || _app.Rapor is null)
        {
            _shell.ShowToastError("Rapor servisi veya seçim yok.");
            return;
        }
        using var sfd = new SaveFileDialog
        {
            Filter = "Excel|*.xlsx",
            FileName = $"beyanname_{b.M02_SicilNo}_{b.DegerlendirmeYili}.xlsx",
        };
        if (sfd.ShowDialog(_shell) != DialogResult.OK) return;
        _app.Rapor.BeyannameYaz(b, sfd.FileName);
        _shell.ShowToastSuccess("Beyanname çıktısı yazıldı.");
    }

    private void Onayla()
    {
        var b = SeciliBasvuru();
        if (b is null) return;
        try
        {
            _app.Basvurular.Onayla(b.BasvuruId, Environment.UserName);
            _shell.ShowToastSuccess("Başvuru onaylandı.");
            YenileListe();
        }
        catch (IslemHatasi ex)
        {
            _shell.ShowToastError(ex.Message);
        }
    }
}
