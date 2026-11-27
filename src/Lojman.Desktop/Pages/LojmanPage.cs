using Lojman.Desktop.Controls;
using Lojman.Desktop.Shell;
using Lojman.Desktop.Theme;
using Lojman.Desktop.Ui;
using Lojman.Domain;
using Lojman.Domain.Models;

namespace Lojman.Desktop.Pages;

public sealed class LojmanPage : UserControl
{
    private readonly AppShell _shell;
    private readonly ComboBox _bolge;
    private readonly ListBox _bloklar;
    private readonly StyledDataGridView _daireler;
    private readonly FlowLayoutPanel _kartlar;
    private readonly Panel _center;
    private readonly Panel _detayPanel;
    private readonly Label _detayBaslik;
    private readonly Label _detayGovde;
    private readonly Label _detayDurumRozet;
    private readonly SecondaryButton _btnToggle;
    private bool _kartModu = true;
    private string? _seciliBlokId;
    private string? _seciliDaireId;

    public LojmanPage(AppShell shell)
    {
        _shell = shell;
        Dock = DockStyle.Fill;
        BackColor = AppTheme.PageBg;

        var header = new PageHeader
        {
            Title = "Lojman Yönetimi",
            Subtitle = "Bölge, blok, daire ve yerleşim",
        };
        _bolge = new ComboBox { Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
        AppTheme.StyleCombo(_bolge);
        _bolge.SelectedIndexChanged += (_, _) => YenileBloklar();

        var btnBolge = new SecondaryButton { Text = "Bölge Ekle" };
        btnBolge.Click += (_, _) => BolgeEkle();
        var btnBlok = new SecondaryButton { Text = "Blok Ekle" };
        btnBlok.Click += (_, _) => BlokEkle();
        var btnBlokSil = new SecondaryButton { Text = "Blok Sil" };
        btnBlokSil.Click += (_, _) => BlokSil();
        var btnDaire = new PrimaryButton { Text = "Daire Ekle" };
        btnDaire.Click += (_, _) => DaireEkle();
        var btnToplu = new SecondaryButton { Text = "Toplu Daire" };
        btnToplu.Click += (_, _) => TopluDaire();
        _btnToggle = new SecondaryButton { Text = "Tablo görünümü" };
        _btnToggle.Click += (_, _) =>
        {
            _kartModu = !_kartModu;
            _btnToggle.Text = _kartModu ? "Tablo görünümü" : "Kart görünümü";
            YenileDaireler();
        };
        header.SetActions(_bolge, btnBolge, btnBlok, btnBlokSil, btnToplu, btnDaire, _btnToggle);

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(AppTheme.PagePadding) };
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
        };
        var split2 = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
        };
        void FixSplitters()
        {
            if (!split.IsHandleCreated || body.ClientSize.Width < 100) return;
            try
            {
                split.Panel1MinSize = 160;
                split.Panel2MinSize = Math.Min(400, Math.Max(200, body.ClientSize.Width / 3));
                var max1 = Math.Max(split.Panel1MinSize, body.ClientSize.Width - split.Panel2MinSize - split.SplitterWidth);
                split.SplitterDistance = Math.Clamp(200, split.Panel1MinSize, max1);

                if (split.Panel2.ClientSize.Width < 100) return;
                split2.Panel1MinSize = 280;
                split2.Panel2MinSize = 240;
                var rest = split.Panel2.ClientSize.Width;
                var max2 = Math.Max(split2.Panel1MinSize, rest - split2.Panel2MinSize - split2.SplitterWidth);
                split2.SplitterDistance = Math.Clamp((int)(rest * 0.62), split2.Panel1MinSize, max2);
            }
            catch (InvalidOperationException)
            {
            }
        }
        body.Resize += (_, _) => FixSplitters();
        Load += (_, _) =>
        {
            if (IsHandleCreated) BeginInvoke(FixSplitters);
        };

        _bloklar = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = AppTheme.FontBody,
            BorderStyle = BorderStyle.None,
            IntegralHeight = false,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 40,
        };
        _bloklar.DrawItem += BlokCiz;
        _bloklar.SelectedIndexChanged += (_, _) =>
        {
            if (_bloklar.SelectedItem is BlokItem bi)
            {
                _seciliBlokId = bi.Id;
                YenileDaireler();
            }
        };
        var left = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Content, Padding = new Padding(10) };
        left.Paint += (_, e) =>
        {
            using var pen = new Pen(AppTheme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, left.Width - 1, left.Height - 1);
        };
        left.Controls.Add(_bloklar);
        left.Controls.Add(new Label
        {
            Text = "Bloklar",
            Dock = DockStyle.Top,
            Height = 32,
            Font = AppTheme.FontSection,
            ForeColor = AppTheme.PrimaryDark,
            TextAlign = ContentAlignment.MiddleLeft,
        });
        split.Panel1.Controls.Add(left);

        _center = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Content, Padding = new Padding(4) };
        _center.Paint += (_, e) =>
        {
            using var pen = new Pen(AppTheme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, _center.Width - 1, _center.Height - 1);
        };
        _daireler = new StyledDataGridView { Visible = false };
        _daireler.Columns.Add("Id", "Id");
        _daireler.Columns["Id"]!.Visible = false;
        _daireler.Columns.Add("Kapi", "Kapı");
        _daireler.Columns.Add("Kat", "Kat");
        _daireler.Columns.Add("Oda", "Oda");
        _daireler.Columns.Add("Alan", "m²");
        _daireler.Columns.Add("Tur", "Tür");
        _daireler.Columns.Add("Durum", "Durum");
        _daireler.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            if (_daireler.Columns[e.ColumnIndex].Name != "Tur") return;
            var text = e.Value?.ToString() ?? "";
            var tur = text switch
            {
                "Görev tahsisli" => KonutTuru.GorevTahsisli,
                "Hizmet tahsisli" => KonutTuru.HizmetTahsisli,
                "Özel tahsisli" => KonutTuru.OzelTahsisli,
                _ => KonutTuru.SiraTahsisli,
            };
            var (_, accent, _) = UiHelpers.KonutTurRenk(tur);
            e.CellStyle!.ForeColor = accent;
            e.CellStyle.Font = AppTheme.FontNav;
        };
        _daireler.SelectionChanged += (_, _) =>
        {
            if (_daireler.CurrentRow?.Cells["Id"].Value is string id)
            {
                _seciliDaireId = id;
                GuncelleDetay();
                YenileKartSecim();
            }
        };
        _daireler.CellDoubleClick += (_, _) => DaireDuzenle();
        _daireler.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete) { DaireSil(); e.Handled = true; }
        };
        _kartlar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            WrapContents = true,
            Padding = new Padding(12),
            Visible = true,
            BackColor = AppTheme.Content,
            TabStop = true,
        };
        _kartlar.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete) { DaireSil(); e.Handled = true; }
        };
        _bloklar.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete) { BlokSil(); e.Handled = true; }
        };
        _center.Controls.Add(_daireler);
        _center.Controls.Add(_kartlar);
        split2.Panel1.Controls.Add(_center);

        var right = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Content, Padding = new Padding(16) };
        right.Paint += (_, e) =>
        {
            using var pen = new Pen(AppTheme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, right.Width - 1, right.Height - 1);
        };

        _detayPanel = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Content };
        _detayBaslik = new Label
        {
            Dock = DockStyle.Top,
            Height = 36,
            Font = AppTheme.FontSection,
            ForeColor = AppTheme.PrimaryDark,
            Text = "Daire detayı",
            TextAlign = ContentAlignment.MiddleLeft,
        };
        _detayDurumRozet = new Label
        {
            Height = 24,
            Width = 88,
            Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(0, 4),
            AutoSize = false,
            Text = "",
        };
        _detayGovde = new Label
        {
            Dock = DockStyle.Fill,
            Font = AppTheme.FontBody,
            ForeColor = AppTheme.Text,
            TextAlign = ContentAlignment.TopLeft,
            Padding = new Padding(0, 8, 0, 0),
            Text = "Daire seçin",
        };
        var rozetHost = new Panel
        {
            Dock = DockStyle.Top,
            Height = 32,
            BackColor = Color.Transparent,
        };
        rozetHost.Controls.Add(_detayDurumRozet);
        _detayPanel.Controls.Add(_detayGovde);
        _detayPanel.Controls.Add(rozetHost);
        _detayPanel.Controls.Add(_detayBaslik);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 268,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(0, 8, 0, 0),
        };
        var btnDuzenle = new SecondaryButton { Text = "Daireyi Düzenle", Width = 210 };
        btnDuzenle.Click += (_, _) => DaireDuzenle();
        var btnSil = new SecondaryButton { Text = "Daireyi Sil", Width = 210 };
        btnSil.Click += (_, _) => DaireSil();
        var btnYerlestir = new PrimaryButton { Text = "Personel Yerleştir", Width = 210 };
        btnYerlestir.Click += (_, _) => Yerlestir();
        var btnCikis = new SecondaryButton { Text = "Çıkış Kaydet", Width = 210 };
        btnCikis.Click += (_, _) => Cikis();
        var btnTransfer = new SecondaryButton { Text = "Transfer", Width = 210 };
        btnTransfer.Click += (_, _) => Transfer();
        foreach (var b in new Control[] { btnDuzenle, btnSil, btnYerlestir, btnCikis, btnTransfer })
        {
            b.Margin = new Padding(0, 0, 0, 8);
            actions.Controls.Add(b);
        }
        right.Controls.Add(actions);
        right.Controls.Add(_detayPanel);
        split2.Panel2.Controls.Add(right);

        split.Panel2.Controls.Add(split2);
        body.Controls.Add(split);
        Controls.Add(body);
        Controls.Add(header);

        YenileBolgeler();
    }

    private void BlokCiz(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        e.DrawBackground();
        var selected = (e.State & DrawItemState.Selected) != 0;
        var bg = selected ? AppTheme.SelectedRow : AppTheme.Content;
        using (var brush = new SolidBrush(bg))
            e.Graphics.FillRectangle(brush, e.Bounds);
        if (selected)
        {
            using var accent = new SolidBrush(AppTheme.ActionGreen);
            e.Graphics.FillRectangle(accent, e.Bounds.X, e.Bounds.Y + 4, 4, e.Bounds.Height - 8);
        }
        var text = _bloklar.Items[e.Index]?.ToString() ?? "";
        TextRenderer.DrawText(e.Graphics, text, AppTheme.FontBody,
            new Rectangle(e.Bounds.X + 14, e.Bounds.Y, e.Bounds.Width - 18, e.Bounds.Height),
            AppTheme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
    }

    private void YenileBolgeler()
    {
        var secili = (_bolge.SelectedItem as BolgeItem)?.Id;
        _bolge.Items.Clear();
        foreach (var b in _shell.App.Store.Depo.Bolgeler.OrderBy(x => x.Ad))
            _bolge.Items.Add(new BolgeItem(b.BolgeId, b.Ad));
        if (_bolge.Items.Count == 0)
        {
            YenileBloklar();
            return;
        }
        if (secili is not null)
        {
            for (var i = 0; i < _bolge.Items.Count; i++)
                if (((BolgeItem)_bolge.Items[i]!).Id == secili) { _bolge.SelectedIndex = i; break; }
        }
        if (_bolge.SelectedIndex < 0) _bolge.SelectedIndex = 0;
    }

    private void YenileBloklar()
    {
        _bloklar.Items.Clear();
        var bolgeId = (_bolge.SelectedItem as BolgeItem)?.Id;
        if (bolgeId is null) { YenileDaireler(); return; }
        foreach (var b in _shell.App.Store.Depo.Bloklar.Where(x => x.BolgeId == bolgeId).OrderBy(x => x.Ad))
            _bloklar.Items.Add(new BlokItem(b.BlokId, b.Ad));
        if (_bloklar.Items.Count > 0) _bloklar.SelectedIndex = 0;
        else
        {
            _seciliBlokId = null;
            YenileDaireler();
        }
    }

    private void YenileDaireler()
    {
        _daireler.Rows.Clear();
        _kartlar.Controls.Clear();
        _daireler.Visible = !_kartModu;
        _kartlar.Visible = _kartModu;

        if (_seciliBlokId is null)
        {
            GuncelleDetay();
            return;
        }

        var liste = _shell.App.Store.Depo.Daireler.Where(d => d.BlokId == _seciliBlokId)
            .OrderBy(d => d.Kat ?? 999).ThenBy(d => d.KapiNo).ToList();

        foreach (var d in liste)
        {
            if (_kartModu)
                _kartlar.Controls.Add(OlusturKart(d));
            else
            {
                _daireler.Rows.Add(d.DaireId, d.KapiNo, d.Kat?.ToString() ?? "—", d.OdaSayisi ?? "—",
                    d.BrutAlanM2?.ToString("0.##") ?? "—",
                    UiHelpers.KonutTurMetni(d.KonutTuru), UiHelpers.DaireDurumMetni(d.Durum));
            }
        }
        GuncelleDetay();
    }

    private Panel OlusturKart(Daire d)
    {
        var (bg, accent, fg) = UiHelpers.KonutTurRenk(d.KonutTuru);
        var (durumBg, durumFg) = DurumRozet(d.Durum);
        var daireId = d.DaireId;

        var card = new Panel
        {
            Width = 176,
            Height = 132,
            Margin = new Padding(8),
            BackColor = bg,
            Padding = new Padding(12, 10, 12, 10),
            Tag = daireId,
            Cursor = Cursors.Hand,
        };
        card.Paint += (_, e) =>
        {
            var secili = string.Equals(daireId, _seciliDaireId, StringComparison.Ordinal);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, card.Width - 1, card.Height - 1);
            using var pen = new Pen(secili ? accent : Color.FromArgb(90, accent), secili ? 2.4f : 1.2f);
            e.Graphics.DrawRectangle(pen, rect);
            using var bar = new SolidBrush(accent);
            e.Graphics.FillRectangle(bar, 0, 0, 6, card.Height);
        };

        var kapi = new Label
        {
            Text = $"Kapı {d.KapiNo}",
            Font = new Font("Segoe UI Semibold", 12f, FontStyle.Bold),
            ForeColor = fg,
            BackColor = bg,
            AutoSize = false,
            Location = new Point(14, 8),
            Size = new Size(148, 24),
        };
        var kat = new Label
        {
            Text = d.Kat is null ? "Kat —" : (d.Bodrum ? $"Bodrum / Kat {d.Kat}" : $"Kat {d.Kat}"),
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.SecondaryText,
            BackColor = bg,
            AutoSize = false,
            Location = new Point(14, 34),
            Size = new Size(148, 18),
        };
        var meta = new Label
        {
            Text = string.Join(" · ", new[]
            {
                string.IsNullOrWhiteSpace(d.OdaSayisi) ? null : d.OdaSayisi,
                d.BrutAlanM2 is null ? null : $"{d.BrutAlanM2:0.#} m²",
            }.Where(x => x is not null)),
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.SecondaryText,
            BackColor = bg,
            AutoSize = false,
            Location = new Point(14, 52),
            Size = new Size(148, 18),
        };
        var turChip = new Label
        {
            Text = UiHelpers.KonutTurKisa(d.KonutTuru),
            Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = accent,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(14, 78),
            Size = new Size(72, 22),
        };
        var badge = new Label
        {
            Text = UiHelpers.DaireDurumMetni(d.Durum),
            Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold),
            ForeColor = durumFg,
            BackColor = durumBg,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(92, 78),
            Size = new Size(68, 22),
        };

        void Sec()
        {
            _seciliDaireId = d.DaireId;
            GuncelleDetay();
            YenileKartSecim();
        }
        void Duzenle()
        {
            _seciliDaireId = d.DaireId;
            DaireDuzenle();
        }

        foreach (Control c in new Control[] { kapi, kat, meta, turChip, badge })
        {
            c.Click += (_, _) => Sec();
            c.DoubleClick += (_, _) => Duzenle();
            c.Cursor = Cursors.Hand;
            card.Controls.Add(c);
        }
        card.Click += (_, _) => Sec();
        card.DoubleClick += (_, _) => Duzenle();
        return card;
    }

    private static (Color Bg, Color Fg) DurumRozet(DaireDurumu durum) =>
        durum switch
        {
            DaireDurumu.Tahsisli => (Color.FromArgb(20, 90, 58), Color.White),
            DaireDurumu.Bakimda => (Color.FromArgb(138, 90, 18), Color.White),
            DaireDurumu.Kapali => (Color.FromArgb(90, 98, 94), Color.White),
            _ => (Color.White, Color.FromArgb(40, 70, 55)),
        };

    private void YenileKartSecim()
    {
        if (!_kartModu) return;
        foreach (Control c in _kartlar.Controls)
        {
            if (c is not Panel card || card.Tag is not string id) continue;
            var d = _shell.App.Store.Depo.Daireler.FirstOrDefault(x => x.DaireId == id);
            if (d is null) continue;
            var (bg, _, _) = UiHelpers.KonutTurRenk(d.KonutTuru);
            card.BackColor = bg;
            card.Invalidate();
        }
    }

    private void GuncelleDetay()
    {
        if (_seciliDaireId is null)
        {
            _detayBaslik.Text = "Daire detayı";
            _detayDurumRozet.Visible = false;
            _detayGovde.Text = "Soldan bir daire seçin veya yeni daire ekleyin.";
            _detayPanel.BackColor = AppTheme.Content;
            _detayBaslik.BackColor = AppTheme.Content;
            _detayBaslik.ForeColor = AppTheme.PrimaryDark;
            _detayGovde.BackColor = AppTheme.Content;
            if (_detayDurumRozet.Parent is Panel bosHost)
                bosHost.BackColor = AppTheme.Content;
            return;
        }

        var d = _shell.App.Store.Depo.Daireler.FirstOrDefault(x => x.DaireId == _seciliDaireId);
        if (d is null) return;

        var tahsis = _shell.App.Store.Depo.Tahsisler.FirstOrDefault(t => t.DaireId == d.DaireId && t.Durum == TahsisDurumu.Aktif);
        var oturum = tahsis is null ? null
            : _shell.App.Store.Depo.Oturumlar.FirstOrDefault(o => o.TahsisId == tahsis.TahsisId && o.Durum == OturumDurumu.Aktif);
        var personel = tahsis is null ? null
            : _shell.App.Store.Depo.Personeller.FirstOrDefault(p => p.PersonelId == tahsis.PersonelId);

        var (turBg, turAccent, turFg) = UiHelpers.KonutTurRenk(d.KonutTuru);
        _detayBaslik.Text = $"Kapı {d.KapiNo}";
        _detayBaslik.ForeColor = turFg;
        _detayDurumRozet.Visible = true;
        _detayDurumRozet.Text = UiHelpers.KonutTurKisa(d.KonutTuru);
        _detayDurumRozet.BackColor = turAccent;
        _detayDurumRozet.ForeColor = Color.White;
        _detayDurumRozet.Width = 88;
        _detayPanel.BackColor = turBg;
        _detayBaslik.BackColor = turBg;
        _detayGovde.BackColor = turBg;
        if (_detayDurumRozet.Parent is Panel rozetHost)
            rozetHost.BackColor = turBg;

        var satirlar = new List<string>
        {
            $"Kat: {(d.Kat is null ? "—" : d.Kat.ToString())}",
            $"Oda: {d.OdaSayisi ?? "—"}",
            $"Alan: {(d.BrutAlanM2 is null ? "—" : $"{d.BrutAlanM2:0.##} m²")}",
            $"Tür: {UiHelpers.KonutTurMetni(d.KonutTuru)}",
        };
        if (d.Bodrum) satirlar.Add("Bodrum: Evet");
        satirlar.Add("");
        if (personel is null)
            satirlar.Add("Yerleşik personel yok.");
        else
        {
            satirlar.Add($"Personel: {personel.AdSoyad}");
            satirlar.Add($"Sicil: {personel.SicilNo}");
            var beyan = _shell.App.Store.Depo.Basvurular
                .Where(b => b.PersonelId == personel.PersonelId && b.Durum != BasvuruDurumu.Iptal)
                .OrderByDescending(b => b.DegerlendirmeYili)
                .ThenByDescending(b => b.BeyannameTarihi)
                .FirstOrDefault();
            var cep = string.IsNullOrWhiteSpace(beyan?.CepTelefonu) ? null : beyan!.CepTelefonu;
            var isTel = string.IsNullOrWhiteSpace(beyan?.IsTelefonu) ? null : beyan!.IsTelefonu;
            var tel = string.IsNullOrWhiteSpace(beyan?.Telefon) ? null : beyan!.Telefon;
            var adres = string.IsNullOrWhiteSpace(beyan?.EvAdresi) ? null : beyan!.EvAdresi;
            satirlar.Add($"Cep: {cep ?? "—"}");
            if (isTel is not null) satirlar.Add($"İş tel: {isTel}");
            if (tel is not null && tel != cep) satirlar.Add($"Telefon: {tel}");
            if (adres is not null) satirlar.Add($"Adres: {adres}");
            if (beyan is null)
                satirlar.Add("İletişim: beyanname kaydı yok");
            satirlar.Add($"Tahsis: {tahsis!.TahsisTarihi:dd.MM.yyyy}");
            satirlar.Add($"Giriş: {oturum?.GirisTarihi.ToString("dd.MM.yyyy") ?? "—"}");
            var planlanan = _shell.App.Lojman.PlanlananCikisGetirVeyaDoldur(tahsis, oturum);
            satirlar.Add($"Planlanan çıkış (5 yıl): {planlanan:dd.MM.yyyy}");
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            if (planlanan < bugun)
                satirlar.Add("Azami 5 yıllık oturma süresi dolmuş — çıkış kaydı alın.");
            else if (planlanan <= bugun.AddMonths(3))
                satirlar.Add($"Azami süre yaklaşıyor ({(planlanan.ToDateTime(TimeOnly.MinValue) - DateTime.Today).Days} gün).");
        }

        _detayGovde.Text = string.Join("\n", satirlar);
    }

    private void BolgeEkle()
    {
        var ad = Prompt("Bölge adı");
        if (ad is null) return;
        _shell.App.Lojman.BolgeEkle(ad);
        _shell.ShowToastSuccess("Bölge eklendi.");
        YenileBolgeler();
    }

    private void BlokEkle()
    {
        var bolgeId = (_bolge.SelectedItem as BolgeItem)?.Id;
        if (bolgeId is null)
        {
            _shell.ShowToastInfo("Önce bölge ekleyin.");
            return;
        }
        var ad = Prompt("Blok adı");
        if (ad is null) return;
        _shell.App.Lojman.BlokEkle(bolgeId, ad);
        _shell.ShowToastSuccess("Blok eklendi.");
        YenileBloklar();
    }

    private void DaireEkle()
    {
        if (_seciliBlokId is null)
        {
            _shell.ShowToastInfo("Önce blok seçin.");
            return;
        }
        if (!DaireFormu("Yeni daire", null, out var sonuc)) return;
        _shell.App.Lojman.DaireEkle(_seciliBlokId, sonuc.KapiNo, sonuc.Tur, sonuc.Oda, sonuc.Alan, sonuc.Kat, sonuc.Bodrum);
        _shell.ShowToastSuccess("Daire eklendi.");
        YenileDaireler();
    }

    private void DaireDuzenle()
    {
        if (_seciliDaireId is null)
        {
            _shell.ShowToastInfo("Önce daire seçin.");
            return;
        }
        var d = _shell.App.Store.Depo.Daireler.FirstOrDefault(x => x.DaireId == _seciliDaireId);
        if (d is null) return;
        if (!DaireFormu("Daireyi düzenle", d, out var sonuc)) return;
        _shell.App.Lojman.DaireGuncelle(d.DaireId, sonuc.KapiNo, sonuc.Tur, sonuc.Oda, sonuc.Alan, sonuc.Kat, sonuc.Bodrum);
        _shell.ShowToastSuccess("Daire güncellendi.");
        YenileDaireler();
    }

    private void DaireSil()
    {
        if (_seciliDaireId is null)
        {
            _shell.ShowToastInfo("Önce daire seçin.");
            return;
        }
        var d = _shell.App.Store.Depo.Daireler.FirstOrDefault(x => x.DaireId == _seciliDaireId);
        if (d is null) return;

        var onay = MessageBox.Show(_shell,
            $"Kapı {d.KapiNo} silinsin mi?\nBu işlem geri alınamaz.",
            "Daire sil",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);
        if (onay != DialogResult.Yes) return;

        try
        {
            _shell.App.Lojman.DaireSil(d.DaireId);
            _seciliDaireId = null;
            YenileDaireler();
            _shell.ShowToastSuccess("Daire silindi.");
        }
        catch (Exception ex)
        {
            _shell.ShowToastError(ex.Message);
        }
    }

    private void BlokSil()
    {
        if (_seciliBlokId is null || _bloklar.SelectedItem is not BlokItem bi)
        {
            _shell.ShowToastInfo("Önce blok seçin.");
            return;
        }

        var onay = MessageBox.Show(_shell,
            $"“{bi.Ad}” silinsin mi?\nBlokta daire varsa silinmez.",
            "Blok sil",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);
        if (onay != DialogResult.Yes) return;

        try
        {
            _shell.App.Lojman.BlokSil(bi.Id);
            _seciliBlokId = null;
            _seciliDaireId = null;
            YenileBloklar();
            _shell.ShowToastSuccess("Blok silindi.");
        }
        catch (Exception ex)
        {
            _shell.ShowToastError(ex.Message);
        }
    }

    private bool DaireFormu(string baslik, Daire? mevcut, out DaireFormSonuc sonuc)
    {
        sonuc = default!;
        using var dlg = new Form
        {
            Text = baslik,
            ClientSize = new Size(440, 460),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = AppTheme.Content,
        };

        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 64,
            Padding = new Padding(16, 10, 16, 12),
            BackColor = AppTheme.Content,
        };
        var ok = new PrimaryButton { Text = mevcut is null ? "Ekle" : "Kaydet", Width = 120 };
        var iptal = new SecondaryButton { Text = "İptal", Width = 100 };
        iptal.Click += (_, _) => { dlg.DialogResult = DialogResult.Cancel; dlg.Close(); };
        void PlaceFooter()
        {
            ok.Location = new Point(footer.ClientSize.Width - ok.Width - iptal.Width - 28, 12);
            iptal.Location = new Point(footer.ClientSize.Width - iptal.Width - 16, 12);
        }
        footer.Resize += (_, _) => PlaceFooter();
        footer.Controls.Add(ok);
        footer.Controls.Add(iptal);
        PlaceFooter();

        var body = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16, 12, 16, 4),
            AutoScroll = true,
        };
        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Width = 400,
        };

        var fKapi = FormField.TextInput("Kapı no", out var kapi, 380);
        var row1 = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 4) };
        var fKat = FormField.Numeric("Kat", out var kat, 160, 50);
        kat.Minimum = -5;
        kat.Value = mevcut?.Kat ?? 0;
        var fOda = FormField.TextInput("Oda (örn. 3+1)", out var oda, 200);
        row1.Controls.Add(fKat);
        row1.Controls.Add(fOda);

        var row2 = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 4) };
        var fAlan = FormField.Numeric("Brüt alan m²", out var alan, 180, 10000);
        alan.DecimalPlaces = 1;
        alan.Increment = 0.5m;
        if (mevcut?.BrutAlanM2 is decimal m2)
            alan.Value = Math.Clamp(m2, alan.Minimum, alan.Maximum);
        var fTur = FormField.Combo("Konut türü", out var tur, 200);
        foreach (KonutTuru t in Enum.GetValues<KonutTuru>())
            tur.Items.Add(new TurItem(t, UiHelpers.KonutTurMetni(t)));
        tur.SelectedIndex = 0;
        row2.Controls.Add(fAlan);
        row2.Controls.Add(fTur);

        var bodrum = new CheckBox
        {
            Text = "Bodrum kat",
            Font = AppTheme.FontBody,
            ForeColor = AppTheme.Text,
            AutoSize = true,
            Margin = new Padding(4, 8, 0, 8),
            Checked = mevcut?.Bodrum ?? false,
        };

        if (mevcut is not null)
        {
            kapi.Text = mevcut.KapiNo;
            oda.Text = mevcut.OdaSayisi ?? "";
            for (var i = 0; i < tur.Items.Count; i++)
            {
                if (tur.Items[i] is TurItem ti && ti.Tur == mevcut.KonutTuru)
                {
                    tur.SelectedIndex = i;
                    break;
                }
            }
        }

        stack.Controls.Add(fKapi);
        stack.Controls.Add(row1);
        stack.Controls.Add(row2);
        stack.Controls.Add(bodrum);
        body.Controls.Add(stack);
        dlg.Controls.Add(body);
        dlg.Controls.Add(footer);
        dlg.AcceptButton = ok;
        dlg.CancelButton = iptal;

        DaireFormSonuc? kayit = null;
        ok.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(kapi.Text))
            {
                MessageBox.Show(dlg, "Kapı no girin.", "Eksik", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (tur.SelectedItem is not TurItem ti)
            {
                MessageBox.Show(dlg, "Konut türü seçin.", "Eksik", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            kayit = new DaireFormSonuc(
                kapi.Text.Trim(),
                (int)kat.Value,
                string.IsNullOrWhiteSpace(oda.Text) ? null : oda.Text.Trim(),
                alan.Value <= 0 ? null : alan.Value,
                ti.Tur,
                bodrum.Checked);
            dlg.DialogResult = DialogResult.OK;
            dlg.Close();
        };

        if (dlg.ShowDialog(_shell) != DialogResult.OK || kayit is null)
            return false;
        sonuc = kayit;
        return true;
    }

    private void TopluDaire()
    {
        if (_seciliBlokId is null)
        {
            _shell.ShowToastInfo("Önce blok seçin.");
            return;
        }
        using var dlg = new Form
        {
            Text = "Toplu Daire Oluştur",
            ClientSize = new Size(440, 420),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = AppTheme.Content,
        };

        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 64,
            Padding = new Padding(16, 10, 16, 12),
            BackColor = AppTheme.Content,
        };
        var ok = new PrimaryButton { Text = "Oluştur", Width = 120 };
        var iptal = new SecondaryButton { Text = "İptal", Width = 100 };
        iptal.Click += (_, _) => { dlg.DialogResult = DialogResult.Cancel; dlg.Close(); };
        void PlaceFooterButtons()
        {
            ok.Location = new Point(footer.ClientSize.Width - ok.Width - iptal.Width - 28, 12);
            iptal.Location = new Point(footer.ClientSize.Width - iptal.Width - 16, 12);
        }
        footer.Resize += (_, _) => PlaceFooterButtons();
        footer.Controls.Add(ok);
        footer.Controls.Add(iptal);
        PlaceFooterButtons();

        var body = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16, 12, 16, 4),
            AutoScroll = true,
        };
        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Width = 400,
        };

        var row1 = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 4) };
        var fBas = FormField.Numeric("Başlangıç kapı no", out var bas, 180, 9999);
        var fAdet = FormField.Numeric("Adet", out var adet, 140, 200);
        bas.Value = 1;
        adet.Value = 4;
        row1.Controls.Add(fBas);
        row1.Controls.Add(fAdet);

        var row2 = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 4) };
        var fKat = FormField.Numeric("Kat", out var kat, 140, 50);
        kat.Minimum = -5;
        kat.Value = 0;
        var fOda = FormField.TextInput("Oda (opsiyonel)", out var oda, 200);
        row2.Controls.Add(fKat);
        row2.Controls.Add(fOda);

        var fAlan = FormField.Numeric("Brüt alan m² (opsiyonel)", out var alan, 220, 10000);
        alan.DecimalPlaces = 1;

        stack.Controls.Add(row1);
        stack.Controls.Add(row2);
        stack.Controls.Add(fAlan);
        body.Controls.Add(stack);

        // Dock: önce Fill, sonra Bottom → footer altta kalır
        dlg.Controls.Add(body);
        dlg.Controls.Add(footer);
        dlg.AcceptButton = ok;
        dlg.CancelButton = iptal;

        ok.Click += (_, _) =>
        {
            if (adet.Value < 1)
            {
                MessageBox.Show(dlg, "Adet en az 1 olmalı.", "Eksik", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            for (var i = 0; i < (int)adet.Value; i++)
            {
                _shell.App.Lojman.DaireEkle(
                    _seciliBlokId,
                    ((int)bas.Value + i).ToString(),
                    KonutTuru.SiraTahsisli,
                    string.IsNullOrWhiteSpace(oda.Text) ? null : oda.Text.Trim(),
                    alan.Value <= 0 ? null : alan.Value,
                    (int)kat.Value);
            }
            dlg.DialogResult = DialogResult.OK;
            dlg.Close();
        };

        if (dlg.ShowDialog(_shell) == DialogResult.OK)
        {
            YenileDaireler();
            _shell.ShowToastSuccess("Daireler oluşturuldu.");
        }
    }

    private void Yerlestir()
    {
        if (_seciliDaireId is null) return;
        var daire = _shell.App.Store.Depo.Daireler.FirstOrDefault(d => d.DaireId == _seciliDaireId);
        if (daire is null) return;

        using var dlg = new Form
        {
            Text = "Lojman Tahsisi",
            ClientSize = new Size(480, 560),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = AppTheme.Content,
            Font = AppTheme.FontBody,
        };

        var secilen = daire.KonutTuru;
        var lblTur = new Label
        {
            Text = "Tahsis türü",
            AutoSize = true,
            Location = new Point(16, 10),
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.SecondaryText,
        };
        var turSatir = new FlowLayoutPanel
        {
            Location = new Point(16, 30),
            Size = new Size(448, 46),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = AppTheme.Content,
        };
        var lblListe = new Label
        {
            Text = "Kayıtlı personel (sıra başvurusu şart değil)",
            AutoSize = true,
            Location = new Point(16, 84),
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.SecondaryText,
        };
        var list = new ListBox
        {
            Location = new Point(16, 106),
            Size = new Size(448, 140),
            Font = AppTheme.FontBody,
        };
        foreach (var p in _shell.App.Store.Depo.Personeller.OrderBy(x => x.AdSoyad))
            list.Items.Add(new PersonelItem(p.PersonelId, $"{p.SicilNo} — {p.AdSoyad}"));

        var lblYeni = new Label
        {
            Text = "Listede yoksa buraya yazın (müdür, görev / hizmet / özel tahsis)",
            AutoSize = true,
            Location = new Point(16, 256),
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.SecondaryText,
        };
        var lblSicil = new Label { Text = "Sicil", AutoSize = true, Location = new Point(16, 278), Font = AppTheme.FontSmall };
        var sicil = new TextBox { Location = new Point(16, 298), Width = 140, Font = AppTheme.FontBody };
        var lblAd = new Label { Text = "Ad Soyad", AutoSize = true, Location = new Point(168, 278), Font = AppTheme.FontSmall };
        var ad = new TextBox { Location = new Point(168, 298), Width = 296, Font = AppTheme.FontBody };
        sicil.TextChanged += (_, _) => { if (!string.IsNullOrWhiteSpace(sicil.Text)) list.ClearSelected(); };
        ad.TextChanged += (_, _) => { if (!string.IsNullOrWhiteSpace(ad.Text)) list.ClearSelected(); };

        var lblGiris = new Label
        {
            Text = "Giriş / tahsis tarihi",
            AutoSize = true,
            Location = new Point(16, 340),
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.SecondaryText,
        };
        var dpGiris = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            Location = new Point(16, 360),
            Width = 160,
            Value = DateTime.Today,
        };
        var lblCikis = new Label
        {
            Text = "Planlanan çıkış",
            AutoSize = true,
            Location = new Point(200, 340),
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.SecondaryText,
        };
        var dpCikis = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            Location = new Point(200, 360),
            Width = 160,
            Value = DateTime.Today.AddYears(Constants.Madde9OncekiOturmaYilSiniri),
        };
        var not = new Label
        {
            AutoSize = false,
            Location = new Point(16, 400),
            Size = new Size(448, 52),
            Font = AppTheme.FontSmall,
            Padding = new Padding(8, 6, 8, 6),
        };

        bool SiraMi() => secilen == KonutTuru.SiraTahsisli;
        var cikisElle = false;
        var cipsler = new List<Panel>();
        void CipsCiz()
        {
            foreach (var chip in cipsler)
            {
                var t = (KonutTuru)chip.Tag!;
                var (bg, accent, fg) = UiHelpers.KonutTurRenk(t);
                chip.BackColor = t == secilen ? accent : bg;
                if (chip.Controls[0] is Label l)
                {
                    l.ForeColor = t == secilen ? Color.White : fg;
                    l.BackColor = chip.BackColor;
                }
            }
            var (nBg, _, nFg) = UiHelpers.KonutTurRenk(secilen);
            not.BackColor = nBg;
            not.ForeColor = nFg;
        }
        void NotuYaz()
        {
            not.Text = SiraMi()
                ? "Sıra tahsisli konutta azami oturma süresi 5 yıldır (Yön. Madde 9/4)."
                : "Görev, hizmet ve özel tahsiste 5 yıl kuralı uygulanmaz. Süre göreve veya karara göre değiştirilebilir.";
            lblCikis.Text = SiraMi() ? "Planlanan çıkış (giriş + 5 yıl)" : "Planlanan çıkış (isteğe bağlı)";
            CipsCiz();
        }
        void CikisSenkron()
        {
            if (cikisElle || !SiraMi()) return;
            dpCikis.Value = dpGiris.Value.Date.AddYears(Constants.Madde9OncekiOturmaYilSiniri);
        }
        foreach (KonutTuru t in new[] { KonutTuru.SiraTahsisli, KonutTuru.GorevTahsisli, KonutTuru.HizmetTahsisli, KonutTuru.OzelTahsisli })
        {
            var chip = new Panel
            {
                Width = 106,
                Height = 40,
                Margin = new Padding(0, 0, 8, 0),
                Cursor = Cursors.Hand,
                Tag = t,
            };
            var yazi = new Label
            {
                Text = UiHelpers.KonutTurKisa(t),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand,
            };
            void SecTur(KonutTuru tur) 
            {
                secilen = tur;
                cikisElle = false;
                CikisSenkron();
                NotuYaz();
            }
            var bu = t;
            chip.Click += (_, _) => SecTur(bu);
            yazi.Click += (_, _) => SecTur(bu);
            chip.Controls.Add(yazi);
            cipsler.Add(chip);
            turSatir.Controls.Add(chip);
        }
        dpGiris.ValueChanged += (_, _) => CikisSenkron();
        dpCikis.ValueChanged += (_, _) =>
        {
            if (!SiraMi()) { cikisElle = true; return; }
            var beklenen = dpGiris.Value.Date.AddYears(Constants.Madde9OncekiOturmaYilSiniri);
            if (dpCikis.Value.Date != beklenen) cikisElle = true;
        };
        NotuYaz();

        var ok = new PrimaryButton { Text = "Tahsis Et", Location = new Point(16, 500), Width = 160 };
        ok.Click += (_, _) =>
        {
            try
            {
                string personelId;
                var yeniSicil = sicil.Text.Trim();
                var yeniAd = ad.Text.Trim();
                if (yeniSicil.Length > 0 || yeniAd.Length > 0)
                {
                    if (yeniSicil.Length == 0 || yeniAd.Length == 0)
                    {
                        MessageBox.Show(dlg, "Yeni personel için sicil ve ad soyad birlikte girin.", "Eksik",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    var mevcut = _shell.App.Store.Depo.Personeller.FirstOrDefault(p =>
                        p.SicilNo.Trim().Equals(yeniSicil, StringComparison.OrdinalIgnoreCase));
                    personelId = mevcut?.PersonelId
                        ?? _shell.App.Basvurular.PersonelEkle(yeniSicil, yeniAd).PersonelId;
                }
                else if (list.SelectedItem is PersonelItem pi)
                {
                    personelId = pi.Id;
                }
                else
                {
                    MessageBox.Show(dlg, "Listeden personel seçin veya sicil ve ad soyad yazın.", "Personel",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var secilenTur = secilen;
                var giris = DateOnly.FromDateTime(dpGiris.Value.Date);
                var cikis = DateOnly.FromDateTime(dpCikis.Value.Date);
                if (cikis <= giris)
                {
                    MessageBox.Show(dlg, "Planlanan çıkış, giriş tarihinden sonra olmalı.", "Tarih",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var sira = secilenTur == KonutTuru.SiraTahsisli;
                var t = _shell.App.Lojman.TahsisEt(
                    _seciliDaireId, personelId, giris,
                    planlananCikis: cikis,
                    konutTuru: secilenTur,
                    besYilVarsayilan: sira);
                _shell.App.Lojman.GirisKaydet(t.TahsisId, giris, cikis);
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(dlg, ex.Message, "İşlem", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        dlg.Controls.AddRange(new Control[]
        {
            lblTur, turSatir, lblListe, list, lblYeni, lblSicil, sicil, lblAd, ad,
            lblGiris, dpGiris, lblCikis, dpCikis, not, ok
        });
        dlg.AcceptButton = ok;

        if (dlg.ShowDialog(_shell) == DialogResult.OK)
        {
            YenileDaireler();
            _shell.ShowToastSuccess("Yerleştirme kaydedildi.");
        }
    }

    private void Cikis()
    {
        if (_seciliDaireId is null) return;
        var tahsis = _shell.App.Store.Depo.Tahsisler.FirstOrDefault(t => t.DaireId == _seciliDaireId && t.Durum == TahsisDurumu.Aktif);
        var oturum = tahsis is null ? null
            : _shell.App.Store.Depo.Oturumlar.FirstOrDefault(o => o.TahsisId == tahsis.TahsisId && o.Durum == OturumDurumu.Aktif);
        if (oturum is null || tahsis is null)
        {
            _shell.ShowToastInfo("Aktif oturum yok.");
            return;
        }

        var planlanan = _shell.App.Lojman.PlanlananCikisGetirVeyaDoldur(tahsis, oturum);
        using var dlg = new Form
        {
            Text = "Çıkış Kaydı",
            ClientSize = new Size(360, 180),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = AppTheme.Content,
        };
        var lbl = new Label
        {
            Text = $"Planlanan çıkış: {planlanan:dd.MM.yyyy}\nFiili çıkış tarihini seçin:",
            AutoSize = false,
            Location = new Point(16, 12),
            Size = new Size(320, 48),
            Font = AppTheme.FontBody,
        };
        var dp = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            Location = new Point(16, 68),
            Width = 160,
            Value = planlanan.ToDateTime(TimeOnly.MinValue),
        };
        var ok = new PrimaryButton { Text = "Çıkış Kaydet", Location = new Point(200, 120), Width = 140 };
        ok.Click += (_, _) =>
        {
            dlg.DialogResult = DialogResult.OK;
            dlg.Close();
        };
        dlg.Controls.Add(lbl);
        dlg.Controls.Add(dp);
        dlg.Controls.Add(ok);
        dlg.AcceptButton = ok;
        if (dlg.ShowDialog(_shell) != DialogResult.OK) return;

        try
        {
            _shell.App.Lojman.CikisKaydet(oturum.OturumId, DateOnly.FromDateTime(dp.Value.Date));
            YenileDaireler();
            _shell.ShowToastSuccess("Çıkış kaydedildi.");
        }
        catch (Exception ex)
        {
            _shell.ShowToastError(ex.Message);
        }
    }

    private void Transfer()
    {
        if (_seciliDaireId is null) return;
        var tahsis = _shell.App.Store.Depo.Tahsisler.FirstOrDefault(t => t.DaireId == _seciliDaireId && t.Durum == TahsisDurumu.Aktif);
        if (tahsis is null)
        {
            _shell.ShowToastInfo("Aktif tahsis yok.");
            return;
        }
        var boslar = _shell.App.Lojman.BosDaireler().Where(d => d.DaireId != _seciliDaireId).ToList();
        if (boslar.Count == 0)
        {
            _shell.ShowToastInfo("Boş daire yok.");
            return;
        }
        using var dlg = new Form
        {
            Text = "Hedef Daire",
            ClientSize = new Size(380, 340),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = AppTheme.Content,
        };
        var list = new ListBox { Dock = DockStyle.Fill };
        foreach (var d in boslar)
            list.Items.Add(new DaireItem(d.DaireId, $"Kapı {d.KapiNo} · Kat {d.Kat?.ToString() ?? "—"} ({UiHelpers.KonutTurMetni(d.KonutTuru)})"));
        var ok = new PrimaryButton { Text = "Transfer Et", Dock = DockStyle.Bottom, Height = 42 };
        ok.Click += (_, _) =>
        {
            if (list.SelectedItem is not DaireItem di) return;
            try
            {
                var oturum = _shell.App.Store.Depo.Oturumlar.FirstOrDefault(o => o.TahsisId == tahsis.TahsisId && o.Durum == OturumDurumu.Aktif);
                if (oturum is not null)
                    _shell.App.Lojman.CikisKaydet(oturum.OturumId, DateOnly.FromDateTime(DateTime.Today));
                var bugun = DateOnly.FromDateTime(DateTime.Today);
                var t = _shell.App.Lojman.TahsisEt(di.Id, tahsis.PersonelId, bugun);
                _shell.App.Lojman.GirisKaydet(t.TahsisId, bugun);
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(dlg, ex.Message, "İşlem", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        dlg.Controls.Add(list);
        dlg.Controls.Add(ok);
        if (dlg.ShowDialog(_shell) == DialogResult.OK)
        {
            YenileDaireler();
            _shell.ShowToastSuccess("Transfer tamamlandı.");
        }
    }

    private string? Prompt(string label)
    {
        using var dlg = new Form
        {
            Text = label,
            ClientSize = new Size(380, 160),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = AppTheme.Content,
            Padding = new Padding(12),
        };
        var f = FormField.TextInput(label, out var tb, 320);
        f.Location = new Point(16, 12);
        var ok = new PrimaryButton { Text = "Tamam", Left = 16, Top = 100 };
        dlg.Controls.Add(f);
        dlg.Controls.Add(ok);
        dlg.AcceptButton = ok;
        ok.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(tb.Text)) return;
            dlg.DialogResult = DialogResult.OK;
            dlg.Close();
        };
        return dlg.ShowDialog(_shell) == DialogResult.OK ? tb.Text.Trim() : null;
    }

    private sealed record DaireFormSonuc(string KapiNo, int? Kat, string? Oda, decimal? Alan, KonutTuru Tur, bool Bodrum);
    private sealed record TurItem(KonutTuru Tur, string Text)
    {
        public override string ToString() => Text;
    }
    private sealed record BolgeItem(string Id, string Ad)
    {
        public override string ToString() => Ad;
    }
    private sealed record BlokItem(string Id, string Ad)
    {
        public override string ToString() => Ad;
    }
    private sealed record PersonelItem(string Id, string Text)
    {
        public override string ToString() => Text;
    }
    private sealed record DaireItem(string Id, string Text)
    {
        public override string ToString() => Text;
    }
}
