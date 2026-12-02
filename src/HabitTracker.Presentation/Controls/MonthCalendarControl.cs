using System.ComponentModel;
using System.Drawing.Drawing2D;
using HabitTracker.Presentation.Support;
using HabitTracker.Presentation.ViewModels;

namespace HabitTracker.Presentation.Controls;

/// <summary>
/// Власний контрол: календар місяця з підсвіткою виконання днів. Лише малює й повідомляє про вибір дня;
/// усі підсумки приходять готовими з ViewModel.
/// </summary>
public sealed class MonthCalendarControl : Control
{
    private const int HeaderHeight = 28;
    private IReadOnlyList<CalendarDay> _days = Array.Empty<CalendarDay>();

    /// <summary>Створює MonthCalendarControl із потрібними залежностями.</summary>
    public MonthCalendarControl()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable,
            true);
        BackColor = Theme.Surface;
        Cursor = Cursors.Hand;
    }

    /// <summary>Виникає, коли користувач клікнув по дню.</summary>
    public event EventHandler<DateOnly>? DaySelected;

    /// <summary>Підсумки днів показаного місяця (підряд, від 1-го числа).</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<CalendarDay> Days
    {
        get => _days;
        set
        {
            _days = value ?? Array.Empty<CalendarDay>();
            Invalidate();
        }
    }

    /// <summary>Вибраний день.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateOnly SelectedDate { get; set; }

    /// <summary>Поточна дата (для обведення «сьогодні» та розрізнення майбутніх днів).</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateOnly Today { get; set; }

    private int Offset => _days.Count == 0 ? 0 : ((int)_days[0].Date.DayOfWeek + 6) % 7;

    private int Rows => _days.Count == 0 ? 0 : (int)Math.Ceiling((Offset + _days.Count) / 7.0);

    private RectangleF CellRect(int index)
    {
        float cellWidth = Width / 7f;
        float cellHeight = (Height - HeaderHeight) / (float)Math.Max(1, Rows);
        int slot = Offset + index;
        return new RectangleF((slot % 7) * cellWidth, HeaderHeight + ((slot / 7) * cellHeight), cellWidth, cellHeight);
    }

    private Color Fill(CalendarDay day)
    {
        if (day.Planned == 0)
        {
            return Theme.Surface;
        }

        if (day.Ratio is 1.0)
        {
            return Color.FromArgb(200, 230, 201);
        }

        if (day.Completed > 0)
        {
            return Color.FromArgb(255, 224, 178);
        }

        return day.Date > Today ? Color.FromArgb(238, 238, 238) : Color.FromArgb(255, 205, 210);
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        using var textBrush = new SolidBrush(Theme.TextPrimary);
        using var mutedBrush = new SolidBrush(Theme.TextMuted);
        using var gridPen = new Pen(Theme.Border);
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        using var farFormat = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Far };

        float cellWidth = Width / 7f;
        DayOfWeek[] order =
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        };

        for (int i = 0; i < 7; i++)
        {
            g.DrawString(Formatting.ShortDayName(order[i]), Theme.Bold, mutedBrush,
                new RectangleF(i * cellWidth, 0, cellWidth, HeaderHeight), center);
        }

        for (int i = 0; i < _days.Count; i++)
        {
            CalendarDay day = _days[i];
            RectangleF rect = CellRect(i);
            var inner = new RectangleF(rect.X + 2, rect.Y + 2, rect.Width - 4, rect.Height - 4);

            using (var fill = new SolidBrush(Fill(day)))
            {
                g.FillRectangle(fill, inner);
            }

            g.DrawRectangle(gridPen, inner.X, inner.Y, inner.Width, inner.Height);

            if (day.Date == Today)
            {
                using var todayPen = new Pen(Theme.Accent, 2);
                g.DrawRectangle(todayPen, inner.X, inner.Y, inner.Width, inner.Height);
            }

            if (day.Date == SelectedDate)
            {
                using var selectedPen = new Pen(Theme.TextPrimary, 3);
                g.DrawRectangle(selectedPen, inner.X + 1, inner.Y + 1, inner.Width - 2, inner.Height - 2);
            }

            g.DrawString(day.Date.Day.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Theme.Bold, textBrush, inner.X + 6, inner.Y + 4);

            if (day.Planned > 0)
            {
                g.DrawString($"{day.Completed}/{day.Planned}", Theme.Small, mutedBrush,
                    new RectangleF(inner.X, inner.Y, inner.Width - 6, inner.Height - 4), farFormat);
            }
        }
    }

    /// <inheritdoc />
    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        for (int i = 0; i < _days.Count; i++)
        {
            if (CellRect(i).Contains(e.Location))
            {
                SelectedDate = _days[i].Date;
                Invalidate();
                DaySelected?.Invoke(this, SelectedDate);
                return;
            }
        }
    }
}
