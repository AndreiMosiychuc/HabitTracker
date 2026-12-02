using System.ComponentModel;
using System.Drawing.Drawing2D;
using HabitTracker.Presentation.Support;
using HabitTracker.Presentation.ViewModels;

namespace HabitTracker.Presentation.Controls;

/// <summary>Власний контрол: кільцева діаграма відсотка з підписом у центрі (малюється GDI+).</summary>
public sealed class ProgressRing : Control
{
    private double? _value;

    /// <summary>Створює ProgressRing із потрібними залежностями.</summary>
    public ProgressRing()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor,
            true);
        Size = new Size(120, 120);
        BackColor = Color.Transparent;
        RingColor = Theme.Accent;
    }

    /// <summary>Значення 0–100; null — немає даних.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double? Value
    {
        get => _value;
        set
        {
            _value = value is { } v ? Math.Clamp(v, 0, 100) : null;
            Invalidate();
        }
    }

    /// <summary>Колір заповненої дуги.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color RingColor { get; set; }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        const int thickness = 12;
        int side = Math.Min(Width, Height) - thickness - 2;
        if (side <= 0)
        {
            return;
        }

        var rect = new Rectangle((Width - side) / 2, (Height - side) / 2, side, side);

        using (var back = new Pen(Theme.Border, thickness))
        {
            g.DrawEllipse(back, rect);
        }

        if (_value is { } percent && percent > 0)
        {
            using var arc = new Pen(RingColor, thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(arc, rect, -90, (float)(percent * 3.6));
        }

        using var brush = new SolidBrush(Theme.TextPrimary);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(Formatting.Percent(_value), Theme.BigNumber, brush, new RectangleF(0, 0, Width, Height), format);
    }
}
