using Lojman.Desktop.Theme;

namespace Lojman.Desktop.Controls;

/// <summary>
/// Alan kapsayıcısı (üst → alt):
/// 1) Etiket (satır kırabilir)
/// 2) Koşulları Gör (ayrı satır; etiketle çakışmaz)
/// 3) Kenarlıklı giriş alanı
/// </summary>
public sealed class FormField : Panel
{
    private readonly Label _label;
    private readonly LinkLabel _help;
    private readonly Panel _inputHost;
    private readonly TableLayoutPanel _layout;
    private Control? _input;
    private string? _hint;
    private bool _ready;
    private bool _showHelp;
    private bool _layoutBusy;

    public FormField()
    {
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Width = 240;
        BackColor = Color.Transparent;
        Margin = new Padding(0, 0, 16, 14);
        Padding = new Padding(0);

        _layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

        _label = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(400, 0),
            MinimumSize = new Size(0, 22),
            Font = AppTheme.FontLabel,
            ForeColor = AppTheme.Text,
            TextAlign = ContentAlignment.TopLeft,
            Margin = new Padding(0, 0, 0, 4),
            Padding = new Padding(0),
            UseMnemonic = false,
            AutoEllipsis = false,
            UseCompatibleTextRendering = true,
        };

        _help = new LinkLabel
        {
            Text = "Koşulları Gör",
            AutoSize = true,
            Font = AppTheme.FontHelp,
            LinkColor = AppTheme.LinkBrown,
            ActiveLinkColor = AppTheme.ActionGreen,
            VisitedLinkColor = AppTheme.LinkBrown,
            LinkBehavior = LinkBehavior.HoverUnderline,
            Visible = false,
            Margin = new Padding(0, 2, 0, 6),
            Padding = new Padding(0),
        };
        _help.LinkClicked += (_, _) => KosulYardimiIstendi?.Invoke(this, EventArgs.Empty);

