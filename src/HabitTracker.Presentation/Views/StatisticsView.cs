using HabitTracker.Presentation.Controls;
using HabitTracker.Presentation.Support;
using HabitTracker.Presentation.ViewModels;

namespace HabitTracker.Presentation.Views;

/// <summary>Статистика: період (тиждень/місяць), порівняння з попереднім і показники за звичками.</summary>
public sealed class StatisticsView : ViewBase
{
    private readonly AppServices _app;
    private readonly StatisticsViewModel _vm;
    private readonly ComboBox _period = new() { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label _rangeLabel = new() { AutoSize = true, Margin = new Padding(12, 6, 0, 0) };
    private readonly Label _completedValue;
    private readonly Label _missedValue;
    private readonly Label _rateValue;
    private readonly Label _bestValue;
    private readonly Label _delta = new() { AutoSize = true, ForeColor = Theme.TextMuted, Margin = new Padding(0, 8, 0, 8) };
    private readonly BarChart _chart = new() { Dock = DockStyle.Top };
    private readonly ListView _list = CreateList();
    private bool _loading;

    /// <summary>Створює StatisticsView із потрібними залежностями.</summary>
    public StatisticsView(AppServices app)
    {
        _app = app ?? throw new ArgumentNullException(nameof(app));
        _vm = new StatisticsViewModel(app.Statistics, app.Habits, app.Time);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(20) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 130));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        layout.Controls.Add(CreateTitle("Статистика"), 0, 0);

        _period.Items.Add(new Choice<StatisticsPeriod>("Тиждень", StatisticsPeriod.Week));
        _period.Items.Add(new Choice<StatisticsPeriod>("Місяць", StatisticsPeriod.Month));
        _period.SelectedIndex = 0;
        _period.SelectedIndexChanged += (_, _) => OnPeriodChanged();
        var top = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        top.Controls.Add(_period);
        top.Controls.Add(_rangeLabel);
        layout.Controls.Add(top, 0, 1);

        var cards = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        cards.Controls.Add(CreateCard("Виконано за період", out _completedValue));
        cards.Controls.Add(CreateCard("Пропущено за період", out _missedValue));
        cards.Controls.Add(CreateCard("Відсоток виконання", out _rateValue));
        cards.Controls.Add(CreateCard("Найкраща серія", out _bestValue));
        layout.Controls.Add(cards, 0, 2);
        layout.Controls.Add(_delta, 0, 3);

        var chartHost = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.Surface };
        chartHost.Controls.Add(_chart);
        layout.Controls.Add(chartHost, 0, 4);

        _list.Columns.Add("Звичка", 240);
        _list.Columns.Add("Виконано", 90);
        _list.Columns.Add("Пропущено", 100);
        _list.Columns.Add("Відсоток", 90);
        _list.Columns.Add("Серія", 80);
        _list.Columns.Add("Найкраща", 90);
        layout.Controls.Add(_list, 0, 5);

        Controls.Add(layout);
    }

    /// <inheritdoc />
    public override void OnActivated() => Reload();

    private void OnPeriodChanged()
    {
        if (_loading)
        {
            return;
        }

        if (_period.SelectedItem is Choice<StatisticsPeriod> choice)
        {
            _vm.Period = choice.Value;
        }

        Reload();
    }

    private void Reload()
    {
        _loading = true;
        try
        {
            _vm.Refresh();
            Render();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _app.Errors.Handle(ex, this);
        }
        finally
        {
            _loading = false;
        }
    }

    private void Render()
    {
        _rangeLabel.Text = _vm.RangeTitle;
        _delta.Text = _vm.DeltaText;

        if (_vm.Comparison is { } comparison)
        {
            _completedValue.Text = comparison.Current.Completed.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _missedValue.Text = comparison.Current.Missed.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _rateValue.Text = Formatting.Percent(comparison.Current.CompletionRate);
        }

        _bestValue.Text = _vm.Overview?.BestStreak is { } best ? $"{best.Length} дн." : "—";

        _chart.Items = _vm.Rows.Select(row => (row.Name, row.Rate)).ToList();

        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (HabitStatRow row in _vm.Rows)
        {
            var item = new ListViewItem(row.Name);
            item.SubItems.Add(row.Completed.ToString(System.Globalization.CultureInfo.InvariantCulture));
            item.SubItems.Add(row.Missed.ToString(System.Globalization.CultureInfo.InvariantCulture));
            item.SubItems.Add(Formatting.Percent(row.Rate));
            item.SubItems.Add(Formatting.Streak(row.CurrentStreak));
            item.SubItems.Add(Formatting.Streak(row.LongestStreak));
            _list.Items.Add(item);
        }

        _list.EndUpdate();
    }
}
