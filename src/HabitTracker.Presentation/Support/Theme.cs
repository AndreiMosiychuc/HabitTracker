namespace HabitTracker.Presentation.Support;

/// <summary>Єдині кольори та шрифти застосунку, щоб вигляд екранів був узгодженим.</summary>
public static class Theme
{
    public static readonly Color Background = Color.FromArgb(245, 247, 250);
    public static readonly Color Surface = Color.White;
    public static readonly Color Sidebar = Color.FromArgb(33, 43, 66);
    public static readonly Color SidebarHover = Color.FromArgb(52, 66, 99);
    public static readonly Color SidebarActive = Color.FromArgb(76, 139, 245);
    public static readonly Color Accent = Color.FromArgb(76, 139, 245);
    public static readonly Color TextPrimary = Color.FromArgb(33, 37, 41);
    public static readonly Color TextMuted = Color.FromArgb(108, 117, 125);
    public static readonly Color Border = Color.FromArgb(222, 226, 230);

    public static readonly Color Completed = Color.FromArgb(67, 160, 71);
    public static readonly Color Missed = Color.FromArgb(229, 57, 53);
    public static readonly Color Pending = Color.FromArgb(251, 140, 0);
    public static readonly Color Upcoming = Color.FromArgb(158, 158, 158);

    public static readonly Font Base = new("Segoe UI", 10F);
    public static readonly Font Small = new("Segoe UI", 9F);
    public static readonly Font Bold = new("Segoe UI Semibold", 10F);
    public static readonly Font Title = new("Segoe UI Semibold", 18F);
    public static readonly Font BigNumber = new("Segoe UI Semibold", 22F);

    /// <summary>Перетворює колір категорії «#RRGGBB» на <see cref="Color"/>; за помилки повертає акцентний колір.</summary>
    public static Color FromHex(string? hex)
    {
        if (!string.IsNullOrWhiteSpace(hex) && hex.Length == 7 && hex[0] == '#'
            && int.TryParse(hex.AsSpan(1), System.Globalization.NumberStyles.HexNumber,
                System.Globalization.CultureInfo.InvariantCulture, out int rgb))
        {
            return Color.FromArgb(255, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }

        return Accent;
    }

    /// <summary>Перетворює колір на рядок «#RRGGBB».</summary>
    public static string ToHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    /// <summary>Колір статусу дня.</summary>
    public static Color ForStatus(HabitTracker.Domain.Enums.DayStatus status) => status switch
    {
        HabitTracker.Domain.Enums.DayStatus.Completed => Completed,
        HabitTracker.Domain.Enums.DayStatus.Missed => Missed,
        HabitTracker.Domain.Enums.DayStatus.Pending => Pending,
        _ => Upcoming
    };
}
