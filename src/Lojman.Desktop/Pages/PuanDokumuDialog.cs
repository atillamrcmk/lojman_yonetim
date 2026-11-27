using Lojman.Application.Services;
using Lojman.Desktop.Controls;
using Lojman.Desktop.Shell;
using Lojman.Desktop.Theme;
using Lojman.Desktop.Ui;
using Lojman.Domain;
using Lojman.Domain.Scoring;

namespace Lojman.Desktop.Pages;

public sealed class PuanDokumuDialog : Form
{
    private readonly AppShell _shell;
    private readonly string _basvuruId;
    private readonly StyledDataGridView _grid;
    private readonly Label _ozet;
    private readonly StatusBadge _badge;
    private PuanSonucu? _sonuc;

    public PuanDokumuDialog(AppShell shell, string basvuruId)
    {
        _shell = shell;
        _basvuruId = basvuruId;
        Text = "Puan Dökümü";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(980, 620);
        MinimumSize = new Size(800, 480);
        AppTheme.ApplyFormDefaults(this);
        BackColor = AppTheme.PageBg;

        var basvuru = shell.App.Basvurular.BasvuruGetir(basvuruId);
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 88,
            BackColor = AppTheme.Content,
            Padding = new Padding(20, 16, 20, 12),
        };
        var title = new Label
        {
            Text = $"{basvuru.DegerlendirmeYili} — {basvuru.M01_AdSoyad}",
            Font = AppTheme.FontSection,
            AutoSize = true,
            Location = new Point(20, 16),
        };
        _badge = new StatusBadge { Location = new Point(20, 48) };
        _ozet = new Label
        {
            AutoSize = true,
            Font = AppTheme.FontBody,
            ForeColor = AppTheme.SecondaryText,
            Location = new Point(140, 50),
        };
        header.Controls.Add(title);
        header.Controls.Add(_badge);
        header.Controls.Add(_ozet);

        _grid = new StyledDataGridView();
        _grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        _grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        _grid.Columns.Add("Bent", "Kalem");
        _grid.Columns.Add("Aciklama", "Açıklama");
        _grid.Columns.Add("Girdi", "Kullanılan bilgi");
        _grid.Columns.Add("Puan", "Puan");
        _grid.Columns.Add("Durum", "Durum");
        _grid.Columns.Add("Not", "Not");
        _grid.Columns["Bent"]!.FillWeight = 40;
        _grid.Columns["Aciklama"]!.FillWeight = 160;
        _grid.Columns["Girdi"]!.FillWeight = 140;
        _grid.Columns["Puan"]!.FillWeight = 50;
        _grid.Columns["Durum"]!.FillWeight = 70;
        _grid.Columns["Not"]!.FillWeight = 160;

        var bottom = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            BackColor = AppTheme.Content,
            Padding = new Padding(16, 10, 16, 10),
        };
        var btnGit = new PrimaryButton { Text = "İlgili Alana Git" };
        btnGit.Click += (_, _) => GitAlana();
        var btnHesapla = new SecondaryButton { Text = "Yeniden Hesapla" };
        btnHesapla.Click += (_, _) =>
        {
            try
            {
                shell.App.Basvurular.Hesapla(basvuruId, Environment.UserName);
                Yukle();
                shell.ShowToastSuccess("Yeniden hesaplandı.");
            }
            catch (IslemHatasi ex)
            {
                shell.ShowToastError(ex.Message);
            }
        };
        var btnKapat = new SecondaryButton { Text = "Kapat" };
        btnKapat.Click += (_, _) => Close();
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        foreach (var c in new Control[] { btnGit, btnHesapla, btnKapat })
        {
            c.Margin = new Padding(0, 0, 8, 0);
            flow.Controls.Add(c);
        }
        bottom.Controls.Add(flow);

        var host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };
        host.Controls.Add(_grid);

        Controls.Add(host);
        Controls.Add(bottom);
        Controls.Add(header);

        Yukle();
    }

    private void Yukle()
    {
        _grid.Rows.Clear();
        var h = _shell.App.Basvurular.SonHesaplama(_basvuruId);
        if (h is null)
        {
            try
            {
                (_, _sonuc) = _shell.App.Basvurular.Hesapla(_basvuruId, Environment.UserName);
                h = _shell.App.Basvurular.SonHesaplama(_basvuruId);
            }
            catch (Exception ex)
            {
                _badge.SetKind(BadgeKind.Error, "Hesaplanamadı");
                _ozet.Text = ex.Message;
                return;
            }
        }

        if (h is null) return;

        if (h.Durum == HesaplamaDurumu.Kesin)
        {
            _badge.SetKind(BadgeKind.Success, "Kesin");
            _ozet.Text = $"Toplam puan: {h.ToplamPuan:0.##}";
        }
        else
        {
            _badge.SetKind(BadgeKind.Review, "Kesin değil");
            _ozet.Text = string.IsNullOrWhiteSpace(h.Uyarilar) ? "Eksik bilgi veya politika bekleniyor." : h.Uyarilar;
        }

        foreach (var k in h.Kalemler)
        {
            var mesaj = string.IsNullOrWhiteSpace(k.Not) ? "" : k.Not;
            if (k.Durum != PuanKalemDurumu.Hesaplandi && string.IsNullOrWhiteSpace(mesaj))
                mesaj = SomutMesaj(k.Bent, k.Durum);
            _grid.Rows.Add(k.Bent, k.Aciklama, k.Girdi,
                k.Puan?.ToString("0.##") ?? "—",
                UiHelpers.PuanKalemDurumMetni(k.Durum), mesaj);
        }
    }

    private static string SomutMesaj(string bent, PuanKalemDurumu durum) => durum switch
    {
        PuanKalemDurumu.KontrolBekliyor => $"Bent ({bent}): ilgili beyan/kontrol tamamlanmamış.",
        PuanKalemDurumu.YontemBekliyor => $"Bent ({bent}): hesaplama politikası doğrulanmamış (Ayarlar).",
        PuanKalemDurumu.Inceleme => $"Bent ({bent}): inceleme gerekli — dayanak veya belge eksik olabilir.",
        _ => ""
    };

    private void GitAlana()
    {
        if (_grid.CurrentRow is null) return;
        var bent = _grid.CurrentRow.Cells["Bent"].Value?.ToString() ?? "";
        var not = _grid.CurrentRow.Cells["Not"].Value?.ToString() ?? "";
        var alan = bent.ToLowerInvariant() switch
        {
            "b" => "M05",
            "c" => "M06",
            "d" => "M08",
            "e" => "M14",
            "f" => "M15",
            "g" => not.Contains("katsayı", StringComparison.OrdinalIgnoreCase) ? "KATSAYI" : "M20",
            "h" => "BEKLEME",
            "i" => "M09",
            "j" => "M10",
            "k" => "M16",
            "l" => "M18",
            _ => "personel"
        };

        Close();
        _shell.OpenBeyanname(_basvuruId);
        // BeyannamePage yeni açılır; FocusField bir sonraki tick'te
        if (_shell.Controls.Find("", true).Length >= 0)
        {
            BeginInvoke(() =>
            {
                foreach (Control c in _shell.Controls)
                    FindAndFocus(c, alan);
            });
        }
    }

    private static void FindAndFocus(Control root, string alan)
    {
        if (root is BeyannamePage bp)
        {
            bp.FocusField(alan);
            return;
        }
        foreach (Control c in root.Controls)
            FindAndFocus(c, alan);
    }
}
