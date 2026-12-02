using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

internal enum ScrollOrientation
{
    Horizontal,
    Vertical
}

internal static class ViewDrawing
{
    public static readonly Font SmallFont = new Font("Segoe UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font BoldFont = new Font("Segoe UI Semibold", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font TitleFont = new Font("Segoe UI Semibold", 11F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font KeyFont = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font GlyphFont = new Font("Segoe MDL2 Assets", 13F, FontStyle.Regular, GraphicsUnit.Point);

    public static Size Measure(string text, Font font)
    {
        return TextRenderer.MeasureText(
            text ?? string.Empty,
            font,
            new Size(10000, 1000),
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
    }

    public static GraphicsPath RoundedPath(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        var diameter = Math.Max(1, radius * 2);
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return path;
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillRounded(Graphics graphics, Rectangle bounds, int radius, Color color)
    {
        using (var path = RoundedPath(bounds, radius))
        using (var brush = new SolidBrush(color))
            graphics.FillPath(brush, path);
    }

    public static void DrawRounded(Graphics graphics, Rectangle bounds, int radius, Color color, float width)
    {
        using (var path = RoundedPath(bounds, radius))
        using (var pen = new Pen(color, width))
            graphics.DrawPath(pen, path);
    }
}

internal sealed class SlimScrollBar : Control
{
    private readonly ScrollOrientation orientation;
    private int maximum;
    private int largeChange = 1;
    private int value;
    private int thumbLength;
    private int thumbPosition;
    private bool hovered;
    private bool dragging;
    private int dragOffset;

    public event EventHandler Scroll;

    public SlimScrollBar(ScrollOrientation orientation)
    {
        this.orientation = orientation;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        BackColor = Theme.Background;
        TabStop = false;
    }

    public int Value
    {
        get { return value; }
        set
        {
            var next = Math.Max(0, Math.Min(maximum, value));
            if (next == this.value)
                return;
            this.value = next;
            UpdateThumbPosition();
            Invalidate();
            var handler = Scroll;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }
    }

    public void SetRange(int newMaximum, int newLargeChange)
    {
        maximum = Math.Max(0, newMaximum);
        largeChange = Math.Max(1, newLargeChange);
        var track = orientation == ScrollOrientation.Horizontal ? Width : Height;
        thumbLength = maximum == 0
            ? track
            : Math.Max(28, (int)(track * (float)largeChange / (maximum + largeChange)));
        thumbLength = Math.Min(track, thumbLength);
        thumbPosition = maximum == 0
            ? 0
            : (int)((track - thumbLength) * (float)value / maximum);
        Value = value;
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        SetRange(maximum, largeChange);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(Theme.Background);
        if (maximum <= 0)
            return;

        var horizontal = orientation == ScrollOrientation.Horizontal;
        var track = horizontal ? Width : Height;
        var thickness = horizontal ? Height : Width;
        var bounds = horizontal
            ? new Rectangle(thumbPosition, 1, thumbLength, Math.Max(1, thickness - 2))
            : new Rectangle(1, thumbPosition, Math.Max(1, thickness - 2), thumbLength);
        var color = dragging ? Theme.Accent : (hovered ? Theme.Muted : Theme.Dim);
        ViewDrawing.FillRounded(e.Graphics, bounds, 4, color);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hover = ThumbBounds().Contains(e.Location);
        if (hover != hovered)
        {
            hovered = hover;
            Invalidate();
        }
        if (dragging)
            Value = PixelToValue(orientation == ScrollOrientation.Horizontal ? e.X : e.Y) - dragOffset;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || maximum <= 0)
            return;
        Focus();
        Capture = true;
        dragging = true;
        var pointer = orientation == ScrollOrientation.Horizontal ? e.X : e.Y;
        var thumb = ThumbBounds();
        if (thumb.Contains(e.Location))
            dragOffset = pointer - (orientation == ScrollOrientation.Horizontal ? thumb.Left : thumb.Top);
        else
        {
            Value = PixelToValue(pointer);
            dragOffset = pointer - thumbPosition;
        }
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        dragging = false;
        Capture = false;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hovered = false;
        Invalidate();
    }

    private Rectangle ThumbBounds()
    {
        return orientation == ScrollOrientation.Horizontal
            ? new Rectangle(thumbPosition, 1, thumbLength, Math.Max(1, Height - 2))
            : new Rectangle(1, thumbPosition, Math.Max(1, Width - 2), thumbLength);
    }

    private int PixelToValue(int pixel)
    {
        var track = orientation == ScrollOrientation.Horizontal ? Width : Height;
        var travel = Math.Max(1, track - thumbLength);
        var position = Math.Max(0, Math.Min(travel, pixel - thumbLength / 2));
        return maximum <= 0 ? 0 : (int)(position * (float)maximum / travel);
    }

    private void UpdateThumbPosition()
    {
        var track = orientation == ScrollOrientation.Horizontal ? Width : Height;
        thumbPosition = maximum <= 0
            ? 0
            : (int)((track - thumbLength) * (float)value / maximum);
    }
}

internal sealed class BindingView : Control
{
    private const int HeaderHeight = 36;
    private const int RowHeight = 46;
    private const int BarSize = 8;

    private readonly SlimScrollBar horizontalBar;
    private readonly SlimScrollBar verticalBar;
    private readonly Font rowFont = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
    private readonly Font rowBoldFont = new Font("Segoe UI Semibold", 10F, FontStyle.Regular, GraphicsUnit.Point);
    private readonly Font descriptionFont = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
    private readonly Font glyphFont = new Font("Segoe UI Symbol", 15F, FontStyle.Regular, GraphicsUnit.Point);

    private readonly Dictionary<BindingEntry, SearchHit> searchHits = new Dictionary<BindingEntry, SearchHit>();
    private List<BindingEntry> entries = new List<BindingEntry>();
    private int horizontalOffset;
    private int verticalOffset;
    private int hoveredIndex = -1;
    private int selectedIndex = -1;

    public event EventHandler SelectionChanged;
    public event EventHandler EntryActivated;

    public BindingView()
    {
        Name = "bindingsView";
        AccessibleName = "Keybinds, gestures, and custom entries";
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        TabStop = true;

        horizontalBar = new SlimScrollBar(ScrollOrientation.Horizontal) { Name = "horizontalScroll" };
        verticalBar = new SlimScrollBar(ScrollOrientation.Vertical) { Name = "verticalScroll" };
        horizontalBar.Scroll += (sender, args) =>
        {
            horizontalOffset = horizontalBar.Value;
            Invalidate();
        };
        verticalBar.Scroll += (sender, args) =>
        {
            verticalOffset = verticalBar.Value;
            Invalidate();
        };
        Controls.Add(verticalBar);
        Controls.Add(horizontalBar);
    }

    public List<BindingEntry> Entries
    {
        get { return entries; }
        set { SetEntries(value, null, false); }
    }

    public void SetEntries(IEnumerable<BindingEntry> source, IEnumerable<SearchHit> hits, bool selectFirst)
    {
        entries = source == null ? new List<BindingEntry>() : new List<BindingEntry>(source);
        searchHits.Clear();
        if (hits != null)
        {
            foreach (var hit in hits)
            {
                if (hit != null && hit.Entry != null)
                    searchHits[hit.Entry] = hit;
            }
        }

        selectedIndex = selectFirst && entries.Count > 0 ? 0 : -1;
        hoveredIndex = -1;
        horizontalOffset = 0;
        verticalOffset = 0;
        UpdateScrollBars();
        EnsureVisible();
        Invalidate();
        RaiseSelectionChanged();
    }

    public void ActivateSelected()
    {
        var handler = EntryActivated;
        if (handler != null)
            handler(this, EventArgs.Empty);
    }

    public BindingEntry SelectedEntry
    {
        get { return selectedIndex >= 0 && selectedIndex < entries.Count ? entries[selectedIndex] : null; }
    }

    public int SelectedIndex
    {
        get { return selectedIndex; }
        set
        {
            if (entries.Count == 0)
            {
                selectedIndex = -1;
                return;
            }
            selectedIndex = Math.Max(0, Math.Min(entries.Count - 1, value));
            EnsureVisible();
            Invalidate();
            RaiseSelectionChanged();
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateScrollBars();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;
        graphics.Clear(Theme.Background);
        var viewportWidth = ClientSize.Width - (verticalBar.Visible ? BarSize : 0);
        var viewportHeight = ClientSize.Height - (horizontalBar.Visible ? BarSize : 0);
        var contentWidth = Math.Max(RawContentWidth, viewportWidth);
        var descriptionWidth = Math.Max(BaseDescriptionWidth, contentWidth - 464);

        graphics.SetClip(new Rectangle(0, 0, viewportWidth, viewportHeight));
        using (var brush = new SolidBrush(Theme.Header))
            graphics.FillRectangle(brush, 0, 0, viewportWidth, HeaderHeight);

        DrawHeaderText(graphics, string.Empty, 14, 24);
        DrawHeaderText(graphics, "INPUT", 56, 170);
        DrawHeaderText(graphics, "ACTION", 246, 210);
        DrawHeaderText(graphics, "DESCRIPTION", 476, Math.Max(80, descriptionWidth - 12));

        if (entries.Count == 0)
        {
            TextRenderer.DrawText(
                graphics,
                "No matching shortcuts",
                ViewDrawing.Font,
                new Rectangle(24, HeaderHeight + 34, Math.Max(100, viewportWidth - 48), 30),
                Theme.Dim,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }

        var first = Math.Max(0, (verticalOffset - HeaderHeight) / RowHeight);
        var last = Math.Min(entries.Count - 1, (verticalOffset + viewportHeight) / RowHeight);
        for (var index = first; index <= last; index++)
        {
            var top = HeaderHeight + index * RowHeight - verticalOffset;
            if (top + RowHeight < HeaderHeight || top > viewportHeight)
                continue;
            DrawRow(graphics, entries[index], index, top, contentWidth, descriptionWidth, viewportWidth);
        }

        graphics.ResetClip();
        if (verticalBar.Visible && horizontalBar.Visible)
        {
            using (var brush = new SolidBrush(Theme.Background))
                graphics.FillRectangle(brush, viewportWidth, viewportHeight, BarSize, BarSize);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = IndexAt(e.Y);
        if (index == hoveredIndex)
            return;
        if (hoveredIndex >= 0 && hoveredIndex < entries.Count)
            Invalidate(new Rectangle(0, HeaderHeight + hoveredIndex * RowHeight - verticalOffset, ClientSize.Width, RowHeight));
        hoveredIndex = index;
        if (hoveredIndex >= 0)
            Invalidate(new Rectangle(0, HeaderHeight + hoveredIndex * RowHeight - verticalOffset, ClientSize.Width, RowHeight));
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (hoveredIndex >= 0 && hoveredIndex < entries.Count)
            Invalidate(new Rectangle(0, HeaderHeight + hoveredIndex * RowHeight - verticalOffset, ClientSize.Width, RowHeight));
        hoveredIndex = -1;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;
        var index = IndexAt(e.Y);
        if (index < 0)
            return;
        Focus();
        selectedIndex = index;
        EnsureVisible();
        Invalidate();
        RaiseSelectionChanged();
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        var index = IndexAt(e.Y);
        if (index < 0)
            return;
        selectedIndex = index;
        RaiseSelectionChanged();
        var handler = EntryActivated;
        if (handler != null)
            handler(this, EventArgs.Empty);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if ((Control.ModifierKeys & Keys.Shift) != 0)
            horizontalBar.Value = Math.Max(0, Math.Min(Math.Max(0, RawContentWidth - ViewportWidth), horizontalOffset - e.Delta / 120 * 54));
        else
            verticalBar.Value = Math.Max(0, Math.Min(Math.Max(0, ContentHeight - ViewportHeight), verticalOffset - e.Delta / 120 * RowHeight * 3));
        SynchronizeOffsets();
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (entries.Count == 0)
            return;
        if (e.KeyCode == Keys.Down)
            SelectedIndex = selectedIndex + 1;
        else if (e.KeyCode == Keys.Up)
            SelectedIndex = selectedIndex <= 0 ? 0 : selectedIndex - 1;
        else if (e.KeyCode == Keys.PageDown)
            SelectedIndex = selectedIndex + Math.Max(1, ViewportHeight / RowHeight - 1);
        else if (e.KeyCode == Keys.PageUp)
            SelectedIndex = selectedIndex - Math.Max(1, ViewportHeight / RowHeight - 1);
        else if (e.KeyCode == Keys.Home)
            SelectedIndex = 0;
        else if (e.KeyCode == Keys.End)
            SelectedIndex = entries.Count - 1;
        else if (e.KeyCode == Keys.Enter)
            ActivateSelected();
        else
            return;
        e.Handled = true;
    }

    protected override void WndProc(ref Message m)
    {
        const int mouseHorizontalWheel = 0x020E;
        if (m.Msg == mouseHorizontalWheel)
        {
            var delta = (short)((long)m.WParam >> 16);
            horizontalBar.Value = Math.Max(
                0,
                Math.Min(Math.Max(0, RawContentWidth - ViewportWidth), horizontalOffset + (int)(delta / 120F * 54F)));
            SynchronizeOffsets();
            Invalidate();
            return;
        }
        base.WndProc(ref m);
    }

    private int RawContentWidth
    {
        get { return 464 + BaseDescriptionWidth; }
    }

    private int BaseDescriptionWidth
    {
        get
        {
            var width = 520;
            foreach (var entry in entries)
                width = Math.Max(width, ViewDrawing.Measure(entry.Description, descriptionFont).Width + 28);
            return width;
        }
    }

    private int ViewportWidth
    {
        get { return Math.Max(1, ClientSize.Width - (verticalBar.Visible ? BarSize : 0)); }
    }

    private int ViewportHeight
    {
        get { return Math.Max(1, ClientSize.Height - (horizontalBar.Visible ? BarSize : 0)); }
    }

    private int ContentHeight
    {
        get { return HeaderHeight + entries.Count * RowHeight; }
    }

    private void DrawHeaderText(Graphics graphics, string text, int x, int width)
    {
        TextRenderer.DrawText(
            graphics,
            text,
            ViewDrawing.BoldFont,
            new Rectangle(x - horizontalOffset, 9, width, 18),
            Theme.Dim,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private void DrawRow(Graphics graphics, BindingEntry entry, int index, int top, int contentWidth, int descriptionWidth, int viewportWidth)
    {
        var selected = index == selectedIndex;
        var fill = selected
            ? Theme.Selected
            : (index == hoveredIndex
                ? Theme.Hover
                : (index % 2 == 0 ? Theme.Background : Mix(Theme.Background, Theme.Surface, 0.45F)));
        using (var brush = new SolidBrush(fill))
            graphics.FillRectangle(brush, 0, top, viewportWidth, RowHeight);

        if (selected)
        {
            using (var accent = new SolidBrush(Theme.Accent))
                graphics.FillRectangle(accent, 0, top + 8, 3, RowHeight - 16);
        }

        var flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        SearchHit hit;
        searchHits.TryGetValue(entry, out hit);
        TextRenderer.DrawText(graphics, entry.Glyph ?? "•", glyphFont, new Rectangle(13 - horizontalOffset, top, 24, RowHeight), Theme.Accent, flags);
        DrawField(
            graphics,
            entry.Input,
            rowBoldFont,
            new Rectangle(56 - horizontalOffset, top, 178, RowHeight),
            Theme.Text,
            MatchList(hit, "Input"),
            flags);
        DrawField(
            graphics,
            entry.Action,
            rowBoldFont,
            new Rectangle(246 - horizontalOffset, top, 218, RowHeight),
            Theme.Text,
            MatchList(hit, "Action"),
            flags);
        DrawField(
            graphics,
            entry.Description,
            descriptionFont,
            new Rectangle(476 - horizontalOffset, top, Math.Max(80, descriptionWidth - 12), RowHeight),
            Theme.Muted,
            MatchList(hit, "Description"),
            flags);

        using (var pen = new Pen(Mix(Theme.Background, Theme.Border, 0.55F)))
            graphics.DrawLine(pen, 0, top + RowHeight - 1, Math.Min(viewportWidth, contentWidth), top + RowHeight - 1);
    }

    private static List<int> MatchList(SearchHit hit, string field)
    {
        List<int> positions;
        if (hit != null && hit.Matches != null && hit.Matches.TryGetValue(field, out positions))
            return positions;
        return null;
    }

    private static void DrawField(
        Graphics graphics,
        string text,
        Font font,
        Rectangle bounds,
        Color color,
        List<int> matches,
        TextFormatFlags flags)
    {
        if (matches == null || matches.Count == 0 || string.IsNullOrEmpty(text))
        {
            TextRenderer.DrawText(graphics, text ?? string.Empty, font, bounds, color, flags);
            return;
        }

        var state = graphics.Save();
        graphics.SetClip(bounds, CombineMode.Intersect);
        var x = bounds.Left;
        var index = 0;
        while (index < text.Length && x < bounds.Right)
        {
            var highlighted = matches.BinarySearch(index) >= 0;
            var start = index;
            while (index < text.Length && (matches.BinarySearch(index) >= 0) == highlighted)
                index++;

            var run = text.Substring(start, index - start);
            var width = ViewDrawing.Measure(run, font).Width;
            var runBounds = new Rectangle(x, bounds.Top, Math.Max(1, width), bounds.Height);
            TextRenderer.DrawText(
                graphics,
                run,
                font,
                runBounds,
                highlighted ? Theme.Accent : color,
                TextFormatFlags.Left |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine |
                TextFormatFlags.NoPadding);
            x += width;
        }
        graphics.Restore(state);
    }

    private int IndexAt(int y)
    {
        var row = (y + verticalOffset - HeaderHeight) / RowHeight;
        return row >= 0 && row < entries.Count ? row : -1;
    }

    private void EnsureVisible()
    {
        if (selectedIndex < 0)
            return;
        var top = HeaderHeight + selectedIndex * RowHeight;
        var bottom = top + RowHeight;
        if (top < verticalOffset + HeaderHeight)
            verticalOffset = Math.Max(0, top - HeaderHeight);
        else if (bottom > verticalOffset + ViewportHeight)
            verticalOffset = Math.Max(0, bottom - ViewportHeight);
        verticalBar.Value = verticalOffset;
        SynchronizeOffsets();
    }

    private void UpdateScrollBars()
    {
        if (horizontalBar == null || verticalBar == null)
            return;
        var rawWidth = RawContentWidth;
        var showHorizontal = rawWidth > ClientSize.Width - BarSize;
        var showVertical = ContentHeight > ClientSize.Height - (showHorizontal ? BarSize : 0);
        if (showVertical)
            showHorizontal = rawWidth > ClientSize.Width - BarSize;

        horizontalBar.Visible = showHorizontal;
        verticalBar.Visible = showVertical;
        var viewportWidth = Math.Max(1, ClientSize.Width - (showVertical ? BarSize : 0));
        var viewportHeight = Math.Max(1, ClientSize.Height - (showHorizontal ? BarSize : 0));
        horizontalBar.Bounds = new Rectangle(0, ClientSize.Height - BarSize, viewportWidth, BarSize);
        verticalBar.Bounds = new Rectangle(ClientSize.Width - BarSize, 0, BarSize, viewportHeight);
        horizontalBar.SetRange(Math.Max(0, rawWidth - viewportWidth), viewportWidth);
        verticalBar.SetRange(Math.Max(0, ContentHeight - viewportHeight), viewportHeight);
        horizontalBar.Value = horizontalOffset;
        verticalBar.Value = verticalOffset;
        SynchronizeOffsets();
    }

    private void SynchronizeOffsets()
    {
        if (horizontalBar != null)
            horizontalOffset = horizontalBar.Value;
        if (verticalBar != null)
            verticalOffset = verticalBar.Value;
    }

    private void RaiseSelectionChanged()
    {
        var handler = SelectionChanged;
        if (handler != null)
            handler(this, EventArgs.Empty);
    }

    private static Color Mix(Color first, Color second, float amount)
    {
        return Color.FromArgb(
            (int)(first.R + (second.R - first.R) * amount),
            (int)(first.G + (second.G - first.G) * amount),
            (int)(first.B + (second.B - first.B) * amount));
    }
}

internal sealed class KeyboardKey
{
    public string Id { get; set; }
    public string Label { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
    public Rectangle Bounds { get; set; }
}

internal sealed class ChordBinding
{
    public BindingEntry Entry { get; set; }
    public string KeyId { get; set; }
    public HashSet<string> Modifiers { get; set; }
}

internal sealed class KeyboardView : Control
{
    private static readonly Color CtrlColor = Color.FromArgb(47, 142, 104);
    private static readonly Color ShiftColor = Color.FromArgb(88, 124, 190);

    private readonly List<KeyboardKey> keys = new List<KeyboardKey>();
    private readonly List<ChordBinding> bindings = new List<ChordBinding>();
    private readonly HashSet<string> modifiers = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Super" };
    private readonly List<string> categories = new List<string> { "All" };
    private readonly List<Rectangle> modifierRects = new List<Rectangle>();
    private readonly List<string> modifierLabels = new List<string>();
    private readonly List<Rectangle> categoryRects = new List<Rectangle>();
    private readonly List<string> categoryLabels = new List<string>();

    private string selectedCategory = "All";
    private ChordBinding selectedBinding;
    private string selectedKeyId;
    private KeyboardKey hoveredKey;
    private Rectangle copyRect;
    private float unit = 32F;
    private int keyboardX;
    private int keyboardY;
    private int detailsTop;
    private int occupiedKeyCount;
    private int outsideCount;

    public event EventHandler SelectionChanged;

    public KeyboardView()
    {
        Name = "keyboardView";
        AccessibleName = "Interactive keyboard";
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        TabStop = true;
        BuildLayout();
    }

    public BindingView BindingView { get; set; }

    public void SetBindings(IEnumerable<BindingEntry> source)
    {
        bindings.Clear();
        foreach (var entry in source ?? Enumerable.Empty<BindingEntry>())
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.RawInput))
                continue;
            var keyId = CanonicalKey(entry.RawInput);
            if (string.IsNullOrEmpty(keyId))
                continue;
            bindings.Add(new ChordBinding
            {
                Entry = entry,
                KeyId = keyId,
                Modifiers = ParseModifiers(entry.RawInput)
            });
        }

        categories.Clear();
        categories.Add("All");
        foreach (var category in bindings.Select(item => CategoryName(item.Entry)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(item => item))
            categories.Add(category);
        if (!categories.Contains(selectedCategory, StringComparer.OrdinalIgnoreCase))
            selectedCategory = "All";

        var layoutIds = new HashSet<string>(keys.Select(item => item.Id), StringComparer.OrdinalIgnoreCase);
        occupiedKeyCount = bindings.Where(item => layoutIds.Contains(item.KeyId)).Select(item => item.KeyId).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        outsideCount = bindings.Count(item => !layoutIds.Contains(item.KeyId));
        RefreshSelection();
        Invalidate();
    }

    public BindingEntry SelectedEntry
    {
        get { return selectedBinding == null ? null : selectedBinding.Entry; }
    }

    public string SelectedKeyId
    {
        get { return selectedKeyId; }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;
        graphics.Clear(Theme.Background);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        DrawModifiers(graphics);
        DrawCategories(graphics);
        UpdateKeyLayout();

        var keyboardWidth = unit * 25.5F;
        var keyboardHeight = unit * 6F;
        var panelBounds = new Rectangle(keyboardX - 12, keyboardY - 10, (int)keyboardWidth + 24, (int)keyboardHeight + 20);
        ViewDrawing.FillRounded(graphics, panelBounds, 12, Theme.Surface);
        ViewDrawing.DrawRounded(graphics, panelBounds, 12, Theme.Border, 1F);

        foreach (var key in keys)
            DrawKey(graphics, key);

        DrawDetails(graphics);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        UpdateKeyLayout();
        var previous = hoveredKey;
        hoveredKey = keys.FirstOrDefault(item => item.Bounds.Contains(e.Location));
        if (previous != hoveredKey)
        {
            if (previous != null)
                Invalidate(previous.Bounds);
            if (hoveredKey != null)
                Invalidate(hoveredKey.Bounds);
        }
        Cursor = hoveredKey != null || HitCategory(e.Location) >= 0 || HitModifier(e.Location) >= 0 || copyRect.Contains(e.Location)
            ? Cursors.Hand
            : Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (hoveredKey != null)
            Invalidate(hoveredKey.Bounds);
        hoveredKey = null;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;
        Focus();
        UpdateKeyLayout();

        if (copyRect.Contains(e.Location) && selectedBinding != null)
        {
            Clipboard.SetText(selectedBinding.Entry.Input);
            return;
        }

        var categoryIndex = HitCategory(e.Location);
        if (categoryIndex >= 0)
        {
            selectedCategory = categoryLabels[categoryIndex];
            selectedBinding = null;
            selectedKeyId = null;
            RaiseSelectionChanged();
            Invalidate();
            return;
        }

        var modifierIndex = HitModifier(e.Location);
        if (modifierIndex >= 0)
        {
            ToggleModifier(modifierLabels[modifierIndex]);
            return;
        }

        var key = keys.FirstOrDefault(item => item.Bounds.Contains(e.Location));
        if (key == null)
            return;
        var physicalModifier = ModifierForKey(key.Id);
        if (physicalModifier != null)
        {
            ToggleModifier(physicalModifier);
            return;
        }

        var exact = FindExact(key.Id, modifiers);
        if (exact != null)
        {
            Select(exact, key.Id);
            return;
        }

        var candidates = bindings
            .Where(item => string.Equals(item.KeyId, key.Id, StringComparison.OrdinalIgnoreCase))
            .Where(item => selectedCategory == "All" || string.Equals(CategoryName(item.Entry), selectedCategory, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (candidates.Count == 0)
            candidates = bindings.Where(item => string.Equals(item.KeyId, key.Id, StringComparison.OrdinalIgnoreCase)).ToList();
        if (candidates.Count == 0)
        {
            selectedBinding = null;
            selectedKeyId = key.Id;
            selectedCategory = "All";
            RaiseSelectionChanged();
            Invalidate();
            return;
        }

        var candidate = candidates.FirstOrDefault(item => item.Modifiers.IsSubsetOf(modifiers)) ?? candidates[0];
        modifiers.Clear();
        foreach (var modifier in candidate.Modifiers)
            modifiers.Add(modifier);
        if (selectedCategory != "All" && !string.Equals(CategoryName(candidate.Entry), selectedCategory, StringComparison.OrdinalIgnoreCase))
            selectedCategory = "All";
        Select(candidate, key.Id);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.D1 || e.KeyCode == Keys.NumPad1)
            ToggleModifier("Super");
        else if (e.KeyCode == Keys.D2 || e.KeyCode == Keys.NumPad2)
            ToggleModifier("Ctrl");
        else if (e.KeyCode == Keys.D3 || e.KeyCode == Keys.NumPad3)
            ToggleModifier("Shift");
        else if (e.KeyCode == Keys.D4 || e.KeyCode == Keys.NumPad4)
            ToggleModifier("Alt");
        else if (e.KeyCode == Keys.D5 || e.KeyCode == Keys.NumPad5)
            ToggleModifier("Tab");
        else if (e.KeyCode == Keys.D0 || e.KeyCode == Keys.NumPad0)
            ToggleModifier("None");
        else
            return;
        e.Handled = true;
    }

    private void UpdateKeyLayout()
    {
        detailsTop = Math.Max(keyboardY + 110, Height - 136);
        var availableHeight = Math.Max(80, detailsTop - keyboardY - 20);
        unit = Math.Max(14F, Math.Min(72F, Math.Min((Width - 48F) / 25.5F, availableHeight / 6F)));
        var keyboardWidth = unit * 25.5F;
        keyboardX = (int)((Width - keyboardWidth) / 2F);
        foreach (var key in keys)
        {
            key.Bounds = new Rectangle(
                keyboardX + (int)(key.X * unit),
                keyboardY + (int)(key.Y * unit),
                Math.Max(8, (int)(key.Width * unit) - 3),
                Math.Max(8, (int)(key.Height * unit) - 3));
        }
    }

    private void DrawModifiers(Graphics graphics)
    {
        TextRenderer.DrawText(graphics, "Layer", ViewDrawing.BoldFont, new Rectangle(20, 18, 48, 18), Theme.Dim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        modifierRects.Clear();
        modifierLabels.Clear();
        var labels = new[] { "None", "Super", "Ctrl", "Shift", "Alt", "Tab" };
        var widths = new[] { 54, 66, 56, 62, 52, 52 };
        var x = 72;
        for (var index = 0; index < labels.Length; index++)
        {
            var bounds = new Rectangle(x, 10, widths[index], 32);
            modifierRects.Add(bounds);
            modifierLabels.Add(labels[index]);
            var active = labels[index] == "None" ? modifiers.Count == 0 : modifiers.Contains(labels[index]);
            ViewDrawing.FillRounded(graphics, bounds, 8, active ? Theme.Accent : Theme.Surface);
            ViewDrawing.DrawRounded(graphics, bounds, 8, active ? Theme.Accent : Theme.Border, 1F);
            TextRenderer.DrawText(
                graphics,
                labels[index],
                ViewDrawing.BoldFont,
                bounds,
                active ? Theme.OnAccent : Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            x += widths[index] + 7;
        }

        var summary = string.Format("{0} shortcuts · {1} occupied · {2} outside view", bindings.Count, occupiedKeyCount, outsideCount);
        var summaryWidth = Math.Min(360, ViewDrawing.Measure(summary, ViewDrawing.SmallFont).Width);
        TextRenderer.DrawText(
            graphics,
            summary,
            ViewDrawing.SmallFont,
            new Rectangle(Math.Max(x + 8, Width - summaryWidth - 22), 10, summaryWidth, 16),
            Theme.Muted,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        DrawLegend(graphics, Math.Max(x + 8, Width - 318), 31);
    }

    private static void DrawLegend(Graphics graphics, int x, int y)
    {
        var items = new[] { "Free", "Occupied", "Other layer" };
        var colors = new[] { Theme.Border, Theme.Accent, Theme.Dim };
        foreach (var item in items)
        {
            using (var brush = new SolidBrush(colors[Array.IndexOf(items, item)]))
                graphics.FillEllipse(brush, x, y + 5, 6, 6);
            TextRenderer.DrawText(graphics, item, ViewDrawing.SmallFont, new Rectangle(x + 11, y, 72, 17), Theme.Dim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            x += item == "Other layer" ? 88 : 76;
        }
    }

    private void DrawCategories(Graphics graphics)
    {
        categoryRects.Clear();
        categoryLabels.Clear();
        var x = 20;
        var y = 56;
        var bottom = 82;
        for (var index = 0; index < categories.Count; index++)
        {
            var category = categories[index];
            var width = ViewDrawing.Measure(category, ViewDrawing.Font).Width + 24;
            if (x + width > Width - 20)
            {
                x = 20;
                y += 32;
            }
            var bounds = new Rectangle(x, y, width, 26);
            categoryRects.Add(bounds);
            categoryLabels.Add(category);
            var active = string.Equals(category, selectedCategory, StringComparison.OrdinalIgnoreCase);
            ViewDrawing.FillRounded(graphics, bounds, 8, active ? Theme.Selected : Theme.Surface);
            ViewDrawing.DrawRounded(graphics, bounds, 8, active ? Theme.Accent : Theme.Border, active ? 1.2F : 1F);
            TextRenderer.DrawText(
                graphics,
                category,
                ViewDrawing.Font,
                bounds,
                active ? Theme.Text : Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            x += width + 7;
            bottom = Math.Max(bottom, y + 26);
        }
        keyboardY = bottom + 20;
    }

    private void DrawKey(Graphics graphics, KeyboardKey key)
    {
        var onKey = bindings.Where(item => string.Equals(item.KeyId, key.Id, StringComparison.OrdinalIgnoreCase)).ToList();
        var exact = onKey.Where(item => CategoryMatches(item.Entry) && item.Modifiers.SetEquals(modifiers)).ToList();
        var physicalModifier = ModifierForKey(key.Id);
        var modifierActive = physicalModifier != null && (physicalModifier == "None" ? modifiers.Count == 0 : modifiers.Contains(physicalModifier));
        var selected = string.Equals(key.Id, selectedKeyId, StringComparison.OrdinalIgnoreCase);
        Color fill;
        Color foreground;
        Color border;
        if (exact.Count > 0 || modifierActive)
        {
            fill = Theme.Accent;
            foreground = Theme.OnAccent;
            border = Theme.AccentHover;
        }
        else if (onKey.Count > 0)
        {
            fill = Theme.KeyOther;
            foreground = Theme.Text;
            border = Mix(Theme.Border, Theme.Accent, 0.45F);
        }
        else
        {
            fill = key == hoveredKey ? Theme.Hover : Theme.Key;
            foreground = Theme.Muted;
            border = Theme.Border;
        }

        ViewDrawing.FillRounded(graphics, key.Bounds, 6, fill);
        ViewDrawing.DrawRounded(graphics, key.Bounds, 6, selected ? Theme.Accent : border, selected ? 2F : 1F);
        var label = key.Label;
        if (label == "Space")
            label = string.Empty;
        if (label.Length > 0)
        {
            var font = key.Width > 2F ? ViewDrawing.Font : ViewDrawing.KeyFont;
            TextRenderer.DrawText(
                graphics,
                label,
                font,
                key.Bounds,
                foreground,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
        if (onKey.Count > 0)
        {
            var dotColor = exact.Count > 0 || modifierActive ? Theme.OnAccent : Theme.Accent;
            using (var brush = new SolidBrush(dotColor))
                graphics.FillEllipse(brush, key.Bounds.Right - 9, key.Bounds.Top + 5, 4, 4);
        }
    }

    private void DrawDetails(Graphics graphics)
    {
        var bounds = new Rectangle(16, detailsTop, Math.Max(100, Width - 32), Math.Max(96, Height - detailsTop - 12));
        ViewDrawing.FillRounded(graphics, bounds, 12, Theme.Surface);
        ViewDrawing.DrawRounded(graphics, bounds, 12, Theme.Border, 1F);

        copyRect = Rectangle.Empty;
        if (selectedBinding == null)
        {
            var message = string.IsNullOrEmpty(selectedKeyId)
                ? "Select modifiers, then click a key to inspect that combination."
                : "No shortcut assigned to this key on the selected layer.";
            TextRenderer.DrawText(
                graphics,
                message,
                ViewDrawing.Font,
                new Rectangle(bounds.Left + 20, bounds.Top + 12, bounds.Width - 40, bounds.Height - 24),
                Theme.Dim,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            return;
        }

        var entry = selectedBinding.Entry;
        TextRenderer.DrawText(
            graphics,
            CategoryName(entry).ToUpperInvariant(),
            ViewDrawing.BoldFont,
            new Rectangle(bounds.Left + 18, bounds.Top + 12, Math.Max(80, bounds.Width - 150), 18),
            Theme.Accent,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        var copyText = "Copy shortcut";
        var copyWidth = ViewDrawing.Measure(copyText, ViewDrawing.SmallFont).Width + 14;
        copyRect = new Rectangle(bounds.Right - copyWidth - 14, bounds.Top + 8, copyWidth, 26);
        ViewDrawing.FillRounded(graphics, copyRect, 7, Theme.Header);
        TextRenderer.DrawText(graphics, copyText, ViewDrawing.SmallFont, copyRect, Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        var keycapsX = bounds.Left + 18;
        var keycapsY = bounds.Top + 40;
        foreach (var part in (entry.RawInput ?? string.Empty).Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var label = KeyDisplay(part.Trim());
            var width = Math.Max(28, ViewDrawing.Measure(label, ViewDrawing.BoldFont).Width + 18);
            var keycap = new Rectangle(keycapsX, keycapsY, width, 28);
            var color = ModifierColor(label);
            ViewDrawing.FillRounded(graphics, keycap, 7, color);
            var foreground = Luminance(color) > 0.58F ? Color.FromArgb(24, 24, 28) : Color.White;
            TextRenderer.DrawText(graphics, label, ViewDrawing.BoldFont, keycap, foreground, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            keycapsX += width + 6;
        }

        var actionX = Math.Max(keycapsX + 12, bounds.Left + Math.Min(250, bounds.Width / 3));
        TextRenderer.DrawText(
            graphics,
            entry.Action,
            ViewDrawing.TitleFont,
            new Rectangle(actionX, keycapsY + 2, Math.Max(60, bounds.Right - actionX - 18), 26),
            Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(
            graphics,
            entry.Description,
            ViewDrawing.Font,
            new Rectangle(bounds.Left + 18, bounds.Top + 78, bounds.Width - 36, Math.Max(24, bounds.Height - 88)),
            Theme.Muted,
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak);
    }

    private void BuildLayout()
    {
        keys.Clear();
        Add("Esc", "Esc", 0, 0);
        for (var index = 1; index <= 12; index++)
            Add("F" + index, "F" + index, index + 1, 0);
        Add("PrtSc", "PrtSc", 15, 0);
        Add("ScrollLock", "Scr", 16, 0);
        Add("Pause", "Pau", 17, 0);

        Add("Backquote", "`", 0, 1);
        for (var index = 1; index <= 9; index++)
            Add("Digit" + index, index.ToString(), index, 1);
        Add("Digit0", "0", 10, 1);
        Add("Minus", "-", 11, 1);
        Add("Equal", "=", 12, 1);
        Add("Backspace", "Backspace", 13, 1, 2);

        Add("Tab", "Tab", 0, 2, 1.5F);
        var topLetters = "QWERTYUIOP".ToCharArray();
        for (var index = 0; index < topLetters.Length; index++)
            Add("Key" + topLetters[index], topLetters[index].ToString(), 1.5F + index, 2);
        Add("BracketLeft", "[", 11.5F, 2);
        Add("BracketRight", "]", 12.5F, 2);
        Add("Backslash", "\\", 14, 2);

        Add("CapsLock", "Caps", 0, 3, 1.75F);
        var homeLetters = "ASDFGHJKL".ToCharArray();
        for (var index = 0; index < homeLetters.Length; index++)
            Add("Key" + homeLetters[index], homeLetters[index].ToString(), 1.75F + index, 3);
        Add("Semicolon", ";", 10.75F, 3);
        Add("Quote", "'", 11.75F, 3);
        Add("Enter", "Enter", 13.25F, 3, 1.75F);

        Add("LeftShift", "Shift", 0, 4, 2.25F);
        var bottomLetters = "ZXCVBNM".ToCharArray();
        for (var index = 0; index < bottomLetters.Length; index++)
            Add("Key" + bottomLetters[index], bottomLetters[index].ToString(), 2.25F + index, 4);
        Add("Comma", ",", 9.25F, 4);
        Add("Period", ".", 10.25F, 4);
        Add("Slash", "/", 11.25F, 4);
        Add("RightShift", "Shift", 12.25F, 4, 2.75F);

        Add("LeftCtrl", "Ctrl", 0, 5, 1.25F);
        Add("LeftWin", "Win", 1.25F, 5, 1.25F);
        Add("LeftAlt", "Alt", 2.5F, 5, 1.25F);
        Add("Space", "Space", 3.75F, 5, 6.25F);
        Add("RightAlt", "Alt", 10, 5, 1.25F);
        Add("RightWin", "Win", 11.25F, 5, 1.25F);
        Add("Menu", "Menu", 12.5F, 5, 1.25F);
        Add("RightCtrl", "Ctrl", 13.75F, 5, 1.25F);

        Add("Insert", "Ins", 15, 1);
        Add("Home", "Home", 16, 1);
        Add("PageUp", "PgUp", 17, 1);
        Add("Delete", "Del", 15, 2);
        Add("End", "End", 16, 2);
        Add("PageDown", "PgDn", 17, 2);
        Add("ArrowUp", "↑", 16, 3);
        Add("ArrowLeft", "←", 15, 5);
        Add("ArrowDown", "↓", 16, 5);
        Add("ArrowRight", "→", 17, 5);

        Add("NumLock", "Num", 20, 0);
        Add("NumpadDivide", "/", 21, 0);
        Add("NumpadMultiply", "*", 22, 0);
        Add("NumpadSubtract", "-", 23, 0);
        Add("Numpad7", "7", 20, 1);
        Add("Numpad8", "8", 21, 1);
        Add("Numpad9", "9", 22, 1);
        Add("NumpadAdd", "+", 23, 1, 1, 2);
        Add("Numpad4", "4", 20, 2);
        Add("Numpad5", "5", 21, 2);
        Add("Numpad6", "6", 22, 2);
        Add("Numpad1", "1", 20, 3);
        Add("Numpad2", "2", 21, 3);
        Add("Numpad3", "3", 22, 3);
        Add("NumpadEnter", "Ent", 23, 3, 1, 2);
        Add("Numpad0", "0", 20, 4, 2);
        Add("NumpadDecimal", ".", 22, 4);
    }

    private void Add(string id, string label, float x, float y, float width, float height)
    {
        keys.Add(new KeyboardKey { Id = id, Label = label, X = x, Y = y, Width = width, Height = height });
    }

    private void Add(string id, string label, float x, float y, float width)
    {
        Add(id, label, x, y, width, 1F);
    }

    private void Add(string id, string label, float x, float y)
    {
        Add(id, label, x, y, 1F);
    }

    private void ToggleModifier(string modifier)
    {
        selectedBinding = null;
        selectedKeyId = null;
        if (modifier == "None")
            modifiers.Clear();
        else if (modifiers.Contains(modifier))
            modifiers.Remove(modifier);
        else
            modifiers.Add(modifier);
        RaiseSelectionChanged();
        Invalidate();
    }

    private void Select(ChordBinding binding, string keyId)
    {
        selectedBinding = binding;
        selectedKeyId = keyId;
        RaiseSelectionChanged();
        Invalidate();
    }

    private void RefreshSelection()
    {
        if (selectedBinding != null)
        {
            var replacement = bindings.FirstOrDefault(item => ReferenceEquals(item.Entry, selectedBinding.Entry));
            if (replacement != null)
            {
                selectedBinding = replacement;
                return;
            }
        }
        if (!string.IsNullOrEmpty(selectedKeyId))
        {
            selectedBinding = FindExact(selectedKeyId, modifiers);
            return;
        }
        selectedBinding = null;
    }

    private ChordBinding FindExact(string keyId, IEnumerable<string> activeModifiers)
    {
        var set = new HashSet<string>(activeModifiers, StringComparer.OrdinalIgnoreCase);
        return bindings.FirstOrDefault(item =>
            string.Equals(item.KeyId, keyId, StringComparison.OrdinalIgnoreCase) &&
            CategoryMatches(item.Entry) &&
            item.Modifiers.SetEquals(set));
    }

    private bool CategoryMatches(BindingEntry entry)
    {
        return selectedCategory == "All" || string.Equals(CategoryName(entry), selectedCategory, StringComparison.OrdinalIgnoreCase);
    }

    private int HitModifier(Point point)
    {
        for (var index = 0; index < modifierRects.Count; index++)
        {
            if (modifierRects[index].Contains(point))
                return index;
        }
        return -1;
    }

    private int HitCategory(Point point)
    {
        for (var index = 0; index < categoryRects.Count; index++)
        {
            if (categoryRects[index].Contains(point))
                return index;
        }
        return -1;
    }

    private void RaiseSelectionChanged()
    {
        var handler = SelectionChanged;
        if (handler != null)
            handler(this, EventArgs.Empty);
    }

    private static string CategoryName(BindingEntry entry)
    {
        return string.IsNullOrWhiteSpace(entry.Category) ? "Other" : entry.Category;
    }

    private static string ModifierForKey(string keyId)
    {
        switch (keyId)
        {
            case "LeftCtrl":
            case "RightCtrl":
                return "Ctrl";
            case "LeftShift":
            case "RightShift":
                return "Shift";
            case "LeftAlt":
            case "RightAlt":
                return "Alt";
            case "LeftWin":
            case "RightWin":
                return "Super";
            case "Tab":
                return "Tab";
            default:
                return null;
        }
    }

    private static Color ModifierColor(string label)
    {
        if (label == "⊞" || label == "Super")
            return Theme.Accent;
        if (label == "Ctrl")
            return CtrlColor;
        if (label == "⇧" || label == "Shift")
            return ShiftColor;
        if (label == "Alt" || label == "Tab")
            return Theme.Dim;
        return Theme.Key;
    }

    private static float Luminance(Color color)
    {
        return (0.2126F * color.R + 0.7152F * color.G + 0.0722F * color.B) / 255F;
    }

    private static Color Mix(Color first, Color second, float amount)
    {
        return Color.FromArgb(
            (int)(first.R + (second.R - first.R) * amount),
            (int)(first.G + (second.G - first.G) * amount),
            (int)(first.B + (second.B - first.B) * amount));
    }

    private static string KeyDisplay(string raw)
    {
        var key = CanonicalKey(raw);
        switch (key)
        {
            case "Space": return "Space";
            case "Enter": return "↵";
            case "Tab": return "Tab";
            case "ArrowLeft": return "←";
            case "ArrowRight": return "→";
            case "ArrowUp": return "↑";
            case "ArrowDown": return "↓";
            case "Backspace": return "Back";
            case "Delete": return "Del";
            case "Insert": return "Ins";
            case "Home": return "Home";
            case "End": return "End";
            case "PageUp": return "PgUp";
            case "PageDown": return "PgDn";
            case "PrtSc": return "PrtSc";
            case "CapsLock": return "Caps";
            case "Escape": return "Esc";
            case "Backquote": return "`";
            case "Minus": return "-";
            case "Equal": return "=";
            case "BracketLeft": return "[";
            case "BracketRight": return "]";
            case "Backslash": return "\\";
            case "Semicolon": return ";";
            case "Quote": return "'";
            case "Comma": return ",";
            case "Period": return ".";
            case "Slash": return "/";
        }
        if (raw.Equals("win", StringComparison.OrdinalIgnoreCase) || raw.Equals("super", StringComparison.OrdinalIgnoreCase))
            return "⊞";
        if (raw.Equals("ctrl", StringComparison.OrdinalIgnoreCase) || raw.Equals("control", StringComparison.OrdinalIgnoreCase))
            return "Ctrl";
        if (raw.Equals("shift", StringComparison.OrdinalIgnoreCase))
            return "⇧";
        if (raw.Equals("alt", StringComparison.OrdinalIgnoreCase))
            return "Alt";
        if (key.StartsWith("Key", StringComparison.Ordinal))
            return key.Substring(3);
        if (key.StartsWith("Digit", StringComparison.Ordinal))
            return key.Substring(5);
        if (key.StartsWith("F", StringComparison.Ordinal))
            return key;
        return raw;
    }

    private static HashSet<string> ParseModifiers(string raw)
    {
        var modifiers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var parts = (raw ?? string.Empty).Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries).Select(item => item.Trim()).ToList();
        foreach (var part in parts)
        {
            if (part.Equals("win", StringComparison.OrdinalIgnoreCase) || part.Equals("super", StringComparison.OrdinalIgnoreCase))
                modifiers.Add("Super");
            else if (part.Equals("ctrl", StringComparison.OrdinalIgnoreCase) || part.Equals("control", StringComparison.OrdinalIgnoreCase))
                modifiers.Add("Ctrl");
            else if (part.Equals("shift", StringComparison.OrdinalIgnoreCase))
                modifiers.Add("Shift");
            else if (part.Equals("alt", StringComparison.OrdinalIgnoreCase))
                modifiers.Add("Alt");
        }
        if (parts.Count(item => !IsModifierName(item)) > 1 && parts.Any(item => item.Equals("tab", StringComparison.OrdinalIgnoreCase)))
            modifiers.Add("Tab");
        return modifiers;
    }

    private static bool IsModifierName(string value)
    {
        return value.Equals("win", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("super", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("ctrl", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("control", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("shift", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("alt", StringComparison.OrdinalIgnoreCase);
    }

    private static string CanonicalKey(string raw)
    {
        var parts = (raw ?? string.Empty).Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries).Select(item => item.Trim()).ToList();
        var nonModifiers = parts.Where(item => !IsModifierName(item)).ToList();
        if (nonModifiers.Count > 1 && nonModifiers.Any(item => item.Equals("tab", StringComparison.OrdinalIgnoreCase)))
            nonModifiers.Remove(nonModifiers.First(item => item.Equals("tab", StringComparison.OrdinalIgnoreCase)));
        if (nonModifiers.Count == 0)
            return null;
        var value = nonModifiers.Last();
        var lower = value.ToLowerInvariant();
        switch (lower)
        {
            case "esc":
            case "escape": return "Escape";
            case "return":
            case "enter": return "Enter";
            case "space": return "Space";
            case "backspace": return "Backspace";
            case "tab": return "Tab";
            case "capslock": return "CapsLock";
            case "delete":
            case "del": return "Delete";
            case "insert":
            case "ins": return "Insert";
            case "home": return "Home";
            case "end": return "End";
            case "pageup":
            case "pgup": return "PageUp";
            case "pagedown":
            case "pgdown":
            case "pgdn": return "PageDown";
            case "print":
            case "printscreen": return "PrtSc";
            case "pause": return "Pause";
            case "scrolllock": return "ScrollLock";
            case "left": return "ArrowLeft";
            case "right": return "ArrowRight";
            case "up": return "ArrowUp";
            case "down": return "ArrowDown";
            case "oem_1": return "Semicolon";
            case "oem_2": return "Slash";
            case "oem_3": return "Backquote";
            case "oem_4": return "BracketLeft";
            case "oem_5": return "Backslash";
            case "oem_6": return "BracketRight";
            case "oem_7": return "Quote";
            case "oem_comma": return "Comma";
            case "oem_period": return "Period";
            case "oem_minus": return "Minus";
            case "oem_plus": return "Equal";
        }
        if (lower.Length == 1)
        {
            var character = char.ToUpperInvariant(lower[0]);
            if (character >= 'A' && character <= 'Z')
                return "Key" + character;
            if (character >= '0' && character <= '9')
                return "Digit" + character;
        }
        if (lower.StartsWith("f", StringComparison.Ordinal))
        {
            int number;
            if (int.TryParse(lower.Substring(1), out number))
                return "F" + number;
        }
        return value;
    }
}
