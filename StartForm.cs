using System.Text.Json;

namespace Slate;

public class StartForm : Form
{
    private readonly string recentFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Slate",
        "recent.json"
    );

    private readonly ListBox recentList = new();

    public StartForm()
    {
        Text = "Slate";
        Size = new Size(900, 600);
        MinimumSize = new Size(700, 450);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(248, 249, 251);
        Font = new Font("Segoe UI", 10);

        BuildInterface();
        LoadRecentFiles();
    }

    private void BuildInterface()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(40),
        };

        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        Controls.Add(layout);

        // Left panel
        var left = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10, 30, 30, 10)
        };

        layout.Controls.Add(left, 0, 0);

        var title = new Label
        {
            Text = "Slate",
            Font = new Font("Segoe UI", 36, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(10, 20)
        };

        var subtitle = new Label
        {
            Text = "A simple place for your data.",
            Font = new Font("Segoe UI", 12),
            ForeColor = Color.Gray,
            AutoSize = true,
            Location = new Point(14, 85)
        };

        var newButton = CreateButton("New spreadsheet");
        newButton.Location = new Point(10, 160);
        newButton.Click += (_, _) => CreateSpreadsheet();

        var openButton = CreateButton("Open spreadsheet");
        openButton.Location = new Point(10, 220);
        openButton.Click += (_, _) => OpenSpreadsheet();

        left.Controls.AddRange([
            title,
            subtitle,
            newButton,
            openButton
        ]);

        // Right panel
        var right = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20)
        };

        layout.Controls.Add(right, 1, 0);

        var recentTitle = new Label
        {
            Text = "Recent",
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(10, 20)
        };

        recentList.Location = new Point(10, 65);
        recentList.Size = new Size(350, 350);
        recentList.Anchor = AnchorStyles.Top | AnchorStyles.Left |
                            AnchorStyles.Right | AnchorStyles.Bottom;
        recentList.BorderStyle = BorderStyle.None;
        recentList.BackColor = BackColor;
        recentList.Font = new Font("Segoe UI", 10);

        recentList.DoubleClick += (_, _) =>
        {
            if (recentList.SelectedItem is string path)
                OpenSpreadsheet(path);
        };

        right.Controls.AddRange([
            recentTitle,
            recentList
        ]);
    }

    private Button CreateButton(string text)
    {
        return new Button
        {
            Text = text,
            Size = new Size(240, 45),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(35, 105, 190),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
    }

    private void CreateSpreadsheet()
    {
        new SpreadsheetForm().Show();
    }

    private void OpenSpreadsheet()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Open spreadsheet",
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*"
        };

        if (dialog.ShowDialog() == DialogResult.OK)
            OpenSpreadsheet(dialog.FileName);
    }

    private void OpenSpreadsheet(string path)
    {
        if (!File.Exists(path))
        {
            MessageBox.Show(
                "This file could not be found.",
                "Slate",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning
            );

            LoadRecentFiles();
            return;
        }

        try
        {
            var form = new SpreadsheetForm(path);
            form.Show();

            AddRecentFile(path);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Could not open the spreadsheet.\n\n{ex.Message}",
                "Slate",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
        }
    }

    private void LoadRecentFiles()
    {
        recentList.Items.Clear();

        try
        {
            if (!File.Exists(recentFilePath))
                return;

            var files = JsonSerializer.Deserialize<List<string>>(
                File.ReadAllText(recentFilePath)
            ) ?? [];

            foreach (string path in files)
            {
                if (File.Exists(path))
                    recentList.Items.Add(path);
            }
        }
        catch
        {
            // Ignore invalid recent-file data.
        }
    }

    private void AddRecentFile(string path)
    {
        var directory = Path.GetDirectoryName(recentFilePath)!;
        Directory.CreateDirectory(directory);

        var files = new List<string>();

        if (File.Exists(recentFilePath))
        {
            try
            {
                files = JsonSerializer.Deserialize<List<string>>(
                    File.ReadAllText(recentFilePath)
                ) ?? [];
            }
            catch
            {
                files = [];
            }
        }

        files.Remove(path);
        files.Insert(0, path);

        if (files.Count > 10)
            files = files.Take(10).ToList();

        File.WriteAllText(
            recentFilePath,
            JsonSerializer.Serialize(files)
        );

        LoadRecentFiles();
    }
}
