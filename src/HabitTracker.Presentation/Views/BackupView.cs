using HabitTracker.Presentation.Support;
using HabitTracker.Presentation.ViewModels;

namespace HabitTracker.Presentation.Views;

/// <summary>«Резервні копії»: створення копії даних і відновлення з обраної копії.</summary>
public sealed class BackupView : ViewBase
{
    private readonly AppServices _app;
    private readonly BackupViewModel _vm;
    private readonly ListView _list = CreateList();

    /// <summary>Створює BackupView із потрібними залежностями.</summary>
    public BackupView(AppServices app)
    {
        _app = app ?? throw new ArgumentNullException(nameof(app));
        _vm = new BackupViewModel(app.Backup);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(20) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(CreateTitle("Резервні копії"), 0, 0);
        layout.Controls.Add(new Label
        {
            Text = "Копія містить усі звички, категорії та історію виконання. Відновлення замінює поточні дані.",
            AutoSize = true,
            ForeColor = Theme.TextMuted,
            Margin = new Padding(0, 0, 0, 8)
        }, 0, 1);

        var actions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 8) };
        Button create = CreateButton("Створити копію", primary: true);
        Button restore = CreateButton("Відновити з вибраної");
        create.Click += (_, _) => CreateBackup();
        restore.Click += (_, _) => RestoreSelected();
        actions.Controls.Add(create);
        actions.Controls.Add(restore);
        layout.Controls.Add(actions, 0, 2);

        _list.Columns.Add("Копія (дата й час)", 260);
        _list.Columns.Add("Розташування", 480);
        layout.Controls.Add(_list, 0, 3);

        Controls.Add(layout);
    }

    /// <inheritdoc />
    public override void OnActivated() => Reload();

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
        foreach (BackupItem backup in _vm.Items)
        {
            var item = new ListViewItem(backup.Title) { Tag = backup };
            item.SubItems.Add(backup.Path);
            _list.Items.Add(item);
        }

        _list.EndUpdate();
    }

    private void CreateBackup() =>
        RunSafe(_app.Errors, this, async () =>
        {
            string path = await _vm.CreateAsync();
            Render();
            UiErrorHandler.Info(this, $"Резервну копію створено:\n{path}");
        });

    private void RestoreSelected()
    {
        if (_list.SelectedItems.Count == 0 || _list.SelectedItems[0].Tag is not BackupItem backup)
        {
            UiErrorHandler.Info(this, "Виберіть копію у списку.");
            return;
        }

        if (!UiErrorHandler.Confirm(this, $"Замінити поточні дані копією «{backup.Title}»?"))
        {
            return;
        }

        RunSafe(_app.Errors, this, async () =>
        {
            await _vm.RestoreAsync(backup.Path);
            Render();
            UiErrorHandler.Info(this, "Дані відновлено.");
        });
    }
}
