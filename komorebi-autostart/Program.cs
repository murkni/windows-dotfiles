using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Windows.Forms;

internal sealed class PromptForm : Form
{
    private const int Radius = 16;
    private const int WmNcLButtonDown = 0x00A1;
    private const int HtCaption = 0x0002;

    public bool StartRequested { get; private set; }

    public PromptForm(Settings settings)
    {
        Text = settings.Title;
        AccessibleName = settings.Title;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        KeyPreview = true;
        ClientSize = new Size(440, 188);
        BackColor = Color.FromArgb(22, 22, 27);
        ForeColor = Color.FromArgb(244, 244, 246);
        Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);

        var titleLabel = new Label
        {
            Text = settings.Title.ToUpperInvariant(),
            Location = new Point(28, 22),
            Size = new Size(384, 18),
            ForeColor = Color.FromArgb(145, 145, 158),
            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point),
            AutoEllipsis = true,
            BackColor = Color.Transparent
        };

        var messageLabel = new Label
        {
            Text = settings.Message,
            Location = new Point(28, 50),
            Size = new Size(384, 48),
            ForeColor = Color.FromArgb(244, 244, 246),
            Font = new Font("Segoe UI Semibold", 13F, FontStyle.Regular, GraphicsUnit.Point),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            BackColor = Color.Transparent
        };

        var divider = new Label
        {
            Location = new Point(28, 110),
            Size = new Size(384, 1),
            BackColor = Color.FromArgb(43, 43, 52)
        };

        var noButton = CreateButton(
            "No",
            new Point(236, 128),
            new Size(84, 38),
            Color.FromArgb(40, 40, 48),
            Color.FromArgb(212, 212, 220));
        noButton.FlatAppearance.BorderSize = 1;
        noButton.FlatAppearance.BorderColor = Color.FromArgb(58, 58, 68);
        noButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(50, 50, 59);
        noButton.FlatAppearance.MouseDownBackColor = Color.FromArgb(34, 34, 41);
        noButton.Click += (sender, args) => DialogResult = DialogResult.No;

        var yesButton = CreateButton(
            "Yes",
            new Point(332, 128),
            new Size(80, 38),
            Color.FromArgb(108, 92, 231),
            Color.White);
        yesButton.FlatAppearance.BorderSize = 0;
        yesButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(126, 111, 241);
        yesButton.FlatAppearance.MouseDownBackColor = Color.FromArgb(91, 76, 207);
        yesButton.Click += (sender, args) =>
        {
            StartRequested = true;
            DialogResult = DialogResult.Yes;
        };

        Controls.Add(titleLabel);
        Controls.Add(messageLabel);
        Controls.Add(divider);
        Controls.Add(noButton);
        Controls.Add(yesButton);

        AcceptButton = noButton;
        CancelButton = noButton;
        ActiveControl = noButton;
        SetRoundedRegion();

        MouseDown += DragWindow;
        titleLabel.MouseDown += DragWindow;
        messageLabel.MouseDown += DragWindow;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        TopMost = true;
        Activate();
    }

    private static Button CreateButton(
        string text,
        Point location,
        Size size,
        Color backColor,
        Color foreColor)
    {
        var button = new Button
        {
            Text = text,
            Name = text.ToLowerInvariant() + "Button",
            Location = location,
            Size = size,
            FlatStyle = FlatStyle.Flat,
            BackColor = backColor,
            ForeColor = foreColor,
            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private void SetRoundedRegion()
    {
        var diameter = Radius * 2;
        var path = new GraphicsPath();
        path.AddArc(0, 0, diameter, diameter, 180, 90);
        path.AddArc(ClientSize.Width - diameter - 1, 0, diameter, diameter, 270, 90);
        path.AddArc(ClientSize.Width - diameter - 1, ClientSize.Height - diameter - 1, diameter, diameter, 0, 90);
        path.AddArc(0, ClientSize.Height - diameter - 1, diameter, diameter, 90, 90);
        path.CloseFigure();

        var roundedRegion = new Region(path);
        if (Region != null)
            Region.Dispose();
        Region = roundedRegion;
        path.Dispose();
    }

    private void DragWindow(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
            return;

        ReleaseCapture();
        SendMessage(Handle, WmNcLButtonDown, new IntPtr(HtCaption), IntPtr.Zero);
    }

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, IntPtr lParam);
}

[DataContract]
internal sealed class Settings
{
    [DataMember(Name = "title")]
    public string Title { get; set; }

    [DataMember(Name = "message")]
    public string Message { get; set; }

    [DataMember(Name = "startScript")]
    public string StartScript { get; set; }
}

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        try
        {
            var appDirectory = Path.GetDirectoryName(Application.ExecutablePath);
            var settings = LoadSettings(Path.Combine(appDirectory, "settings.json"));

            bool startRequested;
            using (var dialog = new PromptForm(settings))
            {
                dialog.ShowDialog();
                startRequested = dialog.StartRequested;
            }

            if (!startRequested)
                return;

            var configRoot = Directory.GetParent(appDirectory).FullName;
            var scriptPath = Path.GetFullPath(Path.Combine(configRoot, settings.StartScript));

            if (!File.Exists(scriptPath))
                throw new FileNotFoundException("Start script was not found.", scriptPath);

            Process.Start(new ProcessStartInfo
            {
                FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
                Arguments = "/d /s /c \"\"" + scriptPath + "\"\"",
                WorkingDirectory = configRoot,
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }
        catch (Exception error)
        {
            MessageBox.Show(
                error.Message,
                "Komorebi autostart",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private static Settings LoadSettings(string path)
    {
        using (var stream = File.OpenRead(path))
        {
            var serializer = new DataContractJsonSerializer(typeof(Settings));
            var settings = (Settings)serializer.ReadObject(stream);

            if (string.IsNullOrWhiteSpace(settings.Title) ||
                string.IsNullOrWhiteSpace(settings.Message) ||
                string.IsNullOrWhiteSpace(settings.StartScript))
            {
                throw new InvalidDataException("Settings contain an empty value.");
            }

            return settings;
        }
    }
}
