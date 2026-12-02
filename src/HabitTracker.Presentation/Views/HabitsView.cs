using HabitTracker.Application.Models;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;
using HabitTracker.Presentation.Forms;
using HabitTracker.Presentation.Support;
using HabitTracker.Presentation.ViewModels;

namespace HabitTracker.Presentation.Views;

/// <summary>«Мої звички»: пошук, фільтри, сортування та керування звичками.</summary>
public sealed class HabitsView : ViewBase
{
    private readonly AppServices _app;
    private readonly HabitListViewModel _vm;
    private readonly TextBox _search = new() { Width = 180, PlaceholderText = "Пошук за назвою" };
    private readonly ComboBox _category = new() { Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _status = new() { Width = 110, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _sort = new() { Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly CheckBox _descending = new() { Text = "За спаданням", AutoSize = true, Margin = new Padding(0, 6, 8, 0) };
    private readonly ListView _list = CreateList();
    private readonly Button _archiveButton = CreateButton("Архівувати");
    private bool _loading;

    /// <summary>Створює HabitsView із потрібними залежностями.</summary>
    public HabitsView(AppServices app)
    {
        _app = app ?? throw new ArgumentNullException(nameof(app));
        _vm = new HabitListViewModel(app.Query, app.Habits, app.Categories);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(20) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(CreateTitle("Мої звички"), 0, 0);
        layout.Controls.Add(BuildFilters(), 0, 1);
        layout.Controls.Add(BuildActions(), 0, 2);

        _list.Columns.Add("Звичка", 220);
        _list.Columns.Add("Категорія", 120);
        _list.Columns.Add("Розклад", 150);
        _list.Columns.Add("Початок", 90);
        _list.Columns.Add("Серія", 70);
        _list.Columns.Add("Найкраща", 80);
        _list.Columns.Add("Виконання", 85);
        _list.Columns.Add("Сьогодні", 100);
        _list.DoubleClick += (_, _) => EditSelected();
        _list.SelectedIndexChanged += (_, _) => UpdateArchiveButton();
        layout.Controls.Add(_list, 0, 3);

        Controls.Add(layout);
    }

    /// <inheritdoc />
    public override void OnActivated()
    {
        _loading = true;
        try
        {
            FillFilterLists();
        }
        finally
        {
            _loading = false;
        }

        ApplyFilters();
    }

    private Control BuildFilters()
    {
        var flow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 4) };
        flow.Controls.Add(_search);
        flow.Controls.Add(_category);
        flow.Controls.Add(_status);
        flow.Controls.Add(_sort);
        flow.Controls.Add(_descending);

        _search.TextChanged += (_, _) => ApplyFilters();
        _category.SelectedIndexChanged += (_, _) => ApplyFilters();
        _status.SelectedIndexChanged += (_, _) => ApplyFilters();
        _sort.SelectedIndexChanged += (_, _) => ApplyFilters();
        _descending.CheckedChanged += (_, _) => ApplyFilters();
        return flow;
    }

    private Control BuildActions()
    {
        var flow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 8) };
        Button add = CreateButton("Додати", primary: true);
        Button edit = CreateButton("Редагувати");
        Button delete = CreateButton("Видалити");

        add.Click += (_, _) => AddHabit();
        edit.Click += (_, _) => EditSelected();
        _archiveButton.Click += (_, _) => ToggleArchiveSelected();
        delete.Click += (_, _) => DeleteSelected();

