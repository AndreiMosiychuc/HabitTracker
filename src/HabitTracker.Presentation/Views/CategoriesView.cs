using HabitTracker.Domain.Entities;
using HabitTracker.Presentation.Forms;
using HabitTracker.Presentation.Support;
using HabitTracker.Presentation.ViewModels;

namespace HabitTracker.Presentation.Views;

/// <summary>«Категорії»: створення, редагування та видалення.</summary>
public sealed class CategoriesView : ViewBase
{
    private readonly AppServices _app;
    private readonly CategoriesViewModel _vm;
    private readonly ListView _list = CreateList();

    /// <summary>Створює CategoriesView із потрібними залежностями.</summary>
    public CategoriesView(AppServices app)
    {
        _app = app ?? throw new ArgumentNullException(nameof(app));
        _vm = new CategoriesViewModel(app.Categories, app.Habits);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(20) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(CreateTitle("Категорії"), 0, 0);

        var actions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 8) };
        Button add = CreateButton("Додати", primary: true);
        Button edit = CreateButton("Редагувати");
        Button delete = CreateButton("Видалити");
        add.Click += (_, _) => AddCategory();
        edit.Click += (_, _) => EditSelected();
        delete.Click += (_, _) => DeleteSelected();
        actions.Controls.Add(add);
        actions.Controls.Add(edit);
        actions.Controls.Add(delete);
        layout.Controls.Add(actions, 0, 1);

        _list.Columns.Add("Категорія", 260);
        _list.Columns.Add("Звичок", 90);
        _list.DoubleClick += (_, _) => EditSelected();
        layout.Controls.Add(_list, 0, 2);

        Controls.Add(layout);
    }

    /// <inheritdoc />
    public override void OnActivated() => Reload();

    private CategoryRow? Selected =>
        _list.SelectedItems.Count > 0 ? _list.SelectedItems[0].Tag as CategoryRow : null;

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
        foreach (CategoryRow row in _vm.Rows)
        {
            var item = new ListViewItem(row.Name) { Tag = row, ForeColor = Theme.FromHex(row.ColorHex) };
            item.SubItems.Add(row.HabitCount.ToString(System.Globalization.CultureInfo.InvariantCulture));
            _list.Items.Add(item);
        }

        _list.EndUpdate();
    }

    private void AddCategory()
    {
        using var form = new CategoryEditForm(
            _app.Errors, "Нова категорія", string.Empty, Category.DefaultColor,
            (name, color) => _vm.CreateAsync(name, color));
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            Render();
        }
    }

    private void EditSelected()
    {
        if (Selected is not { } row)
        {
            UiErrorHandler.Info(this, "Виберіть категорію в списку.");
            return;
        }

        using var form = new CategoryEditForm(
            _app.Errors, "Редагування категорії", row.Name, row.ColorHex,
            (name, color) => _vm.UpdateAsync(row.Id, name, color));
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            Render();
        }
    }

    private void DeleteSelected()
    {
        if (Selected is not { } row)
        {
            UiErrorHandler.Info(this, "Виберіть категорію в списку.");
            return;
        }

        if (!UiErrorHandler.Confirm(this, $"Видалити категорію «{row.Name}»?"))
        {
            return;
        }

        RunSafe(_app.Errors, this, async () =>
        {
            await _vm.DeleteAsync(row.Id);
            Render();
        });
    }
}
