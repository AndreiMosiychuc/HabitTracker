using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Presentation.Support;
using HabitTracker.Presentation.ViewModels;

namespace HabitTracker.Presentation.Forms;

/// <summary>
/// Діалог створення/редагування звички. Форма лише переносить значення полів у ViewModel і показує помилки,
/// які повернув доменний шар; правил тут немає.
/// </summary>
public sealed class HabitEditForm : Form
{
    private readonly HabitEditViewModel _vm;
    private readonly UiErrorHandler _errors;
    private readonly ErrorProvider _errorProvider = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };

    private readonly TextBox _name = new() { Dock = DockStyle.Fill, MaxLength = Habit.MaxNameLength };
    private readonly TextBox _description = new() { Dock = DockStyle.Fill, Multiline = true, Height = 70, ScrollBars = ScrollBars.Vertical };
    private readonly ComboBox _category = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly RadioButton _daily = new() { Text = "Щодня", AutoSize = true, Checked = true };
    private readonly RadioButton _selected = new() { Text = "У вибрані дні", AutoSize = true };
    private readonly FlowLayoutPanel _days = new() { Dock = DockStyle.Fill, AutoSize = true };
    private readonly Dictionary<DayOfWeek, CheckBox> _dayBoxes = new();
    private readonly DateTimePicker _start = new() { Format = DateTimePickerFormat.Short, Dock = DockStyle.Left, Width = 140 };

    /// <summary>Створює HabitEditForm із потрібними залежностями.</summary>
    public HabitEditForm(UiErrorHandler errors, HabitEditViewModel viewModel, IReadOnlyList<Category> categories)
    {
        _errors = errors ?? throw new ArgumentNullException(nameof(errors));
        _vm = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        ArgumentNullException.ThrowIfNull(categories);

        Text = _vm.IsNew ? "Нова звичка" : "Редагування звички";
        Font = Theme.Base;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(480, 430);

        BuildLayout();
        FillFromViewModel(categories);
    }

    private void BuildLayout()
    {
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(16) };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        foreach (DayOfWeek day in new[]
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        })
        {
            var box = new CheckBox { Text = Formatting.ShortDayName(day), AutoSize = true, Enabled = false };
            _dayBoxes[day] = box;
            _days.Controls.Add(box);
        }

        _daily.CheckedChanged += (_, _) => UpdateDaysEnabled();

        var schedulePanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.TopDown };
        var radios = new FlowLayoutPanel { AutoSize = true };
        radios.Controls.Add(_daily);
        radios.Controls.Add(_selected);
        schedulePanel.Controls.Add(radios);
        schedulePanel.Controls.Add(_days);

        AddRow(table, "Назва *", _name);
        AddRow(table, "Опис", _description);
        AddRow(table, "Категорія *", _category);
        AddRow(table, "Розклад *", schedulePanel);
        AddRow(table, "Дата початку *", _start);

        var save = new Button { Text = "Зберегти", AutoSize = true, Padding = new Padding(12, 4, 12, 4) };
        var cancel = new Button { Text = "Скасувати", AutoSize = true, Padding = new Padding(12, 4, 12, 4), DialogResult = DialogResult.Cancel };
        save.Click += async (_, _) => await SaveAsync();
        AcceptButton = save;
        CancelButton = cancel;

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(save);
        table.Controls.Add(new Label(), 0, table.RowCount);
        table.Controls.Add(buttons, 1, table.RowCount);
        table.RowCount++;

        Controls.Add(table);
    }

    private static void AddRow(TableLayoutPanel table, string caption, Control control)
    {
        int row = table.RowCount;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(new Label { Text = caption, AutoSize = true, Anchor = AnchorStyles.Left | AnchorStyles.Top, Margin = new Padding(0, 8, 0, 0) }, 0, row);
        control.Margin = new Padding(0, 4, 0, 8);
        table.Controls.Add(control, 1, row);
        table.RowCount = row + 1;
    }

    private void FillFromViewModel(IReadOnlyList<Category> categories)
    {
        _name.Text = _vm.Name;
        _description.Text = _vm.Description ?? string.Empty;

        foreach (Category category in categories.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            _category.Items.Add(new Choice<Guid>(category.Name, category.Id));
        }

        foreach (object item in _category.Items)
        {
            if (item is Choice<Guid> choice && choice.Value == _vm.CategoryId)
            {
                _category.SelectedItem = item;
            }
        }

        _daily.Checked = _vm.IsDaily;
        _selected.Checked = !_vm.IsDaily;
        foreach ((DayOfWeek day, CheckBox box) in _dayBoxes)
        {
            box.Checked = _vm.Days.Contains(day);
        }

        _start.Value = _vm.StartDate.ToDateTime(TimeOnly.MinValue);
        UpdateDaysEnabled();
    }

    private void UpdateDaysEnabled()
    {
        foreach (CheckBox box in _dayBoxes.Values)
        {
            box.Enabled = _selected.Checked;
        }
    }

    private void CollectToViewModel()
    {
        _vm.Name = _name.Text;
        _vm.Description = _description.Text;
        _vm.CategoryId = _category.SelectedItem is Choice<Guid> choice ? choice.Value : Guid.Empty;
        _vm.IsDaily = _daily.Checked;
        _vm.Days.Clear();
        foreach ((DayOfWeek day, CheckBox box) in _dayBoxes)
        {
            if (box.Checked)
            {
                _vm.Days.Add(day);
            }
        }

        _vm.StartDate = DateOnly.FromDateTime(_start.Value);
    }

    private async Task SaveAsync()
    {
        _errorProvider.Clear();
        try
        {
            CollectToViewModel();
            await _vm.SaveAsync();
            DialogResult = DialogResult.OK;
        }
        catch (ValidationException ex)
        {
            ShowFieldError(ex);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _errors.Handle(ex, this);
        }
    }

    private void ShowFieldError(ValidationException ex)
    {
        Control? target = ex.PropertyName?.ToLowerInvariant() switch
        {
            "name" => _name,
            "description" => _description,
            "categoryid" => _category,
            "days" or "schedule" => _days,
            "startdate" => _start,
            _ => null
        };

        if (target is null)
        {
            _errors.Handle(ex, this);
            return;
        }

        _errorProvider.SetError(target, ex.Message);
        target.Focus();
    }
}
