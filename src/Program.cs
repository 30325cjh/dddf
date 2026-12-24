using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;

namespace SWFPlayer;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new PlayerForm());
    }
}

internal sealed class PlayerForm : Form
{
    private readonly Label selectedLabel = new();
    private readonly ListBox recentList = new();
    private readonly Button playButton = new();
    private string? selectedFile;
    private readonly string historyPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SWFPlayer", "recent.json");
    private readonly List<string> history = new();

    public PlayerForm()
    {
        Text = "SWF Player";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(620, 440);
        Size = new Size(760, 540);
        BackColor = Color.FromArgb(19, 22, 31);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10F);
        AllowDrop = true;
        DragEnter += OnDragEnter;
        DragDrop += OnDragDrop;
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.Control && e.KeyCode == Keys.O) ChooseFile(); };

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 1, RowCount = 4 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        Controls.Add(root);

        var heading = new Panel { Dock = DockStyle.Fill };
        var title = new Label { Text = "SWF PLAYER", Font = new Font("Segoe UI", 24F, FontStyle.Bold), ForeColor = Color.White, AutoSize = true, Location = new Point(0, 0) };
        var subtitle = new Label { Text = "FLASH GAME LAUNCHER  ·  RUFFLE ENGINE", Font = new Font("Segoe UI", 9F), ForeColor = Color.FromArgb(150, 160, 180), AutoSize = true, Location = new Point(3, 48) };
        heading.Controls.Add(title);
        heading.Controls.Add(subtitle);
        root.Controls.Add(heading, 0, 0);

        var dropPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(31, 36, 49), Padding = new Padding(18) };
        var dropTitle = new Label { Text = "SWF 게임 파일을 선택하거나 여기에 끌어놓으세요", Dock = DockStyle.Top, Height = 34, ForeColor = Color.White, Font = new Font("Segoe UI", 12F, FontStyle.Bold) };
        selectedLabel.Text = "선택된 파일 없음";
        selectedLabel.Dock = DockStyle.Fill;
        selectedLabel.ForeColor = Color.FromArgb(160, 170, 190);
        selectedLabel.AutoEllipsis = true;
        selectedLabel.TextAlign = ContentAlignment.MiddleLeft;
        dropPanel.Controls.Add(selectedLabel);
        dropPanel.Controls.Add(dropTitle);
        root.Controls.Add(dropPanel, 0, 1);

        var recentPanel = new Panel { Dock = DockStyle.Fill };
        var recentTitle = new Label { Text = "최근 실행", Dock = DockStyle.Top, Height = 36, Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = Color.FromArgb(220, 225, 235) };
        recentList.Dock = DockStyle.Fill;
        recentList.BackColor = Color.FromArgb(27, 31, 43);
        recentList.ForeColor = Color.White;
        recentList.BorderStyle = BorderStyle.None;
        recentList.DoubleClick += (_, _) => { if (recentList.SelectedItem is string p && File.Exists(p)) { SelectFile(p); LaunchGame(); } };
        recentPanel.Controls.Add(recentList);
        recentPanel.Controls.Add(recentTitle);
        root.Controls.Add(recentPanel, 0, 2);

        var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Padding = new Padding(0, 12, 0, 0) };
        playButton.Text = "게임 실행";
        playButton.Width = 140;
        playButton.Height = 42;
        playButton.Enabled = false;
        playButton.BackColor = Color.FromArgb(91, 105, 255);
        playButton.ForeColor = Color.White;
        playButton.FlatStyle = FlatStyle.Flat;
        playButton.FlatAppearance.BorderSize = 0;
        playButton.Click += (_, _) => LaunchGame();
        var openButton = MakeButton("파일 열기", Color.FromArgb(48, 56, 74));
        openButton.Click += (_, _) => ChooseFile();
        var clearButton = MakeButton("기록 삭제", Color.FromArgb(48, 56, 74));
        clearButton.Click += (_, _) => { history.Clear(); recentList.Items.Clear(); SaveHistory(); };
        footer.Controls.Add(playButton);
        footer.Controls.Add(openButton);
        footer.Controls.Add(clearButton);
        root.Controls.Add(footer, 0, 3);

        LoadHistory();
    }

    private static Button MakeButton(string text, Color color) => new()
    {
        Text = text, Width = 110, Height = 42, BackColor = color, ForeColor = Color.White,
        FlatStyle = FlatStyle.Flat, Margin = new Padding(8, 0, 0, 0)
    };

    private void ChooseFile()
    {
        using var dialog = new OpenFileDialog { Title = "SWF 게임 선택", Filter = "Flash 게임 (*.swf)|*.swf|모든 파일 (*.*)|*.*" };
        if (dialog.ShowDialog(this) == DialogResult.OK) SelectFile(dialog.FileName);
    }

    private void OnDragEnter(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true) e.Effect = DragDropEffects.Copy;
    }

    private void OnDragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is string[] files)
        {
            var swf = files.FirstOrDefault(f => string.Equals(Path.GetExtension(f), ".swf", StringComparison.OrdinalIgnoreCase));
            if (swf != null) SelectFile(swf);
        }
    }

    private void SelectFile(string path)
    {
        if (!File.Exists(path) || !string.Equals(Path.GetExtension(path), ".swf", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(this, "유효한 SWF 파일을 선택해 주세요.", "SWF Player", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        selectedFile = Path.GetFullPath(path);
        selectedLabel.Text = selectedFile;
        selectedLabel.ForeColor = Color.White;
        playButton.Enabled = true;
        history.RemoveAll(p => string.Equals(p, selectedFile, StringComparison.OrdinalIgnoreCase));
        history.Insert(0, selectedFile);
        if (history.Count > 20) history.RemoveRange(20, history.Count - 20);
        RefreshHistory();
        SaveHistory();
    }

    private void LaunchGame()
    {
        if (selectedFile == null || !File.Exists(selectedFile)) return;
        try
        {
            string exe = EngineManager.GetRuffleExecutable();
            var start = new ProcessStartInfo { FileName = exe, WorkingDirectory = Path.GetDirectoryName(exe)!, UseShellExecute = false };
            start.ArgumentList.Add(selectedFile);
            Process.Start(start);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "게임 실행에 실패했습니다.\n\n" + ex.Message, "SWF Player 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LoadHistory()
    {
        try
        {
            if (File.Exists(historyPath))
            {
                var items = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(historyPath));
                if (items != null) history.AddRange(items.Where(File.Exists).Where(p => Path.GetExtension(p).Equals(".swf", StringComparison.OrdinalIgnoreCase)).Take(20));
            }
        }
        catch { /* Ignore a damaged history file. */ }
        RefreshHistory();
    }

    private void RefreshHistory()
    {
        recentList.BeginUpdate();
        recentList.Items.Clear();
        foreach (string path in history) recentList.Items.Add(path);
        recentList.EndUpdate();
    }

    private void SaveHistory()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(historyPath)!);
            File.WriteAllText(historyPath, JsonSerializer.Serialize(history));
        }
        catch { /* Recent history is optional. */ }
    }
}

