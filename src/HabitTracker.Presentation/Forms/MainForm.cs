using HabitTracker.Application.Events;
using HabitTracker.Presentation.Support;
using HabitTracker.Presentation.ViewModels;
using HabitTracker.Presentation.Views;

namespace HabitTracker.Presentation.Forms;

/// <summary>
/// Головне вікно-оболонка: бічна навігація, область вмісту та рядок стану. Розділи створюються один раз
/// і оновлюються при кожному відкритті. Рядок стану оновлюється за подіями сервісу відміток (патерн «спостерігач»).
/// </summary>
public sealed class MainForm : Form
{
    private readonly AppServices _app;
    private readonly Panel _content = new() { Dock = DockStyle.Fill, BackColor = Theme.Background };
    private readonly ToolStripStatusLabel _status = new();
    private readonly List<(Button Button, ViewBase View)> _sections = new();

    /// <summary>Створює MainForm із потрібними залежностями.</summary>
    public MainForm(AppServices app)
    {
        _app = app ?? throw new ArgumentNullException(nameof(app));

        Text = "Трекер корисних звичок";
        Font = Theme.Base;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1100, 700);
        MinimumSize = new Size(900, 600);

        var sidebar = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 210,
            BackColor = Theme.Sidebar,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(0, 16, 0, 0)
        };

        var strip = new StatusStrip { BackColor = Theme.Surface };
        strip.Items.Add(_status);

        // Порядок додавання важливий для Dock: спочатку заповнення, потім бічна панель і рядок стану.
        Controls.Add(_content);
        Controls.Add(sidebar);
        Controls.Add(strip);

        AddSection(sidebar, "Головна панель", new DashboardView(app));
        AddSection(sidebar, "Мої звички", new HabitsView(app));
        AddSection(sidebar, "Календар", new CalendarView(app));
        AddSection(sidebar, "Статистика", new StatisticsView(app));
        AddSection(sidebar, "Категорії", new CategoriesView(app));
        AddSection(sidebar, "Резервні копії", new BackupView(app));

        _app.Completion.ProgressChanged += OnProgressChanged;
        Load += (_, _) => Navigate(_sections[0].View);
        FormClosed += (_, _) => _app.Completion.ProgressChanged -= OnProgressChanged;
    }

    private void AddSection(FlowLayoutPanel sidebar, string title, ViewBase view)
    {
        var button = new Button
        {
            Text = "   " + title,
            Width = 210,
            Height = 46,
            TextAlign = ContentAlignment.MiddleLeft,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = Theme.Sidebar,
            Font = Theme.Base,
            Margin = new Padding(0),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Theme.SidebarHover;
        button.Click += (_, _) => Navigate(view);

        sidebar.Controls.Add(button);
        _sections.Add((button, view));
    }

    private void Navigate(ViewBase view)
    {
        _content.SuspendLayout();
        _content.Controls.Clear();
        _content.Controls.Add(view);
        _content.ResumeLayout();

        foreach ((Button button, ViewBase section) in _sections)
        {
            button.BackColor = ReferenceEquals(section, view) ? Theme.SidebarActive : Theme.Sidebar;
        }

        view.OnActivated();
        UpdateStatus();
    }

    private void OnProgressChanged(object? sender, HabitRecordEventArgs e) => UpdateStatus();

    private void UpdateStatus()
    {
        try
        {
            var summary = _app.Statistics.GetDaySummary(Formatting.Today(_app.Time));
            _status.Text = $"Сьогодні виконано {summary.Completed} із {summary.Planned} запланованих · {Formatting.LongDate(summary.Date)}";
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _app.Errors.Handle(ex, this);
        }
    }
}
