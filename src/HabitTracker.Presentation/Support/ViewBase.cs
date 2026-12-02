namespace HabitTracker.Presentation.Support;

/// <summary>Базовий клас розділів головного вікна: заповнює область вмісту й оновлюється при відкритті.</summary>
public abstract class ViewBase : UserControl
{
    protected ViewBase()
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Background;
        Font = Theme.Base;
        DoubleBuffered = true;
    }

    /// <summary>Викликається щоразу, коли розділ показується користувачу: тут перечитуються дані.</summary>
    public abstract void OnActivated();

    /// <summary>Створює заголовок розділу.</summary>
    protected static Label CreateTitle(string text) => new()
    {
        Text = text,
        Font = Theme.Title,
        ForeColor = Theme.TextPrimary,
        AutoSize = true,
        Margin = new Padding(0, 0, 0, 8)
    };

    /// <summary>Створює кнопку у фірмовому стилі.</summary>
    protected static Button CreateButton(string text, bool primary = false)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(10, 4, 10, 4),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            BackColor = primary ? Theme.Accent : Theme.Surface,
            ForeColor = primary ? Color.White : Theme.TextPrimary,
            Margin = new Padding(0, 0, 8, 0)
        };
        button.FlatAppearance.BorderColor = primary ? Theme.Accent : Theme.Border;
        return button;
    }

    /// <summary>Створює «картку» показника: підпис угорі й велике значення. Значення змінюється через <paramref name="value"/>.</summary>
    protected static Panel CreateCard(string caption, out Label value)
    {
        var card = new Panel
        {
            Size = new Size(190, 110),
            BackColor = Theme.Surface,
            Margin = new Padding(0, 0, 12, 0),
            Padding = new Padding(14, 10, 14, 10)
        };
        var captionLabel = new Label
        {
            Text = caption,
            ForeColor = Theme.TextMuted,
            Font = Theme.Small,
            Dock = DockStyle.Top,
            Height = 36
        };
        value = new Label
        {
            Text = "—",
            ForeColor = Theme.TextPrimary,
            Font = Theme.BigNumber,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        card.Controls.Add(value);
        card.Controls.Add(captionLabel);
        return card;
    }

    /// <summary>Створює таблицю у єдиному стилі.</summary>
    protected static ListView CreateList() => new()
    {
        View = View.Details,
        FullRowSelect = true,
        GridLines = false,
        HideSelection = false,
        MultiSelect = false,
        BorderStyle = BorderStyle.None,
        BackColor = Theme.Surface,
        Font = Theme.Base,
        Dock = DockStyle.Fill
    };

    /// <summary>Виконує синхронну дію з обробкою помилок: єдине місце, де розділи перехоплюють винятки при перечитуванні даних.</summary>
    protected static void Guard(UiErrorHandler errors, IWin32Window owner, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            errors.Handle(ex, owner);
        }
    }

    /// <summary>Виконує асинхронну дію з обробкою помилок; обробники подій тримають лише такі виклики, без логіки.</summary>
    protected static async void RunSafe(UiErrorHandler errors, IWin32Window owner, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            errors.Handle(ex, owner);
        }
    }
}
