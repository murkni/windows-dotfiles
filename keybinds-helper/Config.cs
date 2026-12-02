using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;

[DataContract]
internal sealed class HelperSettings
{
    public HelperSettings()
    {
        WhkdConfig = @"%USERPROFILE%\.config\whkdrc";
        KomorebiConfig = @"%USERPROFILE%\.config\komorebi\komorebi.json";
        GesturesScript = @"%USERPROFILE%\.config\scripts\gestures.ps1";
        CustomBindings = "custom-bindings.json";
        Theme = "theme.json";
    }

    [DataMember(Name = "whkdConfig")]
    public string WhkdConfig { get; set; }

    [DataMember(Name = "komorebiConfig")]
    public string KomorebiConfig { get; set; }

    [DataMember(Name = "gesturesScript")]
    public string GesturesScript { get; set; }

    [DataMember(Name = "customBindings")]
    public string CustomBindings { get; set; }

    [DataMember(Name = "theme")]
    public string Theme { get; set; }
}

[DataContract]
internal sealed class CustomBinding
{
    [DataMember(Name = "input")]
    public string Input { get; set; }

    [DataMember(Name = "action")]
    public string Action { get; set; }

    [DataMember(Name = "description")]
    public string Description { get; set; }
}

internal sealed class BindingEntry
{
    public string Kind { get; set; }
    public string Glyph { get; set; }
    public string Input { get; set; }
    public string RawInput { get; set; }
    public string Action { get; set; }
    public string Description { get; set; }
    public string Category { get; set; }
    public string Command { get; set; }
    public CustomBinding Custom { get; set; }
}

internal sealed class WorkspaceInfo
{
    public int Index { get; set; }
    public string Name { get; set; }
    public string Layout { get; set; }
}

internal sealed class RepositoryData
{
    public RepositoryData()
    {
        Keybinds = new List<BindingEntry>();
        Gestures = new List<BindingEntry>();
        Workspaces = new List<WorkspaceInfo>();
        Warnings = new List<string>();
    }

    public List<BindingEntry> Keybinds { get; set; }
    public List<BindingEntry> Gestures { get; set; }
    public List<WorkspaceInfo> Workspaces { get; set; }
    public List<string> Warnings { get; set; }
}

[DataContract]
internal sealed class KomorebiConfig
{
    [DataMember(Name = "monitors")]
    public List<MonitorConfig> Monitors { get; set; }
}

[DataContract]
internal sealed class MonitorConfig
{
    [DataMember(Name = "workspaces")]
    public List<WorkspaceConfig> Workspaces { get; set; }
}

[DataContract]
internal sealed class WorkspaceConfig
{
    [DataMember(Name = "name")]
    public string Name { get; set; }

    [DataMember(Name = "layout")]
    public string Layout { get; set; }
}

internal sealed class DescriptionInfo
{
    public string Glyph { get; set; }
    public string Action { get; set; }
    public string Description { get; set; }
    public string Category { get; set; }
}

internal static class SettingsStore
{
    public static HelperSettings Load(string appDirectory)
    {
        var path = Path.Combine(appDirectory, "settings.json");
        if (!File.Exists(path))
            return new HelperSettings();

        using (var stream = File.OpenRead(path))
        {
            var serializer = new DataContractJsonSerializer(typeof(HelperSettings));
            var settings = (HelperSettings)serializer.ReadObject(stream) ?? new HelperSettings();
            Normalize(settings);
            return settings;
        }
    }

    public static void Save(string appDirectory, HelperSettings settings)
    {
        Normalize(settings);
        WriteJson(Path.Combine(appDirectory, "settings.json"), settings);
    }

    private static void Normalize(HelperSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.WhkdConfig))
            settings.WhkdConfig = @"%USERPROFILE%\.config\whkdrc";
        if (string.IsNullOrWhiteSpace(settings.KomorebiConfig))
            settings.KomorebiConfig = @"%USERPROFILE%\.config\komorebi\komorebi.json";
        if (string.IsNullOrWhiteSpace(settings.GesturesScript))
            settings.GesturesScript = @"%USERPROFILE%\.config\scripts\gestures.ps1";
        if (string.IsNullOrWhiteSpace(settings.CustomBindings))
            settings.CustomBindings = "custom-bindings.json";
        if (settings.Theme == null)
            settings.Theme = "theme.json";
    }

    private static void WriteJson(string path, object value)
    {
        var serializer = new DataContractJsonSerializer(value.GetType());
        using (var stream = File.Create(path))
            serializer.WriteObject(stream, value);
    }
}

