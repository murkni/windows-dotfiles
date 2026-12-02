using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[DataContract]
internal sealed class ThemeVariant
{
    [DataMember(Name = "background")]
    public string Background { get; set; }

    [DataMember(Name = "surface")]
    public string Surface { get; set; }

    [DataMember(Name = "header")]
    public string Header { get; set; }

    [DataMember(Name = "border")]
    public string Border { get; set; }

    [DataMember(Name = "hover")]
    public string Hover { get; set; }

    [DataMember(Name = "accent")]
    public string Accent { get; set; }

    [DataMember(Name = "text")]
    public string Text { get; set; }

    [DataMember(Name = "muted")]
    public string Muted { get; set; }

    [DataMember(Name = "dim")]
    public string Dim { get; set; }
}

[DataContract]
internal sealed class ThemeDocument
{
    [DataMember(Name = "name")]
    public string Name { get; set; }

    [DataMember(Name = "mode")]
    public string Mode { get; set; }

    [DataMember(Name = "background")]
    public string Background { get; set; }

    [DataMember(Name = "surface")]
    public string Surface { get; set; }

    [DataMember(Name = "header")]
    public string Header { get; set; }

    [DataMember(Name = "border")]
    public string Border { get; set; }

    [DataMember(Name = "hover")]
    public string Hover { get; set; }

    [DataMember(Name = "accent")]
    public string Accent { get; set; }

    [DataMember(Name = "text")]
    public string Text { get; set; }

    [DataMember(Name = "muted")]
    public string Muted { get; set; }

    [DataMember(Name = "dim")]
    public string Dim { get; set; }

    [DataMember(Name = "dark")]
    public ThemeVariant Dark { get; set; }

    [DataMember(Name = "light")]
    public ThemeVariant Light { get; set; }
}

internal sealed class Palette
{
    public bool IsDark { get; set; }
    public Color Background { get; set; }
    public Color Surface { get; set; }
    public Color Header { get; set; }
    public Color Border { get; set; }
    public Color Hover { get; set; }
    public Color Selected { get; set; }
    public Color Accent { get; set; }
    public Color AccentHover { get; set; }
    public Color OnAccent { get; set; }
    public Color Text { get; set; }
    public Color Muted { get; set; }
    public Color Dim { get; set; }
    public Color Input { get; set; }
    public Color Key { get; set; }
    public Color KeyOther { get; set; }
    public Color Danger { get; set; }
}

internal static class Theme
{
    private static readonly object SyncRoot = new object();
    private static Palette palette = BuildSystemPalette(true, Color.FromArgb(0, 120, 212));
    private static FileSystemWatcher watcher;
    private static System.Threading.Timer reloadTimer;

    public static event EventHandler Changed;

    public static bool IsDark { get { return palette.IsDark; } }
    public static Color Background { get { return palette.Background; } }
    public static Color Surface { get { return palette.Surface; } }
    public static Color Header { get { return palette.Header; } }
    public static Color Border { get { return palette.Border; } }
    public static Color Hover { get { return palette.Hover; } }
    public static Color Selected { get { return palette.Selected; } }
    public static Color Accent { get { return palette.Accent; } }
    public static Color AccentHover { get { return palette.AccentHover; } }
    public static Color OnAccent { get { return palette.OnAccent; } }
    public static Color Text { get { return palette.Text; } }
    public static Color Muted { get { return palette.Muted; } }
    public static Color Dim { get { return palette.Dim; } }
    public static Color Input { get { return palette.Input; } }
    public static Color Key { get { return palette.Key; } }
    public static Color KeyOther { get { return palette.KeyOther; } }
    public static Color Danger { get { return palette.Danger; } }
    public static string CustomName { get; private set; }
    public static string Error { get; private set; }
    public static string ThemePath { get; private set; }

    public static void Initialize(string path)
    {
        string fullPath = null;
        if (!string.IsNullOrWhiteSpace(path))
        {
            fullPath = Path.GetFullPath(path);
            if (!File.Exists(fullPath))
            {
                var alternate = Path.Combine(
                    Directory.GetParent(Path.GetDirectoryName(fullPath)).FullName,
                    "keybinds-helper.theme.json");
                if (File.Exists(alternate))
                    fullPath = alternate;
            }
        }

        if (string.Equals(ThemePath, fullPath, StringComparison.OrdinalIgnoreCase) && watcher != null)
        {
            Refresh();
            return;
        }

        if (watcher != null)
        {
            watcher.Changed -= ScheduleRefresh;
            watcher.Created -= ScheduleRefresh;
            watcher.Deleted -= ScheduleRefresh;
            watcher.Renamed -= ScheduleRefresh;
            watcher.Dispose();
            watcher = null;
        }
        if (reloadTimer != null)
        {
            reloadTimer.Dispose();
            reloadTimer = null;
        }

        ThemePath = fullPath;
        Refresh();
        if (string.IsNullOrEmpty(ThemePath))
            return;

        var directory = Path.GetDirectoryName(ThemePath);
        if (!Directory.Exists(directory))
            return;
        watcher = new FileSystemWatcher(directory, Path.GetFileName(ThemePath))
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName,
            EnableRaisingEvents = true
        };
        watcher.Changed += ScheduleRefresh;
        watcher.Created += ScheduleRefresh;
        watcher.Deleted += ScheduleRefresh;
        watcher.Renamed += ScheduleRefresh;