        // Koyu çerçeve (2px görünüm): dış renk + iç beyaz
        var border = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0),
            Padding = new Padding(1),
            BackColor = AppTheme.InputBorder,
            Height = 38,
        };
        _inputHost = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0),
            Padding = new Padding(3),
            BackColor = AppTheme.Content,
        };
        _inputHost.Resize += (_, _) => LayoutInput();
        border.Controls.Add(_inputHost);
        border.Resize += (_, _) =>
        {
            _layout.RowStyles[2] = new RowStyle(SizeType.Absolute, Math.Max(34, border.Height));
        };

        _layout.Controls.Add(_label, 0, 0);
        _layout.Controls.Add(_help, 0, 1);
        _layout.Controls.Add(border, 0, 2);
        Controls.Add(_layout);
        Tag = border; // yükseklik senkronu

        _ready = true;
        MinimumSize = new Size(140, 62);

        Resize += (_, _) =>
        {
            if (!_ready || _layoutBusy) return;
            ApplyLabelWidth();
            LayoutInput();
            EnsureHeight();
        };
    }

    private void ApplyLabelWidth()
    {
        var max = Math.Max(100, Width - 8);
        if (_label.MaximumSize.Width != max)
            _label.MaximumSize = new Size(max, 0);
    }

    private void SyncHelpRow()
    {
        // Yardım yokken de satır yüksekliğini koru → yan yana alanlarda asimetri olmasın
        _help.Visible = _showHelp;
        _layout.RowStyles[1] = new RowStyle(SizeType.Absolute, 24);
    }

    private void LayoutInput()
    {
        if (_input is null) return;
        var pad = 2;
        var w = Math.Max(40, _inputHost.ClientSize.Width - pad * 2);
        var h = Math.Max(26, _inputHost.ClientSize.Height - pad * 2);

        _input.Dock = DockStyle.None;
        _input.Location = new Point(pad, pad);
        _input.Width = w;

        if (_input is TableLayoutPanel or FlowLayoutPanel)
            _input.Height = Math.Min(h, Math.Max(28, _input.PreferredSize.Height));
        else if (_input is ComboBox)
            _input.Height = Math.Max(26, Math.Min(h, Font.Height + 8));
        else if (_input.Height < 26)
            _input.Height = Math.Min(h, 28);
    }

    /// <summary>Genişlik değişince etiket satır kırılımına göre yüksekliği yenile.</summary>
    public void EnsureHeight()
    {
        if (!_ready || _layoutBusy) return;
        _layoutBusy = true;
        try
        {
            ApplyLabelWidth();
            var pref = GetPreferredSize(new Size(Width, 0));
            if (Math.Abs(Height - pref.Height) > 1)
                Height = pref.Height;
            var minH = pref.Height;
            if (MinimumSize.Height != minH)
                MinimumSize = new Size(Math.Min(MinimumSize.Width, Width), minH);
        }
        finally
        {
            _layoutBusy = false;
        }
    }

    public string Label
    {
        get => _label.Text;
        set => _label.Text = value;
    }

    public string? HelpText
    {
        get => _hint;
        set => _hint = value;
    }

    public bool ShowHelp
    {
        get => _showHelp;
        set
        {
            _showHelp = value;
            if (_ready)
            {
                SyncHelpRow();
                EnsureHeight();
            }
        }
    }

    public event EventHandler? KosulYardimiIstendi;

    public Control? Input
    {
        get => _input;
        set
        {
            _inputHost.Controls.Clear();
            _input = value;
            if (_input is null) return;

            StyleInput(_input);
            var hostH = Math.Max(38, PreferInputHeight(_input) + 10);
            if (Tag is Panel border)
                border.Height = hostH;
            _layout.RowStyles[2] = new RowStyle(SizeType.Absolute, hostH);
            SyncHelpRow();
            _inputHost.Controls.Add(_input);
            LayoutInput();
            EnsureHeight();
            PerformLayout();
        }
    }

    private static int PreferInputHeight(Control c) => c switch
    {
        ComboBox => 30,
        DateTimePicker => 28,
        NumericUpDown => 28,
        TextBox => 28,
        TableLayoutPanel or FlowLayoutPanel => Math.Max(32, c.PreferredSize.Height),
        _ => Math.Max(28, c.Height),
    };

    private static void StyleInput(Control c)
    {
        if (c is TextBox tb)
        {
            tb.Font = AppTheme.FontBody;
            tb.ForeColor = AppTheme.Text;
            tb.BackColor = AppTheme.Content;
            tb.BorderStyle = BorderStyle.None;
            tb.Height = 28;
            tb.Margin = new Padding(0);
        }
        else if (c is ComboBox cb)
        {
            // Flat: native çerçeve yok → FixedSingle host net görünür
            cb.FlatStyle = FlatStyle.Flat;
            cb.Font = AppTheme.FontBody;
            cb.ForeColor = AppTheme.Text;
            cb.BackColor = AppTheme.Content;
            cb.IntegralHeight = false;
            cb.ItemHeight = Math.Max(18, AppTheme.FontBody.Height);
            cb.Height = 28;
            cb.Margin = new Padding(0);
        }
        else if (c is DateTimePicker dp)
        {
            AppTheme.StyleDate(dp);
            dp.Height = 28;
        }
        else if (c is NumericUpDown num)
        {
            num.Font = AppTheme.FontBody;
            num.ForeColor = AppTheme.Text;
            num.BackColor = AppTheme.Content;
            num.BorderStyle = BorderStyle.None;
            num.Height = 28;
            num.Margin = new Padding(0);
        }
        else if (c is TableLayoutPanel or FlowLayoutPanel)
        {
            c.Height = Math.Max(32, c.PreferredSize.Height);
        }
    }

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        if (_ready && AutoSize && (specified & BoundsSpecified.Height) != 0)
            height = Math.Max(GetPreferredSize(new Size(width, 0)).Height, 62);
        base.SetBoundsCore(x, y, width, height, specified);
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        if (!_ready)
            return new Size(Math.Max(proposedSize.Width, 140), 62);

        var w = Width > 40 ? Width : (proposedSize.Width > 40 ? proposedSize.Width : 240);
        var labelW = Math.Max(80, w - 8);
        _label.MaximumSize = new Size(labelW, 0);
        var measured = TextRenderer.MeasureText(_label.Text, _label.Font, new Size(labelW, 0),
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
        var labelH = Math.Max(22, measured.Height + 2);
        const int helpH = 24; // her alanda sabit (asimetri önleme)
        var inputH = Tag is Panel b && b.Height > 0 ? b.Height : 38;
        return new Size(w, labelH + helpH + inputH + 14);
    }

    public static FormField TextInput(string label, out TextBox box, int width = 240)
    {
        box = new TextBox();
        var f = new FormField { Label = label, Width = width };
        f.Input = box;
        return f;
    }

    public static FormField Combo(string label, out ComboBox box, int width = 240)
    {
        box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        var f = new FormField { Label = label, Width = width };
        f.Input = box;
        return f;
    }

    public static FormField Date(string label, out DateTimePicker picker, int width = 220)
    {
        picker = new DateTimePicker { ShowCheckBox = true, Checked = false };
        var f = new FormField { Label = label, Width = width };
        f.Input = picker;
        return f;
    }

    public static FormField Numeric(string label, out NumericUpDown num, int width = 140, int max = 100)
    {
        num = new NumericUpDown
        {
            Maximum = max,
            Minimum = 0,
            Font = AppTheme.FontBody,
            BorderStyle = BorderStyle.None,
            Height = 28,
        };
        var f = new FormField { Label = label, Width = width };
        f.Input = num;
        return f;
    }
}
