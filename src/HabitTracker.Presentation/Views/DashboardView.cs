using HabitTracker.Domain.Enums;
using HabitTracker.Presentation.Controls;
using HabitTracker.Presentation.Support;
using HabitTracker.Presentation.ViewModels;

namespace HabitTracker.Presentation.Views;

/// <summary>Головна панель: підсумки, прогрес дня та список звичок дня з відміткою виконання.</summary>
public sealed class DashboardView : ViewBase
{
    private readonly AppServices _app;
    private readonly DashboardViewModel _vm;
    private readonly ProgressRing _ring = new() { Size = new Size(110, 110), Margin = new Padding(0, 0, 16, 0) };
    private readonly Label _dayCaption = new() { AutoSize = true, Font = Theme.Bold, Margin = new Padding(8, 8, 8, 0) };
    private readonly Label _activeValue;
    private readonly Label _weekValue;
    private readonly Label _monthValue;
    private readonly Label _bestValue;
    private readonly ListView _list = CreateList();
    private readonly Button _toggleButton = CreateButton("Відмітити / скасувати", primary: true);

    /// <summary>Створює DashboardView із потрібними залежностями.</summary>
    public DashboardView(AppServices app)
    {
        _app = app ?? throw new ArgumentNullException(nameof(app));
        _vm = new DashboardViewModel(app.Statistics, app.Completion, app.Categories, app.Time);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(20)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 130));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(CreateTitle("Головна панель"), 0, 0);
        layout.Controls.Add(BuildCards(out _activeValue, out _weekValue, out _monthValue, out _bestValue), 0, 1);
        layout.Controls.Add(BuildNavigation(), 0, 2);

        _list.Columns.Add("Звичка", 260);
        _list.Columns.Add("Категорія", 150);
        _list.Columns.Add("Статус", 130);
        _list.Columns.Add("Серія", 90);
        _list.DoubleClick += (_, _) => ToggleSelected();
        layout.Controls.Add(_list, 0, 3);

        Controls.Add(layout);
    }

    /// <inheritdoc />
    public override void OnActivated() => Reload();

    private Control BuildCards(out Label active, out Label week, out Label month, out Label best)
    {
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };
        flow.Controls.Add(_ring);
        flow.Controls.Add(CreateCard("Активних звичок", out active));
        flow.Controls.Add(CreateCard("Виконання за тиждень", out week));
        flow.Controls.Add(CreateCard("Виконання за місяць", out month));
        flow.Controls.Add(CreateCard("Найкраща серія", out best));
        return flow;
    }

    private Control BuildNavigation()
    {
        var flow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 12, 0, 8) };
        Button previous = CreateButton("◀");
        Button next = CreateButton("▶");
        Button today = CreateButton("Сьогодні");

        previous.Click += (_, _) => { _vm.GoPrevious(); Reload(); };
        next.Click += (_, _) => { _vm.GoNext(); Reload(); };
        today.Click += (_, _) => { _vm.GoToday(); Reload(); };
        _toggleButton.Click += (_, _) => ToggleSelected();

        flow.Controls.Add(previous);
        flow.Controls.Add(_dayCaption);
        flow.Controls.Add(next);
        flow.Controls.Add(today);
        flow.Controls.Add(_toggleButton);
        return flow;
    }

    private void Reload() =>
        Guard(_app.Errors, this, () =>
        {
            _vm.Refresh();
            Render();
        });

    private void Render()
    {
        _dayCaption.Text = Formatting.LongDate(_vm.Date) + (_vm.IsToday ? " (сьогодні)" : string.Empty);
        _ring.Value = _vm.Summary.ProgressPercent;

        if (_vm.Overview is { } overview)
        {
            _activeValue.Text = overview.ActiveHabitCount.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _weekValue.Text = Formatting.Percent(overview.Week.CompletionRate);
            _monthValue.Text = Formatting.Percent(overview.Month.CompletionRate);
            _bestValue.Text = overview.BestStreak is { } streak ? $"{streak.Length} дн." : "—";
        }

        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (DayRow row in _vm.Rows)
        {
            var item = new ListViewItem(row.Name) { Tag = row, ForeColor = Theme.ForStatus(row.Status) };
            item.SubItems.Add(row.CategoryName);
            item.SubItems.Add(Formatting.StatusText(row.Status));
            item.SubItems.Add(row.StreakText);
            _list.Items.Add(item);
        }

        _list.EndUpdate();
    }

    private void ToggleSelected()
    {
        if (_list.SelectedItems.Count == 0 || _list.SelectedItems[0].Tag is not DayRow row)
        {
            UiErrorHandler.Info(this, "Виберіть звичку в списку.");
            return;
        }

        if (!_vm.CanToggle(row))
        {
            UiErrorHandler.Info(this, "Відмічати можна лише сьогоднішні та минулі дні.");
            return;
        }

        RunSafe(_app.Errors, this, async () =>
        {
            await _vm.ToggleAsync(row.HabitId);
            Render();
        });
    }
}