internal static class EngineManager
{
    private const string ResourceName = "SWFPlayer.EngineBundle.zip";
    private const string Version = "Ruffle-0.8.0";

    public static string GetRuffleExecutable()
    {
        string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SWFPlayer", Version);
        string marker = Path.Combine(root, ".complete");
        string? cached = FindRuffle(root);
        if (File.Exists(marker) && cached != null) return cached;

        if (Directory.Exists(root)) Directory.Delete(root, true);
        Directory.CreateDirectory(root);
        try
        {
            using Stream resource = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
                ?? throw new InvalidOperationException("Ruffle 엔진이 EXE에 포함되지 않았습니다.");
            using var archive = new ZipArchive(resource, ZipArchiveMode.Read);
            string prefix = Path.GetFullPath(root) + Path.DirectorySeparatorChar;
            foreach (var entry in archive.Entries)
            {
                string destination = Path.GetFullPath(Path.Combine(root, entry.FullName));
                if (!destination.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("엔진 압축 파일의 경로가 안전하지 않습니다.");
                if (string.IsNullOrEmpty(entry.Name)) { Directory.CreateDirectory(destination); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                using var input = entry.Open();
                using var output = File.Create(destination);
                input.CopyTo(output);
            }
            string? exe = FindRuffle(root);
            if (exe == null) throw new FileNotFoundException("Ruffle 실행 파일을 찾지 못했습니다.");
            File.WriteAllText(marker, Version);
            return exe;
        }
        catch
        {
            try { Directory.Delete(root, true); } catch { }
            throw;
        }
    }

    private static string? FindRuffle(string root) =>
        Directory.Exists(root) ? Directory.GetFiles(root, "ruffle.exe", SearchOption.AllDirectories).FirstOrDefault() : null;
}
