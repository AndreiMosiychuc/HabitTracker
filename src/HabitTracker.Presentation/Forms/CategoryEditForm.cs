using HabitTracker.Domain.Entities;
using HabitTracker.Presentation.Support;

namespace HabitTracker.Presentation.Forms;

/// <summary>Діалог створення/редагування категорії. Збереження виконує переданий делегат; за помилки діалог лишається відкритим.</summary>
public sealed class CategoryEditForm : Form
{
    private readonly UiErrorHandler _errors;
    private readonly Func<string, string, Task> _save;
    private readonly TextBox _name = new() { Width = 260, MaxLength = Category.MaxNameLength };
    private readonly Panel _swatch = new() { Width = 40, Height = 26, BorderStyle = BorderStyle.FixedSingle };

    /// <summary>Створює CategoryEditForm із потрібними залежностями.</summary>
    public CategoryEditForm(UiErrorHandler errors, string title, string name, string colorHex, Func<string, string, Task> save)
    {
        _errors = errors ?? throw new ArgumentNullException(nameof(errors));
        _save = save ?? throw new ArgumentNullException(nameof(save));

        Text = title;
        Font = Theme.Base;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(380, 150);

        _name.Text = name;
        _swatch.BackColor = Theme.FromHex(colorHex);

        var pick = new Button { Text = "Колір…", AutoSize = true };
        pick.Click += (_, _) => PickColor();

        var saveButton = new Button { Text = "Зберегти", AutoSize = true };
        var cancel = new Button { Text = "Скасувати", AutoSize = true, DialogResult = DialogResult.Cancel };
        saveButton.Click += async (_, _) => await SaveAsync();
        AcceptButton = saveButton;
        CancelButton = cancel;

        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Padding = new Padding(16) };
        table.Controls.Add(new Label { Text = "Назва *", AutoSize = true, Margin = new Padding(0, 6, 8, 0) }, 0, 0);
        table.Controls.Add(_name, 1, 0);
        table.Controls.Add(new Label { Text = "Колір", AutoSize = true, Margin = new Padding(0, 8, 8, 0) }, 0, 1);

        var colorRow = new FlowLayoutPanel { AutoSize = true };
        colorRow.Controls.Add(_swatch);
        colorRow.Controls.Add(pick);
        table.Controls.Add(colorRow, 1, 1);

        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(saveButton);
        table.Controls.Add(buttons, 1, 2);
        Controls.Add(table);
    }

    private void PickColor()
    {
        using var dialog = new ColorDialog { Color = _swatch.BackColor, FullOpen = true };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _swatch.BackColor = dialog.Color;
        }
    }

    private async Task SaveAsync()
    {
        try
        {
            await _save(_name.Text, Theme.ToHex(_swatch.BackColor));
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _errors.Handle(ex, this);
        }
    }
}