internal static class CustomStore
{
    public static List<CustomBinding> Load(string path)
    {
        if (!File.Exists(path))
            return new List<CustomBinding>();

        using (var stream = File.OpenRead(path))
        {
            var serializer = new DataContractJsonSerializer(typeof(List<CustomBinding>));
            return (List<CustomBinding>)serializer.ReadObject(stream) ?? new List<CustomBinding>();
        }
    }

    public static void Save(string path, List<CustomBinding> bindings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var serializer = new DataContractJsonSerializer(typeof(List<CustomBinding>));
        using (var stream = File.Create(path))
            serializer.WriteObject(stream, bindings);
    }
}

internal static class ConfigRepository
{
    public static RepositoryData Load(HelperSettings settings, string appDirectory)
    {
        var data = new RepositoryData();
        data.Workspaces = LoadWorkspaces(ResolvePath(settings.KomorebiConfig, appDirectory, false), data.Warnings);

        var functionBindings = new Dictionary<string, BindingEntry>(StringComparer.OrdinalIgnoreCase);
        data.Keybinds = LoadWhkd(ResolvePath(settings.WhkdConfig, appDirectory, false), data.Workspaces, functionBindings, data.Warnings);
        data.Gestures = LoadGestures(ResolvePath(settings.GesturesScript, appDirectory, false), functionBindings, data.Warnings);
        return data;
    }

    public static string ResolvePath(string path, string appDirectory, bool relativeToApp)
    {
        var expanded = Environment.ExpandEnvironmentVariables(path);
        if (!Path.IsPathRooted(expanded))
        {
            var baseDirectory = relativeToApp ? appDirectory : Directory.GetParent(appDirectory).FullName;
            expanded = Path.Combine(baseDirectory, expanded);
        }
        return Path.GetFullPath(expanded);
    }

    public static BindingEntry FromCustom(CustomBinding binding)
    {
        return new BindingEntry
        {
            Kind = "Custom",
            Glyph = "☆",
            Input = FormatKey(binding.Input),
            RawInput = binding.Input,
            Action = binding.Action,
            Description = string.IsNullOrWhiteSpace(binding.Description) ? "Custom entry" : binding.Description,
            Category = "Custom",
            Custom = binding
        };
    }

    private static List<WorkspaceInfo> LoadWorkspaces(string path, List<string> warnings)
    {
        var workspaces = new List<WorkspaceInfo>();
        try
        {
            using (var stream = File.OpenRead(path))
            {
                var serializer = new DataContractJsonSerializer(typeof(KomorebiConfig));
                var config = (KomorebiConfig)serializer.ReadObject(stream);
                if (config != null && config.Monitors != null && config.Monitors.Count > 0 && config.Monitors[0].Workspaces != null)
                {
                    var index = 0;
                    foreach (var workspace in config.Monitors[0].Workspaces)
                    {
                        workspaces.Add(new WorkspaceInfo
                        {
                            Index = index,
                            Name = string.IsNullOrWhiteSpace(workspace.Name) ? (index + 1).ToString() : workspace.Name,
                            Layout = string.IsNullOrWhiteSpace(workspace.Layout) ? "BSP" : workspace.Layout
                        });
                        index++;
                    }
                }
            }
        }
        catch (Exception error)
        {
            warnings.Add("Komorebi config: " + error.Message);
        }
        return workspaces;
    }

    private static List<BindingEntry> LoadWhkd(
        string path,
        List<WorkspaceInfo> workspaces,
        Dictionary<string, BindingEntry> functionBindings,
        List<string> warnings)
    {
        var entries = new List<BindingEntry>();
        DescriptionInfo annotation = null;
        try
        {
            foreach (var sourceLine in File.ReadAllLines(path))
            {
                var line = sourceLine.Trim();
                if (line.Length == 0)
                    continue;
                if (line.StartsWith("#"))
                {
                    annotation = ParseDescriptionComment(line);
                    continue;
                }
                if (line.StartsWith("."))
                {
                    annotation = null;
                    continue;
                }

                var separator = line.IndexOf(':');
                if (separator <= 0)
                    continue;

                var key = line.Substring(0, separator).Trim();
                var command = line.Substring(separator + 1).Trim();
                if (key.Length == 0 || command.Length == 0)
                    continue;

                var description = DescribeCommand(command, workspaces);
                if (annotation != null)
                {
                    description.Action = annotation.Action;
                    description.Description = annotation.Description;
                }
                annotation = null;
                var entry = new BindingEntry
                {
                    Kind = "Keybind",
                    Glyph = description.Glyph,
                    Input = FormatKey(key),
                    RawInput = key,
                    Action = description.Action,
                    Description = description.Description,
                    Category = description.Category,
                    Command = command
                };

                if (IsFunctionGestureKey(key))
                    functionBindings[key] = entry;
                else
                    entries.Add(entry);
            }
        }
        catch (Exception error)
        {
            warnings.Add("whkd config: " + error.Message);
        }
        return entries;
    }

