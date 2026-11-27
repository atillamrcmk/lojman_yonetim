using Lojman.Application.Services;
using Lojman.Desktop.Controls;
using Lojman.Desktop.Shell;
using Lojman.Desktop.Theme;
using Lojman.Desktop.Ui;
using Lojman.Domain.Models;

namespace Lojman.Desktop.Pages;

public sealed class YeniBasvuruDialog : Form
{
    private readonly AppShell _shell;
    private readonly UygulamaServisi _app;
    private readonly TextBox _arama;
    private readonly StyledDataGridView _grid;
    private readonly TextBox _sicil;
    private readonly TextBox _ad;
    private readonly NumericUpDown _yil;
    private readonly DateTimePicker _ilkBasvuru;
    private readonly DateTimePicker _beyanname;
    private readonly System.Windows.Forms.Timer _aramaTimer;
    private Personel? _secili;
    private bool _yukleniyor;

    public string? OlusturulanBasvuruId { get; private set; }

    public YeniBasvuruDialog(AppShell shell)
    {
        _shell = shell;
        _app = shell.App;
        Text = "Yeni Başvuru";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(720, 740);
        AppTheme.ApplyFormDefaults(this);
        BackColor = AppTheme.Content;
        DoubleBuffered = true;

        // Alt butonlar sabit
        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 64,
            Padding = new Padding(16, 10, 16, 12),
            BackColor = AppTheme.Content,
        };
        var btnOk = new PrimaryButton { Text = "Oluştur ve Aç", Width = 140 };
        var btnCancel = new SecondaryButton { Text = "Vazgeç", Width = 100 };
        btnOk.Click += (_, _) => Olustur();
        btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        void PlaceBtns()
        {
            btnOk.Location = new Point(footer.ClientSize.Width - btnOk.Width - btnCancel.Width - 28, 12);
            btnCancel.Location = new Point(footer.ClientSize.Width - btnCancel.Width - 16, 12);
        }
        footer.Resize += (_, _) => PlaceBtns();
        footer.Controls.Add(btnOk);
        footer.Controls.Add(btnCancel);
        PlaceBtns();

        // Üst: arama + liste
        var ust = new Panel
        {
            Dock = DockStyle.Top,
            Height = 280,
            Padding = new Padding(16, 12, 16, 0),
        };
        _arama = new TextBox
        {
            Dock = DockStyle.Top,
            Height = 32,
            PlaceholderText = "Sicil veya ad ile ara…",
        };
        AppTheme.StyleTextBox(_arama);
        _aramaTimer = new System.Windows.Forms.Timer { Interval = 250 };
        _aramaTimer.Tick += (_, _) =>
        {
            _aramaTimer.Stop();
            Ara();
        };
        _arama.TextChanged += (_, _) =>
        {
            _aramaTimer.Stop();
            _aramaTimer.Start();
        };