        reloadTimer = new System.Threading.Timer(state => Refresh(), null, 250, Timeout.Infinite);
    }

    public static void Refresh()
    {
        Palette next;
        string customName = null;
        string error = null;
        try
        {
            var dark = IsSystemDark();
            ThemeDocument document = null;
            if (!string.IsNullOrEmpty(ThemePath) && File.Exists(ThemePath))
            {
                using (var stream = File.OpenRead(ThemePath))
                {
                    var serializer = new DataContractJsonSerializer(typeof(ThemeDocument));
                    document = (ThemeDocument)serializer.ReadObject(stream);
                }
                dark = ResolveDark(document == null ? null : document.Mode, dark);
                customName = document == null || string.IsNullOrWhiteSpace(document.Name)
                    ? Path.GetFileName(ThemePath)
                    : document.Name;
            }

            next = BuildSystemPalette(dark, GetSystemAccent());
            if (document != null)
            {
                ThemeVariant variant;
                if (document.Dark != null || document.Light != null)
                    variant = dark ? document.Dark : document.Light;
                else
                    variant = new ThemeVariant
                    {
                        Background = document.Background,
                        Surface = document.Surface,
                        Header = document.Header,
                        Border = document.Border,
                        Hover = document.Hover,
                        Accent = document.Accent,
                        Text = document.Text,
                        Muted = document.Muted,
                        Dim = document.Dim
                    };
                ApplyVariant(next, variant);
            }
        }
        catch (Exception exception)
        {
            next = BuildSystemPalette(IsSystemDark(), GetSystemAccent());
            error = "Theme: " + exception.Message;
        }

        lock (SyncRoot)
        {
            palette = next;
            CustomName = customName;
            Error = error;
        }

        var handler = Changed;
        if (handler != null)
            handler(null, EventArgs.Empty);
    }

    public static void Apply(Control root)
    {
        ApplyControl(root);
        foreach (Control child in root.Controls)
            Apply(child);
    }

    private static void ApplyControl(Control control)
    {
        var role = control.Tag as string;
        switch (role)
        {
            case "background":
                control.BackColor = Background;
                break;
            case "surface":
                control.BackColor = Surface;
                break;
            case "header":
                control.BackColor = Header;
                break;
            case "input":
                control.BackColor = Input;
                control.ForeColor = Text;
                break;
            case "text":
                control.ForeColor = Text;
                break;
            case "muted":
                control.ForeColor = Muted;
                break;
            case "dim":
                control.ForeColor = Dim;
                break;
            case "accent":
                control.BackColor = Accent;
                control.ForeColor = OnAccent;
                break;
            case "danger":
                control.ForeColor = Muted;
                break;
        }

        var button = control as Button;
        if (button != null && button.FlatStyle == FlatStyle.Flat)
        {
            if (role == "accent")
            {
                button.FlatAppearance.MouseOverBackColor = AccentHover;
                button.FlatAppearance.MouseDownBackColor = Mix(Accent, Color.Black, 0.12F);
            }
            else if (role == "danger")
            {
                button.FlatAppearance.MouseOverBackColor = Danger;
                button.FlatAppearance.MouseDownBackColor = Mix(Danger, Color.Black, 0.12F);
            }
            else
            {
                button.FlatAppearance.MouseOverBackColor = Hover;
                button.FlatAppearance.MouseDownBackColor = Selected;
            }
        }

        if (control is BindingView || control is KeyboardView)
            control.Invalidate();
    }

    private static void ScheduleRefresh(object sender, FileSystemEventArgs args)
    {
        var timer = reloadTimer;
        if (timer == null)
            return;
        try
        {
            timer.Change(250, Timeout.Infinite);
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private static bool ResolveDark(string mode, bool systemDark)
    {
        if (string.Equals(mode, "dark", StringComparison.OrdinalIgnoreCase))
            return true;
        if (string.Equals(mode, "light", StringComparison.OrdinalIgnoreCase))
            return false;
        return systemDark;
    }

    private static void ApplyVariant(Palette target, ThemeVariant variant)
    {
        if (variant == null)
            return;
        target.Background = ReadColor(variant.Background, target.Background);
        target.Surface = ReadColor(variant.Surface, target.Surface);
        target.Header = ReadColor(variant.Header, target.Header);
        target.Border = ReadColor(variant.Border, target.Border);
        target.Hover = ReadColor(variant.Hover, target.Hover);
        target.Accent = ReadColor(variant.Accent, target.Accent);
        target.Text = ReadColor(variant.Text, target.Text);
        target.Muted = ReadColor(variant.Muted, target.Muted);
        target.Dim = ReadColor(variant.Dim, target.Dim);
        FinishPalette(target);
    }

    private static Palette BuildSystemPalette(bool dark, Color accent)
    {
        var result = new Palette
        {
            IsDark = dark,
            Background = dark ? Color.FromArgb(18, 18, 23) : Color.FromArgb(246, 247, 250),
            Surface = dark ? Color.FromArgb(27, 27, 35) : Color.FromArgb(255, 255, 255),
            Header = dark ? Color.FromArgb(23, 23, 29) : Color.FromArgb(239, 241, 245),
            Border = dark ? Color.FromArgb(48, 48, 60) : Color.FromArgb(216, 219, 227),
            Hover = dark ? Color.FromArgb(37, 37, 48) : Color.FromArgb(230, 233, 240),
            Accent = dark ? accent : Darken(accent, 0.1F),
            Text = dark ? Color.FromArgb(244, 244, 248) : Color.FromArgb(28, 30, 36),
            Muted = dark ? Color.FromArgb(151, 151, 166) : Color.FromArgb(91, 95, 108),
            Dim = dark ? Color.FromArgb(113, 113, 128) : Color.FromArgb(125, 129, 141),
            Danger = dark ? Color.FromArgb(196, 72, 79) : Color.FromArgb(196, 55, 64)
        };
        FinishPalette(result);
        return result;
    }

    private static void FinishPalette(Palette value)
    {
        value.AccentHover = Lighten(value.Accent, 0.1F);
        value.OnAccent = Luminance(value.Accent) > 0.58F ? Color.FromArgb(24, 24, 28) : Color.White;
        value.Selected = Mix(value.Surface, value.Accent, value.IsDark ? 0.23F : 0.14F);
        value.Input = Mix(value.Surface, value.Text, value.IsDark ? 0.035F : 0.025F);
        value.Key = Mix(value.Surface, value.Text, value.IsDark ? 0.055F : 0.035F);
        value.KeyOther = Mix(value.Surface, value.Accent, value.IsDark ? 0.14F : 0.1F);
    }

    private static Color ReadColor(string text, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(text))
            return fallback;
        var value = text.Trim().TrimStart('#');
        if (value.Length == 3)
            value = new string(value[0], 2) + new string(value[1], 2) + new string(value[2], 2);
        if (value.Length == 6)
            value = "FF" + value;
        if (value.Length != 8)
            return fallback;
        return Color.FromArgb(
            int.Parse(value.Substring(0, 2), System.Globalization.NumberStyles.HexNumber),
            int.Parse(value.Substring(2, 2), System.Globalization.NumberStyles.HexNumber),
            int.Parse(value.Substring(4, 2), System.Globalization.NumberStyles.HexNumber),
            int.Parse(value.Substring(6, 2), System.Globalization.NumberStyles.HexNumber));
    }

    private static bool IsSystemDark()
    {
        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                if (key != null)
                    return Convert.ToInt32(key.GetValue("AppsUseLightTheme", 1)) == 0;
            }
        }
        catch
        {
        }
        return true;
    }

    private static Color GetSystemAccent()
    {
        try
        {
            var parameters = new DwmColorizationParameters();
            if (DwmGetColorizationParameters(ref parameters) == 0)
                return FromBgr(parameters.ColorizationColor);
        }
        catch
        {
        }

        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM"))
            {
                if (key != null)
                    return FromBgr(Convert.ToUInt32(key.GetValue("AccentColor", 0xFF0078D4)));
            }
        }
        catch
        {
        }
        return Color.FromArgb(0, 120, 212);
    }

    private static Color FromBgr(uint value)
    {
        return Color.FromArgb(
            255,
            (byte)(value & 0xFF),
            (byte)((value >> 8) & 0xFF),
            (byte)((value >> 16) & 0xFF));
    }

    private static Color Mix(Color first, Color second, float amount)
    {
        return Color.FromArgb(
            (int)(first.A + (second.A - first.A) * amount),
            (int)(first.R + (second.R - first.R) * amount),
            (int)(first.G + (second.G - first.G) * amount),
            (int)(first.B + (second.B - first.B) * amount));
    }

    private static Color Lighten(Color color, float amount)
    {
        return Mix(color, Color.White, amount);
    }

    private static Color Darken(Color color, float amount)
    {
        return Mix(color, Color.Black, amount);
    }

    private static float Luminance(Color color)
    {
        return (0.2126F * color.R + 0.7152F * color.G + 0.0722F * color.B) / 255F;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DwmColorizationParameters
    {
        public uint ColorizationColor;
        public uint AfterGlowColor;
        public uint GlassBlurIntensity;
        public uint WindowOpaqueBlend;
        [MarshalAs(UnmanagedType.Bool)]
        public bool Enabled;
        [MarshalAs(UnmanagedType.Bool)]
        public bool Transition;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetColorizationParameters(ref DwmColorizationParameters parameters);
}
