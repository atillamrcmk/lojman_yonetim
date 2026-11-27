using Lojman.Desktop.Theme;

namespace Lojman.Desktop.Controls;

/// <summary>
/// Beyanname bölüm kartı. Kaydırma dış host’ta.
/// Satırdaki alanlar eşit genişlikte hizalanır.
/// </summary>
public static class FormLayout
{
    public static Panel CreateSection(string title, out FlowLayoutPanel stack)
    {
        var root = new Panel
        {
            BackColor = AppTheme.Content,
            Padding = new Padding(16, 12, 16, 16),
            Margin = new Padding(0, 0, 0, 12),
            MinimumSize = new Size(320, 60),
        };

        var header = new Label
        {
            Text = title,
            Font = AppTheme.FontSection,
            ForeColor = AppTheme.Text,
            AutoSize = false,
            Height = 36,
            Dock = DockStyle.Top,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, 0, 0, 4),
        };

        var stackLocal = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = false,
            BackColor = AppTheme.Content,
            Dock = DockStyle.Top,
            Padding = new Padding(0),
            Margin = new Padding(0),
        };
        stack = stackLocal;

        root.Controls.Add(stackLocal);
        root.Controls.Add(header);
        root.Tag = stackLocal;
        root.Paint += (_, e) =>
        {
            using var pen = new Pen(AppTheme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, root.Width - 1, root.Height - 1);
        };

        return root;
    }

    public static void ApplySectionWidth(Panel section, int width)
    {
        if (section.Tag is not FlowLayoutPanel stack) return;
        var w = Math.Max(300, width);
        var contentW = Math.Max(260, w - section.Padding.Horizontal);

        section.SuspendLayout();
        stack.SuspendLayout();
        try
        {
            section.Width = w;
            stack.Width = contentW;

            var total = 0;
            foreach (Control child in stack.Controls)
            {
                child.Width = contentW;
                if (child is TableLayoutPanel row && Equals(row.Tag, "row"))
                    FinalizeRow(row, contentW);
                else if (Equals(child.Tag, "table"))
                    child.Width = contentW;
                else if (child is Label lbl)
                {
                    lbl.MaximumSize = new Size(contentW - 4, 0);
                    var pref = lbl.GetPreferredSize(new Size(contentW - 4, 0));
                    lbl.Height = Math.Max(24, pref.Height + 2);
                    lbl.Width = contentW;
                }

                total += child.Height + child.Margin.Vertical;
            }

            stack.Height = Math.Max(40, total + 4);
            section.Height = section.Padding.Vertical + 40 + stack.Height;
        }
        finally
        {
            stack.ResumeLayout(false);
            section.ResumeLayout(false);
        }
    }

    private const int RowHeight = 108;

    /// <summary>Eşit sütunlar; kaydırma/wrap yok — her alan görünür kalır.</summary>
    private static void FinalizeRow(TableLayoutPanel row, int width)
    {
        var fields = row.Controls.Cast<Control>().ToList();
        var n = fields.Count;
        if (n == 0) return;

        row.SuspendLayout();
        row.ColumnStyles.Clear();
        row.RowStyles.Clear();
        row.ColumnCount = n;
        row.RowCount = 1;
        row.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight));
        var pct = 100f / n;
        for (var i = 0; i < n; i++)
        {
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, pct));
            row.SetCellPosition(fields[i], new TableLayoutPanelCellPosition(i, 0));
            fields[i].Dock = DockStyle.Fill;
            fields[i].Margin = new Padding(0, 0, i == n - 1 ? 0 : 16, 0);
        }

        row.Width = width;
        row.Height = RowHeight + 4;
        row.ResumeLayout(true);
    }

    public static TableLayoutPanel FieldRow(int minHeight = 0)
    {
        return new TableLayoutPanel
        {
            Tag = "row",
            RowCount = 1,
            ColumnCount = 1,
            AutoSize = false,
            Height = RowHeight + 4,
            Margin = new Padding(0, 0, 0, 6),
            Padding = new Padding(0),
            BackColor = Color.Transparent,
            GrowStyle = TableLayoutPanelGrowStyle.AddColumns,
        };
    }

    public static Label SectionHeading(string title) => new()
    {
        Text = title,
        AutoSize = true,
        Font = AppTheme.FontNav,
        ForeColor = AppTheme.PrimaryDark,
        Margin = new Padding(0, 12, 0, 6),
        Padding = new Padding(0, 2, 0, 2),
        MaximumSize = new Size(800, 0),
    };

    public static Panel TableBlock(string title, Control grid, Control? action = null, int gridHeight = 120)
    {
        var box = new Panel
        {
            Height = gridHeight + 52,
            Margin = new Padding(0, 6, 0, 8),
            Padding = new Padding(0),
            MinimumSize = new Size(280, 100),
            Tag = "table",
        };

        var head = new Panel
        {
            Dock = DockStyle.Top,
            Height = 40,
        };
        var lbl = new Label
        {
            Text = title,
            Font = AppTheme.FontNav,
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
            void PlaceAction() =>
                action.Left = Math.Max(lbl.Right + 12, head.ClientSize.Width - action.Width - 4);
            head.Resize += (_, _) => PlaceAction();
            head.HandleCreated += (_, _) => PlaceAction();
        }

        grid.Dock = DockStyle.Fill;
        box.Controls.Add(grid);
        box.Controls.Add(head);
        return box;
    }

    public static Label EmptyHint(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Font = AppTheme.FontSmall,
        ForeColor = AppTheme.SecondaryText,
        Margin = new Padding(4, 2, 4, 8),
        MaximumSize = new Size(720, 0),
    };
}
