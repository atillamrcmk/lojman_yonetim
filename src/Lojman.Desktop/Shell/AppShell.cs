using System.Drawing.Drawing2D;
using Lojman.Application.Services;
using Lojman.Desktop.Controls;
using Lojman.Desktop.Pages;
using Lojman.Desktop.Theme;
using Lojman.Desktop.Ui;

namespace Lojman.Desktop.Shell;

public sealed class AppShell : Form
{
    private readonly UygulamaServisi _app;
    private readonly Panel _content;
    private readonly ToastHost _toast;
    private readonly FlowLayoutPanel _navStack;
    private readonly List<NavigationItem> _navItems = new();
    private Control? _currentPage;
    private string _currentKey = "";
    private BasvurularPage? _basvurularCache;

    public AppShell(UygulamaServisi app)
    {
        _app = app;
        Text = "Lojman Yönetimi";
        MinimumSize = new Size(1180, 720);
        Size = new Size(1366, 800);
        StartPosition = FormStartPosition.CenterScreen;
        AppTheme.ApplyFormDefaults(this);
        BackColor = AppTheme.PageBg;

        var nav = new Panel
        {
            Dock = DockStyle.Left,
            Width = AppTheme.NavWidth,
            BackColor = AppTheme.PrimaryDark,
            Padding = new Padding(0),
        };

        var brand = new Panel
        {
            Dock = DockStyle.Top,
            Height = 88,
            BackColor = AppTheme.PrimaryDark,
            Padding = new Padding(18, 18, 12, 8),
        };
        brand.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var brush = new SolidBrush(Color.FromArgb(40, 255, 255, 255));
            var r = new Rectangle(18, 22, 36, 36);
            using var path = AppTheme.RoundRect(r, 8);
            e.Graphics.FillPath(brush, path);
            using var pen = new Pen(Color.White, 1.5f);
            e.Graphics.DrawRectangle(pen, 26, 32, 18, 14);
            e.Graphics.DrawLine(pen, 24, 32, 35, 24);
            e.Graphics.DrawLine(pen, 35, 24, 46, 32);
        };
        var brandTitle = new Label
        {
            Text = "LOJMAN",
            Font = AppTheme.FontBrand,
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(64, 22),
            BackColor = Color.Transparent,
        };
        var brandSub = new Label
        {
            Text = "Aziziye Açık CİK",
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.NavMuted,
            AutoSize = true,
            Location = new Point(64, 48),
            BackColor = Color.Transparent,
        };
        brand.Controls.Add(brandTitle);
        brand.Controls.Add(brandSub);

        var offline = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            BackColor = AppTheme.PrimaryDark,
            Padding = new Padding(18, 0, 12, 12),
        };
        offline.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(Color.FromArgb(50, 255, 255, 255));
            e.Graphics.DrawLine(pen, 16, 0, Width - 16, 0);
            using var brush = new SolidBrush(AppTheme.SuccessBg);
            e.Graphics.FillEllipse(brush, 18, 20, 10, 10);
            using var brush2 = new SolidBrush(AppTheme.SuccessFg);
            e.Graphics.FillEllipse(brush2, 20, 22, 6, 6);
        };
        var offlineLbl = new Label
        {
            Text = "Çevrimdışı kullanım",
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.NavMuted,
            AutoSize = true,
            Location = new Point(36, 18),
            BackColor = Color.Transparent,
        };
        offline.Controls.Add(offlineLbl);

        _navStack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.PrimaryDark,
            Padding = new Padding(8, 12, 8, 8),
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
        };
        AddNav("basvurular", "Başvurular", "list");
        AddNav("siralama", "Puan Sıralaması", "rank");
        AddNav("lojman", "Lojman Yönetimi", "home");
        AddNav("ayarlar", "Ayarlar ve Yedekleme", "gear");

        nav.Controls.Add(_navStack);
        nav.Controls.Add(offline);
        nav.Controls.Add(brand);

        _toast = new ToastHost();
        _content = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.PageBg };

        Controls.Add(_content);
        Controls.Add(_toast);
        Controls.Add(nav);

        Navigate("basvurular");
    }

    public UygulamaServisi App => _app;
    public ToastHost Toast => _toast;

    public void ShowToastSuccess(string msg) => _toast.ShowSuccess(msg);
    public void ShowToastInfo(string msg) => _toast.ShowInfo(msg);
    public void ShowToastError(string msg) => _toast.ShowError(msg);

    public void OpenBeyanname(string basvuruId)
    {
        // Önce hafif kabuk; ağır form kademeli kurulur — UI donmaz
        ShowPage("beyanname", new BeyannamePage(this, basvuruId));
    }

    public void Navigate(string key)
    {
        if (_currentPage is BeyannamePage bp && bp.IsDirty)
        {
            var r = MessageBox.Show(this,
                "Kaydedilmemiş değişiklikler var. Çıkmak istiyor musunuz?",
                "Uyarı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r != DialogResult.Yes) return;
        }

        try
        {
            if (key == "basvurular" && _basvurularCache is { IsDisposed: false })
            {
                ShowPage(key, _basvurularCache);
                _basvurularCache.Yenile();
                return;
            }

            Control page = key switch
            {
                "basvurular" => new BasvurularPage(this),
                "siralama" => new SiralamaPage(this),
                "lojman" => new LojmanPage(this),
                "ayarlar" => new AyarlarPage(this),
                _ => new BasvurularPage(this),
            };
            ShowPage(key, page);
        }
        catch (Exception ex)
        {
            HataGunlugu.Yaz(ex, "Navigate:" + key);
            ShowToastError("Sayfa açılamadı: " + ex.Message);
        }
    }

    private void ShowPage(string key, Control page)
    {
        _content.SuspendLayout();
        try
        {
            if (_currentPage is not null)
            {
                _content.Controls.Remove(_currentPage);
                if (_currentPage is BasvurularPage bas)
                {
                    _basvurularCache = bas;
                }
                else if (!ReferenceEquals(_currentPage, _basvurularCache))
                {
                    _currentPage.Dispose();
                }
            }

            _currentPage = page;
            _currentKey = key;
            page.Dock = DockStyle.Fill;
            if (!_content.Controls.Contains(page))
                _content.Controls.Add(page);
            page.BringToFront();

            foreach (var n in _navItems)
                n.IsSelected = n.Key == key || (key == "beyanname" && n.Key == "basvurular");
        }
        finally
        {
            _content.ResumeLayout(true);
        }
    }

    private void AddNav(string key, string text, string icon)
    {
        var item = new NavigationItem(key, text, icon)
        {
            Dock = DockStyle.None,
            Width = AppTheme.NavWidth - 24,
            Margin = new Padding(4, 2, 4, 2),
        };
        item.Selected += (_, _) => Navigate(key);
        _navStack.Controls.Add(item);
        _navItems.Add(item);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_currentPage is BeyannamePage bp && bp.IsDirty)
        {
            var r = MessageBox.Show(this,
                "Kaydedilmemiş değişiklikler var. Çıkmak istiyor musunuz?",
                "Uyarı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }
        }
        try { _app.Kaydet(); } catch (Exception ex) { HataGunlugu.Yaz(ex, "Kapanış kaydı"); }
        base.OnFormClosing(e);
    }
}