        flow.Controls.Add(add);
        flow.Controls.Add(edit);
        flow.Controls.Add(_archiveButton);
        flow.Controls.Add(delete);
        return flow;
    }

    private void FillFilterLists()
    {
        object? previousCategory = _category.SelectedItem;
        _category.Items.Clear();
        _category.Items.Add(new Choice<Guid?>("Усі категорії", null));
        foreach (Category category in _vm.Categories.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            _category.Items.Add(new Choice<Guid?>(category.Name, category.Id));
        }

        _category.SelectedIndex = 0;
        if (previousCategory is Choice<Guid?> previous)
        {
            foreach (object item in _category.Items)
            {
                if (item is Choice<Guid?> choice && choice.Value == previous.Value)
                {
                    _category.SelectedItem = item;
                }
            }
        }

        if (_status.Items.Count == 0)
        {
            _status.Items.Add(new Choice<HabitStatus?>("Активні", HabitStatus.Active));
            _status.Items.Add(new Choice<HabitStatus?>("Архівні", HabitStatus.Archived));
            _status.Items.Add(new Choice<HabitStatus?>("Усі", null));
            _status.SelectedIndex = 0;
        }

        if (_sort.Items.Count == 0)
        {
            foreach ((HabitSortField field, string title) in HabitListViewModel.SortOptions)
            {
                _sort.Items.Add(new Choice<HabitSortField>(title, field));
            }

            _sort.SelectedIndex = 0;
        }
    }

    private void ApplyFilters()
    {
        if (_loading)
        {
            return;
        }

        _vm.SearchText = _search.Text;
        _vm.CategoryId = (_category.SelectedItem as Choice<Guid?>)?.Value;
        _vm.Status = (_status.SelectedItem as Choice<HabitStatus?>)?.Value;
        _vm.SortBy = (_sort.SelectedItem as Choice<HabitSortField>)?.Value ?? HabitSortField.Name;
        _vm.Descending = _descending.Checked;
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
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (HabitOverview overview in _vm.Items)
        {
            Habit habit = overview.Habit;
            var item = new ListViewItem(habit.Name)
            {
                Tag = overview,
                ForeColor = habit.Status == HabitStatus.Archived ? Theme.TextMuted : Theme.TextPrimary
            };
            item.SubItems.Add(overview.CategoryName ?? "—");
            item.SubItems.Add(habit.Schedule.Description);
            item.SubItems.Add(habit.StartDate.ToString("dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture));
            item.SubItems.Add(Formatting.Streak(overview.Streak.Current));
            item.SubItems.Add(Formatting.Streak(overview.Streak.Longest));
            item.SubItems.Add(Formatting.Percent(overview.CompletionRate));
            item.SubItems.Add(Formatting.StatusText(overview.TodayStatus));
            _list.Items.Add(item);
        }

        _list.EndUpdate();
        UpdateArchiveButton();
    }

    private HabitOverview? Selected =>
        _list.SelectedItems.Count > 0 ? _list.SelectedItems[0].Tag as HabitOverview : null;

    private void UpdateArchiveButton() =>
        _archiveButton.Text = Selected?.Habit.Status == HabitStatus.Archived ? "Відновити" : "Архівувати";

    private bool RequireSelection(out HabitOverview overview)
    {
        HabitOverview? current = Selected;
        if (current is null)
        {
            overview = null!;
            UiErrorHandler.Info(this, "Виберіть звичку в списку.");
            return false;
        }

        overview = current;
        return true;
    }

    private void AddHabit()
    {
        IReadOnlyList<Category> categories = _vm.Categories;
        if (categories.Count == 0)
        {
            UiErrorHandler.Info(this, "Спершу створіть хоча б одну категорію (розділ «Категорії»).");
            return;
        }

        var model = HabitEditViewModel.ForNew(_app.Habits, Formatting.Today(_app.Time), categories[0].Id);
        ShowEditor(model, categories);
    }

    private void EditSelected()
    {
        if (!RequireSelection(out HabitOverview overview))
        {
            return;
        }

        var model = HabitEditViewModel.ForExisting(_app.Habits, overview.Habit);
        ShowEditor(model, _vm.Categories);
    }

    private void ShowEditor(HabitEditViewModel model, IReadOnlyList<Category> categories)
    {
        using var form = new HabitEditForm(_app.Errors, model, categories);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void ToggleArchiveSelected()
    {
        if (!RequireSelection(out HabitOverview overview))
        {
            return;
        }

        Guid id = overview.Habit.Id;
        bool archived = overview.Habit.Status == HabitStatus.Archived;
        RunSafe(_app.Errors, this, async () =>
        {
            if (archived)
            {
                await _vm.RestoreAsync(id);
            }
            else
            {
                await _vm.ArchiveAsync(id);
            }

            Render();
        });
    }

    private void DeleteSelected()
    {
        if (!RequireSelection(out HabitOverview overview))
        {
            return;
        }

        string question = $"Видалити звичку «{overview.Habit.Name}» разом з усією історією виконання? Дію не можна скасувати.";
        if (!UiErrorHandler.Confirm(this, question))
        {
            return;
        }

        Guid id = overview.Habit.Id;
        RunSafe(_app.Errors, this, async () =>
        {
            await _vm.DeleteAsync(id);
            Render();
        });
    }
}
