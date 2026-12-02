using System.ComponentModel;
using System.Drawing.Drawing2D;
using HabitTracker.Presentation.Support;
using HabitTracker.Presentation.ViewModels;

namespace HabitTracker.Presentation.Controls;

/// <summary>Власний контрол: горизонтальна діаграма відсотків виконання за звичками (малюється GDI+).</summary>
public sealed class BarChart : Control
{
    private const int RowHeight = 30;
    private const int LabelWidth = 160;
    private IReadOnlyList<(string Label, double? Value)> _items = Array.Empty<(string, double?)>();

    /// <summary>Створює BarChart із потрібними залежностями.</summary>
    public BarChart()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.UserPaint,
            true);
        BackColor = Theme.Surface;
        Height = 120;
    }

    /// <summary>Елементи діаграми: підпис і відсоток 0–100 (null — немає даних).</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<(string Label, double? Value)> Items
    {
        get => _items;
        set
        {
            _items = value ?? Array.Empty<(string, double?)>();
            Height = Math.Max(60, (_items.Count * RowHeight) + 20);
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        if (_items.Count == 0)
        {
            using var mutedBrush = new SolidBrush(Theme.TextMuted);
            g.DrawString("Немає даних для показу", Theme.Base, mutedBrush, 10, 10);
            return;
        }

        int barLeft = LabelWidth + 10;
        int barWidth = Math.Max(20, Width - barLeft - 60);
        using var textBrush = new SolidBrush(Theme.TextPrimary);
        using var trackBrush = new SolidBrush(Theme.Border);
        using var barBrush = new SolidBrush(Theme.Accent);
        using var trim = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        for (int i = 0; i < _items.Count; i++)
        {
            (string label, double? value) = _items[i];
            int y = 10 + (i * RowHeight);

            g.DrawString(label, Theme.Base, textBrush, new RectangleF(10, y + 2, LabelWidth, RowHeight - 4), trim);
            g.FillRectangle(trackBrush, barLeft, y + 6, barWidth, 14);

            if (value is { } percent)
            {
                int filled = (int)(barWidth * Math.Clamp(percent, 0, 100) / 100.0);
                g.FillRectangle(barBrush, barLeft, y + 6, filled, 14);
            }

            g.DrawString(Formatting.Percent(value), Theme.Small, textBrush, barLeft + barWidth + 8, y + 3);
        }
    }
}
