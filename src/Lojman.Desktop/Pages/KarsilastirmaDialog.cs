using Lojman.Application.Services;
using Lojman.Desktop.Controls;
using Lojman.Desktop.Shell;
using Lojman.Desktop.Theme;

namespace Lojman.Desktop.Pages;

public sealed class KarsilastirmaDialog : Form
{
    private readonly AppShell _shell;
    private readonly NumericUpDown _yil;
    private readonly NumericUpDown _yeniYil;
    private readonly ComboBox _mod;
    private readonly StyledDataGridView _grid;

    public KarsilastirmaDialog(AppShell shell)
    {
        _shell = shell;
        Text = "Puan Karşılaştırma";
        Size = new Size(960, 580);
        StartPosition = FormStartPosition.CenterParent;
        AppTheme.ApplyFormDefaults(this);
        BackColor = AppTheme.Content;

        var top = new Panel { Dock = DockStyle.Top, Height = 64, Padding = new Padding(16, 12, 16, 8) };
        _mod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        AppTheme.StyleCombo(_mod);
        _mod.Items.AddRange(new object[] { "Geçmiş hesabı kontrol et", "Yıllar arası değişim" });
        _mod.SelectedIndex = 0;
        _yil = new NumericUpDown { Minimum = 2000, Maximum = 2100, Value = DateTime.Now.Year, Width = 90 };
        _yeniYil = new NumericUpDown { Minimum = 2000, Maximum = 2100, Value = DateTime.Now.Year, Width = 90, Enabled = false };
        var btn = new PrimaryButton { Text = "Karşılaştır" };
        btn.Click += (_, _) => Yenile();
        _mod.SelectedIndexChanged += (_, _) => _yeniYil.Enabled = _mod.SelectedIndex == 1;

        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        flow.Controls.Add(new Label { Text = "Görünüm", AutoSize = true, Padding = new Padding(0, 10, 6, 0), ForeColor = AppTheme.SecondaryText });
        flow.Controls.Add(_mod);
        flow.Controls.Add(new Label { Text = "Kaynak yıl", AutoSize = true, Padding = new Padding(12, 10, 6, 0), ForeColor = AppTheme.SecondaryText });
        flow.Controls.Add(_yil);
        flow.Controls.Add(new Label { Text = "Yeni yıl", AutoSize = true, Padding = new Padding(12, 10, 6, 0), ForeColor = AppTheme.SecondaryText });
        flow.Controls.Add(_yeniYil);
        flow.Controls.Add(btn);
        foreach (Control c in flow.Controls) c.Margin = new Padding(0, 0, 8, 0);
        top.Controls.Add(flow);

        _grid = new StyledDataGridView { Dock = DockStyle.Fill };
        _grid.Columns.Add("Personel", "Personel");
        _grid.Columns.Add("Sicil", "Sicil");
        _grid.Columns.Add("KaynakYil", "Kaynak yıl");
        _grid.Columns.Add("KaynakPuan", "Kaynak puan");
        _grid.Columns.Add("UygPuan", "Uygulama puanı");
        _grid.Columns.Add("Fark", "Fark");
        _grid.Columns.Add("Durum", "Durum");
        _grid.Columns.Add("Aciklama", "Açıklama");
        _grid.Columns["Aciklama"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

        var note = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 40,
            Padding = new Padding(16, 8, 16, 8),
            ForeColor = AppTheme.SecondaryText,
            Text = "Fark olması tek başına hata değildir. Eksik veriyle kesin karşılaştırma yapılmaz.",
        };

        Controls.Add(_grid);
        Controls.Add(note);
        Controls.Add(top);
        Yenile();
    }

    private void Yenile()
    {
        _grid.Rows.Clear();
        IReadOnlyList<KarsilastirmaSatiri> list = _mod.SelectedIndex == 0
            ? _shell.App.Karsilastirma.AyniYilKarsilastir((int)_yil.Value)
            : _shell.App.Karsilastirma.YillarArasi((int)_yil.Value, (int)_yeniYil.Value);

        foreach (var s in list)
        {
            _grid.Rows.Add(
                s.Personel,
                s.SicilNo,
                s.KaynakYil,
                s.KaynakPuan?.ToString("0.##") ?? "—",
                s.UygulamaPuani?.ToString("0.##") ?? "—",
                s.Fark?.ToString("0.##") ?? "—",
                s.Durum.ToString(),
                s.Aciklama);
        }
    }
}