        _grid = new StyledDataGridView { Dock = DockStyle.Fill };
        _grid.Columns.Add("Id", "Id");
        _grid.Columns["Id"]!.Visible = false;
        _grid.Columns.Add("Sicil", "Sicil");
        _grid.Columns.Add("Ad", "Ad Soyad");
        _grid.CellClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            var row = _grid.Rows[e.RowIndex];
            if (row.Cells["Id"].Value is not string id) return;
            _secili = _app.Store.Depo.Personeller.FirstOrDefault(p => p.PersonelId == id);
            if (_secili is null) return;
            _sicil.Text = _secili.SicilNo;
            _ad.Text = _secili.AdSoyad;
        };

        ust.Controls.Add(_grid);
        ust.Controls.Add(_arama);

        // Orta: kaydırılabilir form alanları (çakışmasız)
        var orta = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(16, 8, 16, 8),
        };
        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Width = 660,
        };

        var lblPersonel = new Label
        {
            Text = "Listeden seçin veya aşağıya yeni personel yazın",
            AutoSize = true,
            Font = AppTheme.FontBody,
            ForeColor = AppTheme.SecondaryText,
            Margin = new Padding(0, 4, 0, 6),
            MaximumSize = new Size(640, 0),
        };

        var personelRow = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(0, 0, 0, 8),
            FlowDirection = FlowDirection.LeftToRight,
        };
        var fSicil = FormField.TextInput("Sicil No", out _sicil, 200);
        var fAd = FormField.TextInput("Ad Soyad", out _ad, 320);
        _sicil.TextChanged += (_, _) =>
        {
            if (_yukleniyor) return;
            if (_secili is not null &&
                !string.Equals(_secili.SicilNo, _sicil.Text.Trim(), StringComparison.OrdinalIgnoreCase))
                _secili = null;
        };
        personelRow.Controls.Add(fSicil);
        personelRow.Controls.Add(fAd);

        var aciklama = new Label
        {
            Text =
                "İlk kez sıraya giren: buradan oluşturun.\r\n" +
                "Geçen yıl zaten girmişse: yeni açmayın → Başvurular’da “Yeni Yıl İçin Yenile”.\r\n" +
                "Sıraya ilk girdiği gün bir kez yazılır; her yıl sadece bu yılın formu güncellenir.",
            AutoSize = true,
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.SecondaryText,
            Margin = new Padding(0, 4, 0, 12),
            MaximumSize = new Size(640, 0),
            UseCompatibleTextRendering = true,
        };

        var tarihRow = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(0, 0, 0, 4),
            FlowDirection = FlowDirection.LeftToRight,
            Width = 640,
        };
        var fYil = FormField.Numeric("★ Bu yılın cetveli (ör. 2026)", out _yil, 220, 2100);
        _yil.Minimum = 2000;
        _yil.Value = DateTime.Now.Year;
        var fIlk = FormField.Date("★ Sıraya ilk girdiği gün", out _ilkBasvuru, 220);
        _ilkBasvuru.Checked = true;
        _ilkBasvuru.Value = DateTime.Today;
        var fBeyan = FormField.Date("Bu yıl formu verdiği gün (opsiyonel)", out _beyanname, 260);
        tarihRow.Controls.Add(fYil);
        tarihRow.Controls.Add(fIlk);
        tarihRow.Controls.Add(fBeyan);

        stack.Controls.Add(lblPersonel);
        stack.Controls.Add(personelRow);
        stack.Controls.Add(aciklama);
        stack.Controls.Add(tarihRow);
        orta.Controls.Add(stack);

        // Dock sırası: Fill, sonra Top, sonra Bottom
        Controls.Add(orta);
        Controls.Add(ust);
        Controls.Add(footer);
        AcceptButton = btnOk;
        CancelButton = btnCancel;

        Shown += (_, _) => TemizBaslat();
    }

    private void TemizBaslat()
    {
        _yukleniyor = true;
        try
        {
            Ara();
            _grid.ClearSelection();
            _grid.CurrentCell = null;
            _secili = null;
            _sicil.Text = "";
            _ad.Text = "";
            _sicil.Focus();
        }
        finally
        {
            _yukleniyor = false;
        }
    }

    private void Ara()
    {
        // Başvurusu silinmiş / hiç kalmamış personel listede görünmesin
        _app.Basvurular.YetimPersonelleriTemizle();

        var q = _arama.Text.Trim().ToLowerInvariant();
        var aktifPersonel = _app.Store.Depo.Basvurular
            .Select(b => b.PersonelId)
            .ToHashSet(StringComparer.Ordinal);

        _grid.SuspendLayout();
        try
        {
            _grid.Rows.Clear();
            foreach (var p in _app.Store.Depo.Personeller
                         .Where(p => aktifPersonel.Contains(p.PersonelId))
                         .OrderBy(x => x.AdSoyad))
            {
                if (!string.IsNullOrEmpty(q) &&
                    !p.SicilNo.ToLowerInvariant().Contains(q) &&
                    !p.AdSoyad.ToLowerInvariant().Contains(q))
                    continue;
                _grid.Rows.Add(p.PersonelId, p.SicilNo, p.AdSoyad);
            }
        }
        finally
        {
            _grid.ResumeLayout();
        }
        _grid.ClearSelection();
        _grid.CurrentCell = null;
    }

    private void Olustur()
    {
        try
        {
            Personel personel;
            if (_secili is not null &&
                string.Equals(_secili.SicilNo, _sicil.Text.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                personel = _secili;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(_sicil.Text) || string.IsNullOrWhiteSpace(_ad.Text))
                {
                    MessageBox.Show(this, "Sicil ve ad soyad gerekli.", "Eksik bilgi",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                var mevcut = _app.Store.Depo.Personeller
                    .FirstOrDefault(p => p.SicilNo.Trim().Equals(_sicil.Text.Trim(), StringComparison.OrdinalIgnoreCase));
                personel = mevcut ?? _app.Basvurular.PersonelEkle(_sicil.Text, _ad.Text);
            }

            if (!_ilkBasvuru.Checked)
            {
                MessageBox.Show(this, "Sıraya ilk girdiği gün zorunludur.", "Eksik bilgi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var (_, basvuru) = _app.Basvurular.IlkBasvuru(
                personel.PersonelId,
                DateOnly.FromDateTime(_ilkBasvuru.Value.Date),
                (int)_yil.Value,
                UiHelpers.ToDateOnly(_beyanname));

            OlusturulanBasvuruId = basvuru.BasvuruId;
            _shell.ShowToastSuccess("Başvuru oluşturuldu.");
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (IslemHatasi ex)
        {
            MessageBox.Show(this, ex.Message, "İşlem", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            HataGunlugu.Yaz(ex, "YeniBaşvuru");
            MessageBox.Show(this, "Beklenmeyen hata. Ayrıntı günlükte.", "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _aramaTimer.Stop();
        _aramaTimer.Dispose();
        base.OnFormClosed(e);
    }
}
