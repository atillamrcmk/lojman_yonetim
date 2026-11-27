using Lojman.Desktop.Theme;

namespace Lojman.Desktop.Controls;

/// <summary>
/// Beyanname bölüm yerleşimi: başlık üstte, içerik kaydırılabilir dikey yığın.
/// Dock.Top ekleme sırasına bağlı kalmaz (TableLayout / FlowLayout).
/// </summary>
public static class FormLayout
{
    public static Panel CreateSection(string title, out FlowLayoutPanel stack)
    {
        var root = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Content,
            Padding = new Padding(4),
        };

        var header = new Label
        {
            Text = title,
            Font = AppTheme.FontSection,
            ForeColor = AppTheme.Text,
            Dock = DockStyle.Top,
            Height = 42,
            Padding = new Padding(4, 8, 4, 10),
            AutoEllipsis = false,
        };

        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = AppTheme.Content,
            Padding = new Padding(4, 0, 10, 12),
        };

        var stackLocal = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = AppTheme.Content,
            Location = Point.Empty,
            Padding = new Padding(0),
            Margin = new Padding(0),
        };
        stack = stackLocal;

        void SyncWidth()
        {
            var w = Math.Max(320, scroll.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 16);
            if (stackLocal.Width != w) stackLocal.Width = w;

            foreach (Control child in stackLocal.Controls)
            {
                var cw = w - 4;
                if (child is FlowLayoutPanel row && row.FlowDirection == FlowDirection.LeftToRight)
                {
                    child.Width = cw;
                    StretchFields(row, cw);
                    row.PerformLayout();
                }
                else if (child is Panel panel && panel.Tag is FlowLayoutPanel inner)
                {
                    child.Width = cw;
                    inner.Width = Math.Max(200, cw - panel.Padding.Horizontal - 4);
                    // Alt grup: iç satırlar (FieldRow) veya doğrudan FormField
                    StretchNested(inner, inner.Width);
                    inner.PerformLayout();
                    var needed = MeasureSubGroupHeight(panel, inner);
                    panel.MinimumSize = new Size(cw, Math.Max(needed, 60));
                    panel.Width = cw;
                    panel.PerformLayout();
                }
                else if (child.Tag is string tag && tag == "table")
                {
                    child.Width = cw;
                }
                else if (child.Height >= 80)
                    child.Width = cw;
                else if (child is Label lbl)
                {
                    lbl.MaximumSize = new Size(cw - 8, 0);
                    child.Width = Math.Min(Math.Max(lbl.PreferredWidth, 120), cw);
                }
            }
        }

        stackLocal.ControlAdded += (_, _) =>
        {
            if (stackLocal.IsHandleCreated)
                stackLocal.BeginInvoke(SyncWidth);
            else
                SyncWidth();
        };
        scroll.Resize += (_, _) => SyncWidth();
        scroll.Controls.Add(stackLocal);

        // Dock sırası: önce Fill, sonra Top → Top üstte kalır
        root.Controls.Add(scroll);
        root.Controls.Add(header);

        root.HandleCreated += (_, _) => SyncWidth();
        root.VisibleChanged += (_, _) => { if (root.Visible) SyncWidth(); };

        return root;
    }

    private static int MeasureSubGroupHeight(Panel box, FlowLayoutPanel inner)
    {
        var titleH = 36;
        var innerPref = inner.GetPreferredSize(new Size(inner.Width, 0));
        return titleH + innerPref.Height + box.Padding.Vertical + 12;
    }

    public static FlowLayoutPanel FieldRow(int minHeight = 0)
    {
        var row = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 0, 0, 6),
            Padding = new Padding(0),
            BackColor = Color.Transparent,
        };
        if (minHeight > 0)
            row.MinimumSize = new Size(0, minHeight);
        return row;
    }

    public static Panel SubGroup(string title)
    {
        var box = new Panel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 6, 0, 14),
            Padding = new Padding(14, 12, 14, 14),
            BackColor = Color.FromArgb(247, 249, 247),
            MinimumSize = new Size(280, 60),
        };
        box.Paint += (_, e) =>
        {
            using var pen = new Pen(AppTheme.Border, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, box.Width - 1, box.Height - 1);
        };

        var tl = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tl.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var lbl = new Label
        {
            Text = title,
            Font = new Font("Segoe UI Semibold", 11.5f, FontStyle.Bold),
            ForeColor = AppTheme.PrimaryDark,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 10),
            Padding = new Padding(0),
        };

        var inner = new FlowLayoutPanel
        {
            Name = "inner",
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0),
            Padding = new Padding(0),
            Dock = DockStyle.Fill,
        };

        tl.Controls.Add(lbl, 0, 0);
        tl.Controls.Add(inner, 0, 1);
        box.Controls.Add(tl);
        box.Tag = inner;
        return box;
    }

    public static FlowLayoutPanel SubGroupInner(Panel subGroup) =>
        (FlowLayoutPanel)subGroup.Tag!;

    public static Panel TableBlock(string title, Control grid, Control? action = null, int gridHeight = 120)
    {
        var box = new Panel
        {
            AutoSize = false,
            Height = gridHeight + 56,
            Margin = new Padding(0, 8, 0, 10),
            Padding = new Padding(4, 0, 8, 0),
            MinimumSize = new Size(280, 100),
            Tag = "table",
        };

        var head = new Panel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(0, 4, 0, 4),
        };
        var lbl = new Label
        {
            Text = title,
            Font = new Font("Segoe UI Semibold", 11.5f, FontStyle.Bold),
            ForeColor = AppTheme.PrimaryDark,
            AutoSize = true,
            Location = new Point(0, 10),
        };
        head.Controls.Add(lbl);
        if (action is not null)
        {
            action.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            action.Top = 4;
            head.Controls.Add(action);
            void PlaceAction()
            {
                action.Left = Math.Max(lbl.Right + 12, head.ClientSize.Width - action.Width - 4);
            }
            head.Resize += (_, _) => PlaceAction();
            head.HandleCreated += (_, _) => PlaceAction();
        }

        grid.Dock = DockStyle.Fill;
        if (grid is DataGridView dg)
            dg.Height = gridHeight;

        // Dock: önce Fill, sonra Top → başlık üstte
        box.Controls.Add(grid);
        box.Controls.Add(head);
        return box;
    }

    public static Label EmptyHint(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Font = AppTheme.FontSmall,
        ForeColor = AppTheme.Text,
        Margin = new Padding(4, 4, 4, 10),
        MaximumSize = new Size(720, 0),
    };

    private static void StretchNested(FlowLayoutPanel host, int availableWidth)
    {
        foreach (Control c in host.Controls)
        {
            if (c is FlowLayoutPanel row && row.FlowDirection == FlowDirection.LeftToRight)
            {
                c.Width = availableWidth;
                StretchFields(row, availableWidth);
                row.PerformLayout();
            }
            else if (c is FormField)
            {
                StretchFields(host, availableWidth);
                break;
            }
        }
    }

    private static void StretchFields(FlowLayoutPanel row, int availableWidth)
    {
        var fields = row.Controls.OfType<FormField>().ToList();
        if (fields.Count == 0 || availableWidth < 160) return;

        if (fields.Count == 1)
        {
            var f = fields[0];
            var longLabel = (f.Label?.Length ?? 0) >= 28 || f.ShowHelp;
            var looksDate = f.Label?.Contains("tarih", StringComparison.OrdinalIgnoreCase) == true
                            || f.Label?.Contains("Tarih", StringComparison.Ordinal) == true;
            var isDuration = (f.Label?.Contains("süresi", StringComparison.OrdinalIgnoreCase) == true)
                             || (f.Label?.Contains("kullanımı", StringComparison.OrdinalIgnoreCase) == true);
            int target;
            if (looksDate)
                target = Math.Clamp(Math.Max(f.Width, 220), 200, 280);
            else if (isDuration)
                // Yıl/Ay/Gün satırı: aşırı geniş boş kutu olmasın
                target = Math.Clamp(Math.Max(f.Width, 400), 380, 520);
            else if (longLabel || f.Width >= 400)
                target = Math.Min(availableWidth - 8, Math.Max(f.Width, Math.Min(640, availableWidth - 8)));
            else
                target = Math.Min(availableWidth - 8, Math.Max(f.Width, 200));
            f.Width = Math.Max(140, target);
            f.EnsureHeight();
            return;
        }

        // Çoklu alan: 2 sütun (≥700), 3 sütun (≥1000)
        var cols = availableWidth >= 1000 && fields.Count >= 3 ? 3
            : availableWidth >= 700 ? 2 : 1;
        cols = Math.Min(cols, fields.Count);

        var gap = 16;
        var cellW = Math.Max(160, (availableWidth - gap * (cols - 1)) / cols);

        // Çoklu satırda her alan sütun genişliğine otursun (uzun etiket satırı bozmasın)
        foreach (var f in fields)
        {
            var labelLen = f.Label?.Length ?? 0;
            var looksDate = f.Label?.Contains("tarih", StringComparison.OrdinalIgnoreCase) == true
                            || f.Label?.Contains("Tarih", StringComparison.Ordinal) == true;
            var isAdet = string.Equals(f.Label, "Adet", StringComparison.OrdinalIgnoreCase);
            var isCompact = !f.ShowHelp && f.Width <= 160 && labelLen <= 22;

            if (isAdet || isCompact)
                f.Width = Math.Clamp(Math.Max(f.Width, 120), 110, Math.Min(180, cellW));
            else if (looksDate)
                f.Width = Math.Clamp(Math.Max(f.Width, 200), 200, Math.Min(260, cellW));
            else if (fields.Count == 2)
            {
                var sibling = fields.First(x => !ReferenceEquals(x, f));
                var siblingCompact = string.Equals(sibling.Label, "Adet", StringComparison.OrdinalIgnoreCase)
                                    || (!sibling.ShowHelp && sibling.Width <= 160);
                if (siblingCompact)
                    f.Width = Math.Max(260, availableWidth - 170 - gap);
                else
                    f.Width = Math.Clamp(cellW, 240, 480);
            }
            else
                f.Width = Math.Clamp(cellW, 220, cols == 1 ? availableWidth - 8 : 480);

            f.EnsureHeight();
        }

        // Aynı satırdaki alanları alt çizgide hizala (etiket satır sayısı farkını gider)
        var maxH = fields.Max(f => f.GetPreferredSize(new Size(f.Width, 0)).Height);
        foreach (var f in fields)
        {
            if (f.Height < maxH)
                f.Height = maxH;
            f.MinimumSize = new Size(Math.Min(f.MinimumSize.Width, f.Width), maxH);
        }
    }
}
