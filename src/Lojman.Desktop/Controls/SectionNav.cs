using Lojman.Desktop.Theme;

namespace Lojman.Desktop.Controls;

/// <summary>Beyanname sol bölüm listesi — uzun başlıklar iki satır olabilir.</summary>
public sealed class SectionNav : Panel
{
    private static readonly Font SelectedFont = new("Segoe UI Semibold", 11f, FontStyle.Bold);
    private readonly List<(string Key, Panel Item, Label Label)> _items = new();
    private string? _selected;

    public event EventHandler<string>? SectionChanged;

    public SectionNav()
    {
        Width = 220;
        Dock = DockStyle.Left;
        BackColor = AppTheme.Content;
        Padding = new Padding(0, 8, 0, 8);
        AutoScroll = true;
        DoubleBuffered = true;
    }

    public void SetSections(IEnumerable<(string Key, string Title)> sections)
    {
        Controls.Clear();
        _items.Clear();
        var list = sections.ToList();
        // Dock.Top: son eklenen en üste → ters sırada ekle ki görsel sıra doğru olsun
        for (var i = list.Count - 1; i >= 0; i--)
        {
            var (key, title) = list[i];
            var panel = new Panel
            {
                Height = 56,
                Dock = DockStyle.Top,
                Cursor = Cursors.Hand,
                Padding = new Padding(14, 8, 12, 8),
                Margin = new Padding(0),
            };
            var label = new Label
            {
                Text = title,
                Dock = DockStyle.Fill,
                Font = AppTheme.FontBody,
                ForeColor = AppTheme.Text,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand,
                AutoEllipsis = false,
                AutoSize = false,
                MaximumSize = new Size(188, 0),
                UseMnemonic = false,
            };
            void Select()
            {
                SelectKey(key);
                SectionChanged?.Invoke(this, key);
            }
            label.Click += (_, _) => Select();
            panel.Click += (_, _) => Select();
            panel.Controls.Add(label);
            Controls.Add(panel);
            _items.Insert(0, (key, panel, label));
        }

        if (_items.Count > 0)
            SelectKey(_items[0].Key);
    }

    public void SelectKey(string key)
    {
        _selected = key;
        foreach (var (k, panel, label) in _items)
        {
            var on = k == key;
            panel.BackColor = on ? AppTheme.SelectedRow : AppTheme.Content;
            label.ForeColor = on ? AppTheme.PrimaryDark : AppTheme.Text;
            label.Font = on ? SelectedFont : AppTheme.FontBody;
            // İki satır için yükseklik
            var pref = TextRenderer.MeasureText(label.Text, label.Font, new Size(190, 0),
                TextFormatFlags.WordBreak);
            panel.Height = Math.Max(48, pref.Height + 16);
        }
        Invalidate();
    }

    public string? SelectedKey => _selected;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(AppTheme.Border);
        e.Graphics.DrawLine(pen, Width - 1, 0, Width - 1, Height);

        if (_selected is null) return;
        foreach (var (k, panel, _) in _items)
        {
            if (k != _selected) continue;
            using var brush = new SolidBrush(AppTheme.PrimaryDark);
            e.Graphics.FillRectangle(brush, 0, panel.Top + 8, 3, panel.Height - 16);
        }
    }
}