    private static List<BindingEntry> LoadGestures(
        string path,
        Dictionary<string, BindingEntry> functionBindings,
        List<string> warnings)
    {
        var gestures = new List<BindingEntry>();
        DescriptionInfo annotation = null;
        try
        {
            var pattern = new Regex(
                @"^\s*'(?<name>[^']+)'\s*=\s*0x(?<value>[0-9A-Fa-f]+)\s*#\s*(?<comment>.*)$");
            foreach (var sourceLine in File.ReadAllLines(path))
            {
                var line = sourceLine.Trim();
                if (line.Length == 0)
                    continue;
                if (line.StartsWith("#"))
                {
                    annotation = ParseDescriptionComment(line);
                    continue;
                }

                var match = pattern.Match(sourceLine);
                if (!match.Success)
                    continue;

                var registryName = match.Groups["name"].Value;
                var value = int.Parse(match.Groups["value"].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                var virtualKey = (value >> 16) & 0xFF;
                var functionKey = GetFunctionKey(virtualKey);
                if (functionKey == null)
                    continue;

                var comment = match.Groups["comment"].Value;
                var colon = comment.IndexOf(':');
                var hint = colon >= 0 ? comment.Substring(colon + 1).Trim() : comment;
                BindingEntry binding;
                var action = hint;
                var description = "Touchpad gesture · " + functionKey;
                if (functionBindings.TryGetValue(functionKey, out binding))
                {
                    action = binding.Action;
                    description = binding.Description + " · " + functionKey;
                }
                if (annotation != null)
                {
                    action = annotation.Action;
                    description = annotation.Description + " · " + functionKey;
                }
                annotation = null;

                var fingerCount = registryName.StartsWith("Three", StringComparison.OrdinalIgnoreCase) ? 3 : 4;
                gestures.Add(new BindingEntry
                {
                    Kind = "Gesture",
                    Glyph = fingerCount == 3 ? "☝" : "✋",
                    Input = GetGestureLabel(registryName),
                    RawInput = registryName,
                    Action = action,
                    Description = description,
                    Category = "Touchpad",
                    Command = binding == null ? string.Empty : binding.Command
                });
            }
        }
        catch (Exception error)
        {
            warnings.Add("Gestures config: " + error.Message);
        }
        return gestures;
    }

    private static DescriptionInfo ParseDescriptionComment(string line)
    {
        const string prefix = "# keybinds-helper:";
        if (!line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return null;

        var value = line.Substring(prefix.Length).Trim();
        var separator = value.IndexOf('|');
        if (separator <= 0 || separator == value.Length - 1)
            return null;

        var action = value.Substring(0, separator).Trim();
        var description = value.Substring(separator + 1).Trim();
        if (action.Length == 0 || description.Length == 0)
            return null;

        return new DescriptionInfo
        {
            Action = action,
            Description = description
        };
    }

    private static DescriptionInfo DescribeCommand(string command, List<WorkspaceInfo> workspaces)
    {
        var lower = command.ToLowerInvariant();

        if (lower.Contains("keybinds-helper.exe"))
            return Info("⌨", "Open Keybinds", "Show this helper", "Helper");
        if (lower.Contains("taskkill") && lower.Contains("whkd"))
            return Info("⚙", "Restart whkd", "Reload the hotkey configuration", "Service");
        if (lower.Contains("reload-configuration"))
            return Info("⚙", "Reload Komorebi", "Reload the window manager configuration", "Service");
        if (lower.Contains("toggle-shortcuts"))
            return Info("⚙", "Toggle shortcuts", "Enable or disable Komorebi shortcuts", "Service");
        if (lower.Contains("toggle-pause"))
            return Info("⚙", "Pause / resume", "Pause or resume Komorebi", "Service");

        if (lower.Contains("focus-workspace"))
            return WorkspaceInfo(command, workspaces, false);
        if (lower.Contains("move-to-workspace"))
            return WorkspaceInfo(command, workspaces, true);
        if (lower.Contains("cycle-workspace previous"))
            return Info("◀", "Previous workspace", "Cycle to the previous workspace", "Workspaces");
        if (lower.Contains("cycle-workspace next"))
            return Info("▶", "Next workspace", "Cycle to the next workspace", "Workspaces");

        if (lower.Contains("resize-axis"))
        {
            var horizontal = lower.Contains("horizontal");
            var decrease = lower.Contains("decrease");
            var axis = horizontal ? "horizontally" : "vertically";
            return Info("↔", "Resize " + (decrease ? "−" : "+"), "Resize the active window " + axis + " · " + (decrease ? "decrease" : "increase"), "Resize");
        }
        if (lower.Contains("stack-all"))
            return Info("▤", "Stack all windows", "Stack all windows in the current workspace", "Groups");
        if (lower.Contains("cycle-stack next"))
            return Info("▤", "Next in stack", "Cycle to the next window in the stack", "Groups");
        if (lower.Contains("unstack"))
            return Info("▤", "Unstack windows", "Return stacked windows to the layout", "Groups");
        if (lower.Contains("cycle-layout"))
            return Info("▦", "Cycle layout", "Cycle the workspace layout", "Layout");
        if (lower.Contains("flip-layout vertical"))
            return Info("▦", "Flip vertically", "Flip the layout on the vertical axis", "Layout");
        if (lower.Contains("flip-layout horizontal"))
            return Info("▦", "Flip horizontally", "Flip the layout on the horizontal axis", "Layout");
        if (lower.Contains("retile"))
            return Info("▦", "Retile", "Recalculate the workspace layout", "Layout");

        if (lower.Contains("toggle-maximize"))
            return Info("◪", "Toggle maximize", "Maximize or restore the active window", "Window");
        if (lower.Contains("toggle-float"))
            return Info("◪", "Toggle floating", "Switch the active window between tiled and floating", "Window");
        if (lower.Contains("toggle-monocle"))
            return Info("◪", "Toggle monocle", "Toggle the monocle layout", "Window");
        if (lower.TrimEnd().EndsWith(" close"))
            return Info("✕", "Close window", "Close the active window", "Window");
        if (lower.Contains("focus left"))
            return Info("◀", "Focus left", "Move focus to the window on the left", "Focus");
        if (lower.Contains("focus right"))
            return Info("▶", "Focus right", "Move focus to the window on the right", "Focus");
        if (lower.Contains("focus up"))
            return Info("▲", "Focus up", "Move focus to the window above", "Focus");
        if (lower.Contains("focus down"))
            return Info("▼", "Focus down", "Move focus to the window below", "Focus");
        if (lower.Contains("move left"))
            return Info("⇦", "Move left", "Move the active window left", "Swap");
        if (lower.Contains("move right"))
            return Info("⇨", "Move right", "Move the active window right", "Swap");
        if (lower.Contains("move up"))
            return Info("⇧", "Move up", "Move the active window up", "Swap");
        if (lower.Contains("move down"))
            return Info("⇩", "Move down", "Move the active window down", "Swap");

        if (lower.Contains("ms-screenclip"))
            return Info("▣", "Screenshot", "Open the Windows screenshot tool", "Screenshot");
        if (lower.Contains("wt.exe"))
            return Info("▷", "Windows Terminal", "Open a new terminal", "Applications");
        if (lower.Contains("shell:appsfolder") && lower.Contains("files_"))
            return Info("▷", "File Explorer", "Open File Explorer", "Applications");
        if (lower.Contains("files-stable") && lower.Contains("desktop\\work"))
            return Info("▷", "Work folder", "Open the Work folder", "Applications");
        if (lower.Contains("chrome.exe"))
            return Info("▷", "Google Chrome", "Open Chrome", "Applications");
        if (lower.Contains("tg://"))
            return Info("▷", "Telegram", "Open Telegram", "Applications");
        if (lower.Contains("ms-settings:sound"))
            return Info("▷", "Sound settings", "Open Windows sound settings", "Applications");
        if (lower.Contains("hiddify.exe"))
            return Info("▷", "Hiddify", "Open Hiddify", "Applications");
        if (lower.Contains("clipboard/history"))
            return Info("▷", "Clipboard history", "Toggle the clipboard history window", "Applications");
        if (lower.Contains("ws-next.ps1"))
            return Info("▶", "Next workspace", "Move to the next workspace", "Gestures");
        if (lower.Contains("ws-prev.ps1"))
            return Info("◀", "Previous workspace", "Move to the previous workspace", "Gestures");
        if (lower.Contains("close-window.ps1"))
            return Info("✕", "Close window", "Close the active window", "Gestures");
        if (lower.Contains("minimize-window.ps1"))
            return Info("▽", "Minimize window", "Minimize the active window", "Gestures");
        if (lower.Contains("fullscreen.ps1"))
            return Info("◪", "Toggle fullscreen", "Toggle fullscreen for the active window", "Gestures");
        if (lower.Contains("float-toggle.ps1"))
            return Info("◪", "Toggle floating", "Switch between tiled and floating", "Gestures");

        return Info("▷", "Run command", command, "Other");
    }

    private static DescriptionInfo WorkspaceInfo(string command, List<WorkspaceInfo> workspaces, bool move)
    {
        var parts = command.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var index = 0;
        int.TryParse(parts[parts.Length - 1], out index);
        var workspace = workspaces.FirstOrDefault(item => item.Index == index);
        var name = workspace == null ? (index + 1).ToString() : workspace.Name;
        var layout = workspace == null ? string.Empty : " · " + workspace.Layout + " layout";
        return Info(
            "▦",
            (move ? "Move to workspace " : "Workspace ") + name,
            (move ? "Move the active window to workspace " : "Focus workspace ") + name + layout,
            "Workspaces");
    }

    private static DescriptionInfo Info(string glyph, string action, string description, string category)
    {
        return new DescriptionInfo
        {
            Glyph = glyph,
            Action = action,
            Description = description,
            Category = category
        };
    }

    private static bool IsFunctionGestureKey(string key)
    {
        var lower = key.ToLowerInvariant();
        return lower == "f13" || lower == "f14" || lower == "f15" || lower == "f16" || lower == "f19" || lower == "f20";
    }

    private static string GetFunctionKey(int virtualKey)
    {
        if (virtualKey >= 124 && virtualKey <= 131)
            return "F" + (virtualKey - 111);
        return null;
    }

    private static string GetGestureLabel(string registryName)
    {
        var three = registryName.StartsWith("Three", StringComparison.OrdinalIgnoreCase);
        var count = three ? "3" : "4";
        if (registryName.EndsWith("Left", StringComparison.OrdinalIgnoreCase))
            return count + " fingers  ◀";
        if (registryName.EndsWith("Right", StringComparison.OrdinalIgnoreCase))
            return count + " fingers  ▶";
        if (registryName.EndsWith("Up", StringComparison.OrdinalIgnoreCase))
            return count + " fingers  ▲";
        return count + " fingers  ▼";
    }

    private static string FormatKey(string key)
    {
        var display = new List<string>();
        foreach (var rawPart in key.Split('+'))
        {
            var part = rawPart.Trim();
            var lower = part.ToLowerInvariant();
            switch (lower)
            {
                case "win":
                case "super":
                    display.Add("⊞");
                    break;
                case "ctrl":
                case "control":
                    display.Add("Ctrl");
                    break;
                case "alt":
                    display.Add("Alt");
                    break;
                case "shift":
                    display.Add("⇧");
                    break;
                case "tab":
                    display.Add("Tab");
                    break;
                case "return":
                case "enter":
                    display.Add("↵");
                    break;
                case "space":
                    display.Add("Space");
                    break;
                case "left":
                    display.Add("←");
                    break;
                case "right":
                    display.Add("→");
                    break;
                case "up":
                    display.Add("↑");
                    break;
                case "down":
                    display.Add("↓");
                    break;
                case "print":
                case "printscreen":
                    display.Add("PrtSc");
                    break;
                case "oem_1":
                    display.Add(";");
                    break;
                case "oem_2":
                    display.Add("/");
                    break;
                case "oem_3":
                    display.Add("`");
                    break;
                case "oem_4":
                    display.Add("[");
                    break;
                case "oem_5":
                    display.Add("\\");
                    break;
                case "oem_6":
                    display.Add("]");
                    break;
                case "oem_7":
                    display.Add("'");
                    break;
                default:
                    display.Add(part.Length == 1 ? part.ToUpperInvariant() : char.ToUpperInvariant(part[0]) + part.Substring(1));
                    break;
            }
        }
        return string.Join("  ", display);
    }
}
