using Lojman.Desktop.Theme;

namespace Lojman.Desktop.Controls;

public sealed class StyledDataGridView : DataGridView
{
    public StyledDataGridView()
    {
        DoubleBuffered = true;
        BackgroundColor = AppTheme.Content;
        BorderStyle = BorderStyle.FixedSingle;
        CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        GridColor = AppTheme.Border;
        EnableHeadersVisualStyles = false;
        ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(244, 247, 244),
            ForeColor = AppTheme.Text,
            Font = new Font("Segoe UI Semibold", 10.5f, FontStyle.Bold),
            SelectionBackColor = Color.FromArgb(244, 247, 244),
            SelectionForeColor = AppTheme.Text,
            Padding = new Padding(10, 8, 10, 8),
            Alignment = DataGridViewContentAlignment.MiddleLeft,
        };
        ColumnHeadersHeight = 44;
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = AppTheme.Content,
            ForeColor = AppTheme.Text,
            Font = AppTheme.FontGrid,
            SelectionBackColor = AppTheme.SelectedRow,
            SelectionForeColor = AppTheme.Text,
            Padding = new Padding(10, 6, 10, 6),
            WrapMode = DataGridViewTriState.False,
        };
        AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(248, 250, 248),
            ForeColor = AppTheme.Text,
            SelectionBackColor = AppTheme.SelectedRow,
            SelectionForeColor = AppTheme.Text,
        };
        RowTemplate.Height = AppTheme.GridRowHeight;
        SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        MultiSelect = false;
        AllowUserToAddRows = false;
        AllowUserToDeleteRows = false;
        AllowUserToResizeRows = false;
        ReadOnly = true;
        RowHeadersVisible = false;
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        Dock = DockStyle.Fill;
    }
}
