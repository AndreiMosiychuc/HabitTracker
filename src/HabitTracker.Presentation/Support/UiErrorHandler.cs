using HabitTracker.Application.Abstractions;
using HabitTracker.Domain.Exceptions;

namespace HabitTracker.Presentation.Support;

/// <summary>
/// Єдине місце, де винятки перетворюються на повідомлення для користувача. Помилки правил (валідація, дублікати)
/// показуються як попередження; помилки сховища й непередбачені — записуються в журнал і показуються як помилка.
/// Жоден виняток не «ковтається» мовчки.
/// </summary>
public sealed class UiErrorHandler
{
    private const string Caption = "Трекер звичок";
    private readonly IAppLogger _logger;

    /// <summary>Створює UiErrorHandler із потрібними залежностями.</summary>
    public UiErrorHandler(IAppLogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>Показує користувачу повідомлення про виняток і за потреби журналює його.</summary>
    public void Handle(Exception exception, IWin32Window? owner = null)
    {
        ArgumentNullException.ThrowIfNull(exception);

        switch (exception)
        {
            case StorageException storage:
                _logger.Error("Помилка сховища даних.", storage);
                Show(owner, $"Не вдалося працювати з файлами даних.\n\n{storage.Message}\n\nДеталі записано в журнал.", MessageBoxIcon.Error);
                break;

            case DomainException domain:
                _logger.Warning($"Дію відхилено правилом предметної області: {domain.Message}");
                Show(owner, domain.Message, MessageBoxIcon.Warning);
                break;

            default:
                _logger.Error("Непередбачена помилка.", exception);
                Show(owner, "Сталася непередбачена помилка. Деталі записано в журнал.", MessageBoxIcon.Error);
                break;
        }
    }

    /// <summary>Запитує підтвердження небезпечної дії.</summary>
    public static bool Confirm(IWin32Window? owner, string question) =>
        MessageBox.Show(owner, question, Caption, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2)
            == DialogResult.Yes;

    /// <summary>Показує інформаційне повідомлення.</summary>
    public static void Info(IWin32Window? owner, string message) => Show(owner, message, MessageBoxIcon.Information);

    private static void Show(IWin32Window? owner, string message, MessageBoxIcon icon) =>
        MessageBox.Show(owner, message, Caption, MessageBoxButtons.OK, icon);
}
