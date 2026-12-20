using System.Text;

namespace Slate;

public class SpreadsheetForm : Form
{
    private readonly DataGridView grid = new();

    private string? currentFile;
    private bool isModified;

    private const int InitialRows = 100;
    private const int InitialColumns = 26;

    public SpreadsheetForm(string? filePath = null)
    {
        Text = "Untitled - Slate";
        Size = new Size(1100, 700);
        MinimumSize = new Size(600, 400);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.White;
        Font = new Font("Segoe UI", 10);

        BuildInterface();

        if (filePath != null)
            LoadSpreadsheet(filePath);
        else
            InitializeGrid();
    }

    private void BuildInterface()
    {
        var menu = new MenuStrip();

        var fileMenu = new ToolStripMenuItem("File");

        fileMenu.DropDownItems.Add("New", null, (_, _) =>
            new SpreadsheetForm().Show());

        fileMenu.DropDownItems.Add("Open", null, (_, _) =>
            OpenSpreadsheet());

        fileMenu.DropDownItems.Add(new ToolStripSeparator());

        fileMenu.DropDownItems.Add("Save", null, (_, _) =>
            SaveSpreadsheet());

        fileMenu.DropDownItems.Add("Save As", null, (_, _) =>
            SaveSpreadsheetAs());

        fileMenu.DropDownItems.Add(new ToolStripSeparator());

        fileMenu.DropDownItems.Add("Close", null, (_, _) =>
            Close());

        menu.Items.Add(fileMenu);

        MainMenuStrip = menu;
        Controls.Add(menu);

        grid.Dock = DockStyle.Fill;
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;

        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = true;
        grid.AllowUserToResizeRows = false;

        grid.RowHeadersWidth = 55;
        grid.RowHeadersDefaultCellStyle.Alignment =
            DataGridViewContentAlignment.MiddleCenter;

        grid.ColumnHeadersDefaultCellStyle.BackColor =
            Color.FromArgb(245, 246, 248);

        grid.ColumnHeadersDefaultCellStyle.ForeColor =
            Color.FromArgb(50, 50, 50);

        grid.ColumnHeadersDefaultCellStyle.Font =
            new Font("Segoe UI", 9, FontStyle.Bold);

        grid.EnableHeadersVisualStyles = false;

        grid.DefaultCellStyle.SelectionBackColor =
            Color.FromArgb(210, 230, 250);

        grid.DefaultCellStyle.SelectionForeColor = Color.Black;

        grid.DefaultCellStyle.Font = new Font("Segoe UI", 10);

        grid.GridColor = Color.FromArgb(225, 228, 232);

        grid.CellValueChanged += (_, _) => MarkModified();
        grid.UserDeletedRow += (_, _) => MarkModified();
        grid.RowsRemoved += (_, _) => MarkModified();

        Controls.Add(grid);
        grid.BringToFront();
    }

    private void InitializeGrid()
    {
        grid.Columns.Clear();
        grid.Rows.Clear();

        for (int i = 0; i < InitialColumns; i++)
        {
            grid.Columns.Add(
                $"Column{i}",
                GetColumnName(i)
            );

            grid.Columns[i].SortMode =
                DataGridViewColumnSortMode.NotSortable;

            grid.Columns[i].Width = 100;
        }

        grid.Rows.Add(InitialRows);

        UpdateTitle();
    }

    private string GetColumnName(int index)
    {
        string result = "";

        while (index >= 0)
        {
            result = (char)('A' + index % 26) + result;
            index = index / 26 - 1;
        }

        return result;
    }

    private void MarkModified()
    {
        isModified = true;
        UpdateTitle();
    }

    private void UpdateTitle()
    {
        string name = currentFile == null
            ? "Untitled"
            : Path.GetFileName(currentFile);

        Text = $"{(isModified ? "*" : "")}{name} - Slate";
    }

    private void OpenSpreadsheet()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Open spreadsheet",
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*"
        };

        if (dialog.ShowDialog() == DialogResult.OK)
            LoadSpreadsheet(dialog.FileName);
    }

    private void LoadSpreadsheet(string path)
    {
        var lines = File.ReadAllLines(path, Encoding.UTF8);

        InitializeGrid();

        if (lines.Length == 0)
            return;

        var records = ParseCsv(lines);

        int maxColumns = records.Count == 0
            ? InitialColumns
            : Math.Max(InitialColumns, records.Max(r => r.Count));

        while (grid.Columns.Count < maxColumns)
        {
            int index = grid.Columns.Count;

            grid.Columns.Add(
                $"Column{index}",
                GetColumnName(index)
            );

            grid.Columns[index].Width = 100;
        }

        while (grid.Rows.Count < records.Count)
            grid.Rows.Add();

        for (int row = 0; row < records.Count; row++)
        {
            for (int col = 0; col < records[row].Count; col++)
            {
                grid.Rows[row].Cells[col].Value =
                    records[row][col];
            }
        }

        currentFile = path;
        isModified = false;

        UpdateTitle();
    }

    private List<List<string>> ParseCsv(string[] lines)
    {
        var records = new List<List<string>>();

        foreach (string line in lines)
        {
            var fields = new List<string>();
            var field = new StringBuilder();

            bool insideQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    if (insideQuotes &&
                        i + 1 < line.Length &&
                        line[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        insideQuotes = !insideQuotes;
                    }
                }
                else if (c == ',' && !insideQuotes)
                {
                    fields.Add(field.ToString());
                    field.Clear();
                }
                else
                {
                    field.Append(c);
                }
            }

            fields.Add(field.ToString());
            records.Add(fields);
        }

        return records;
    }

    private void SaveSpreadsheet()
    {
        if (currentFile == null)
        {
            SaveSpreadsheetAs();
            return;
        }

        WriteSpreadsheet(currentFile);
    }

    private void SaveSpreadsheetAs()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Save spreadsheet",
            Filter = "CSV files (*.csv)|*.csv",
            DefaultExt = "csv",
            AddExtension = true
        };

        if (dialog.ShowDialog() == DialogResult.OK)
        {
            currentFile = dialog.FileName;
            WriteSpreadsheet(currentFile);
        }
    }

    private void WriteSpreadsheet(string path)
    {
        try
        {
            var lines = new List<string>();

            foreach (DataGridViewRow row in grid.Rows)
            {
                var fields = new List<string>();

                foreach (DataGridViewCell cell in row.Cells)
                {
                    string value = Convert.ToString(cell.Value) ?? "";

                    if (value.Contains('"') ||
                        value.Contains(',') ||
                        value.Contains('\n') ||
                        value.Contains('\r'))
                    {
                        value = "\"" + value.Replace("\"", "\"\"") + "\"";
                    }

                    fields.Add(value);
                }

                lines.Add(string.Join(",", fields));
            }

            File.WriteAllLines(path, lines, Encoding.UTF8);

            isModified = false;
            UpdateTitle();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Could not save the spreadsheet.\n\n{ex.Message}",
                "Slate",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (isModified)
        {
            var result = MessageBox.Show(
                "This spreadsheet has unsaved changes. Close anyway?",
                "Unsaved changes",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning
            );

            if (result == DialogResult.No)
            {
                e.Cancel = true;
                return;
            }
        }

        base.OnFormClosing(e);
    }
}
