using Lojman.Desktop.Theme;

namespace Lojman.Desktop.Controls;

/// <summary>
/// Sabit satır yüksekliği: etiket (2 satır) + yardım yuvası + giriş.
/// Yardım olmasa da yuva ayrılır → yan yana alanlar hizalı kalır.
/// </summary>
public sealed class FormField : Panel
{
    private const int LabelSlot = 36;
    private const int HelpSlot = 20;
    private const int InputSlot = 34;
    private const int TotalHeight = LabelSlot + HelpSlot + InputSlot + 6;

    private readonly Label _label;
    private readonly LinkLabel _help;
    private readonly Panel _border;
    private readonly Panel _inputHost;
    private Control? _input;
    private bool _showHelp;
    private string? _hint;
    private bool _ready;

    public FormField()
    {
        BackColor = Color.Transparent;
        Margin = new Padding(0, 0, 12, 8);
        Padding = new Padding(0);
        DoubleBuffered = true;

        _label = new Label
        {
            AutoSize = false,
            Font = AppTheme.FontLabel,
            ForeColor = AppTheme.Text,
            TextAlign = ContentAlignment.BottomLeft,
            UseMnemonic = false,
            AutoEllipsis = true,
            Location = new Point(0, 0),
            Size = new Size(240, LabelSlot),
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
            Location = new Point(0, LabelSlot),
        };
        _help.LinkClicked += (_, _) => KosulYardimiIstendi?.Invoke(this, EventArgs.Empty);

        _border = new Panel
        {
            BackColor = AppTheme.InputBorder,
            Padding = new Padding(1),
            Location = new Point(0, LabelSlot + HelpSlot),
            Size = new Size(240, InputSlot),
        };
        _inputHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Content,
            Padding = new Padding(4, 3, 4, 3),
        };
        _border.Controls.Add(_inputHost);

        Controls.Add(_label);
        Controls.Add(_help);
        Controls.Add(_border);

        _ready = true;
        Size = new Size(240, TotalHeight);
        MinimumSize = new Size(120, TotalHeight);
    }

    public string Label
    {
        get => _label.Text;
        set
        {
            _label.Text = value;
            Relayout();
        }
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
            _help.Visible = value;
            Relayout();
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
            _input.Dock = DockStyle.Fill;
            _inputHost.Controls.Add(_input);
            Relayout();
        }
    }

    public void EnsureHeight() => Relayout();

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Relayout();
    }

    private void Relayout()
    {
        if (!_ready || _label is null || _border is null || _help is null) return;

        var w = Math.Max(120, Width);
        _label.SetBounds(0, 0, w, LabelSlot);
        // Yardım her zaman etiket ile kutu arasında; kutunun üstüne binmez
        _help.Bounds = new Rectangle(0, LabelSlot, Math.Min(120, w), HelpSlot - 2);
        _help.Visible = _showHelp;
        _help.BringToFront();
        _border.SetBounds(0, LabelSlot + HelpSlot, w, InputSlot);

        if (Dock == DockStyle.None && Height != TotalHeight)
            Height = TotalHeight;
    }

    private static void StyleInput(Control c)
    {
        if (c is TextBox tb)
        {
            tb.Font = AppTheme.FontBody;
            tb.ForeColor = AppTheme.Text;
            tb.BackColor = AppTheme.Content;
            tb.BorderStyle = BorderStyle.None;
            tb.Margin = new Padding(0);
        }
        else if (c is ComboBox cb)
        {
            cb.FlatStyle = FlatStyle.Flat;
            cb.Font = AppTheme.FontBody;
            cb.ForeColor = AppTheme.Text;
            cb.BackColor = AppTheme.Content;
            cb.IntegralHeight = false;
            cb.ItemHeight = Math.Max(18, AppTheme.FontBody.Height);
            cb.Margin = new Padding(0);
        }
        else if (c is DateTimePicker dp)
        {
            AppTheme.StyleDate(dp);
        }
        else if (c is NumericUpDown num)
        {
            num.Font = AppTheme.FontBody;
            num.ForeColor = AppTheme.Text;
            num.BackColor = AppTheme.Content;
            num.BorderStyle = BorderStyle.None;
            num.Margin = new Padding(0);
        }
    }

    public static FormField TextInput(string label, out TextBox box, int width = 240)
    {
        box = new TextBox();
        var f = new FormField { Width = width, Label = label };
        f.Input = box;
        return f;
    }

    public static FormField Combo(string label, out ComboBox box, int width = 240)
    {
        box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        var f = new FormField { Width = width, Label = label };
        f.Input = box;
        return f;
    }

    public static FormField Date(string label, out DateTimePicker picker, int width = 220)
    {
        picker = new DateTimePicker { ShowCheckBox = true, Checked = false };
        var f = new FormField { Width = width, Label = label };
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
        };
        var f = new FormField { Width = width, Label = label };
        f.Input = num;
        return f;
    }
}
