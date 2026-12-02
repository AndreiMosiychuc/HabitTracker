using HabitTracker.Application.Models;
using HabitTracker.Presentation.Controls;
using HabitTracker.Presentation.Support;
using HabitTracker.Presentation.ViewModels;

namespace HabitTracker.Presentation.Views;

/// <summary>Календар: історія виконання за днями та перегляд звичок вибраного дня.</summary>
public sealed class CalendarView : ViewBase
{
    private readonly AppServices _app;
    private readonly CalendarViewModel _vm;
    private readonly MonthCalendarControl _calendar = new() { Dock = DockStyle.Fill };
    private readonly Label _title = new() { AutoSize = true, Font = Theme.Bold, Margin = new Padding(8, 8, 8, 0) };
    private readonly Label _dayCaption = new() { AutoSize = true, Font = Theme.Bold, Dock = DockStyle.Top, Padding = new Padding(0, 0, 0, 6) };
    private readonly ListView _details = CreateList();

    /// <summary>Створює CalendarView із потрібними залежностями.</summary>
    public CalendarView(AppServices app)
    {
        _app = app ?? throw new ArgumentNullException(nameof(app));
        _vm = new CalendarViewModel(app.Statistics, app.Time);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Padding = new Padding(20) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Label heading = CreateTitle("Календар");
        layout.Controls.Add(heading, 0, 0);
        layout.SetColumnSpan(heading, 2);

        Control navigation = BuildNavigation();
        layout.Controls.Add(navigation, 0, 1);
        layout.SetColumnSpan(navigation, 2);

        _calendar.Margin = new Padding(0, 0, 16, 0);
        _calendar.DaySelected += (_, date) => OnDaySelected(date);
        layout.Controls.Add(_calendar, 0, 2);

        _details.Columns.Add("Звичка", 200);
        _details.Columns.Add("Статус", 110);
        var side = new Panel { Dock = DockStyle.Fill };
        side.Controls.Add(_details);
        side.Controls.Add(_dayCaption);
        layout.Controls.Add(side, 1, 2);

        Controls.Add(layout);
    }

    /// <inheritdoc />
    public override void OnActivated() => Reload();

    private Control BuildNavigation()
    {
        var flow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 8) };
        Button previous = CreateButton("◀");
        Button next = CreateButton("▶");
        Button today = CreateButton("Сьогодні");
        previous.Click += (_, _) => { _vm.GoPreviousMonth(); Reload(); };
        next.Click += (_, _) => { _vm.GoNextMonth(); Reload(); };
        today.Click += (_, _) => { _vm.GoToday(); Reload(); };
        flow.Controls.Add(previous);
        flow.Controls.Add(_title);
        flow.Controls.Add(next);
        flow.Controls.Add(today);
        return flow;
    }

    private void OnDaySelected(DateOnly date)
    {
        _vm.SelectedDate = date;
        Reload();
    }

    private void Reload() =>
        Guard(_app.Errors, this, () =>
        {
            _vm.Refresh();
            Render();
        });

    private void Render()
    {
        _title.Text = _vm.Title;
        _calendar.Today = Formatting.Today(_app.Time);
        _calendar.SelectedDate = _vm.SelectedDate;
        _calendar.Days = _vm.Days;

        _dayCaption.Text = Formatting.LongDate(_vm.SelectedDate);
        _details.BeginUpdate();
        _details.Items.Clear();
        if (_vm.Details is { } summary)
        {
            foreach (HabitDayStatus item in summary.Items.OrderBy(i => i.Habit.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                var row = new ListViewItem(item.Habit.Name) { ForeColor = Theme.ForStatus(item.Status) };
                row.SubItems.Add(Formatting.StatusText(item.Status));
                _details.Items.Add(row);
            }
        }

        _details.EndUpdate();
    }
}
