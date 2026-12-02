using HabitTracker.Application.Abstractions;
using HabitTracker.Application.Services;
using HabitTracker.Domain.Common;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Repositories;
using HabitTracker.Infrastructure.Backup;
using HabitTracker.Infrastructure.Logging;
using HabitTracker.Infrastructure.Repositories;
using HabitTracker.Infrastructure.Storage;
using HabitTracker.Presentation.Forms;
using HabitTracker.Presentation.Support;
using WinApp = System.Windows.Forms.Application;

namespace HabitTracker.Presentation;

/// <summary>
/// Точка входу й корінь композиції: тут, і лише тут, створюються конкретні класи
/// (репозиторії, сервіси) та з'єднуються між собою вручну. Решта коду знає тільки інтерфейси.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        StoragePaths paths = StoragePaths.CreateDefault();
        var logger = new FileLogger(paths.LogFile);
        var errors = new UiErrorHandler(logger);

        WinApp.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        WinApp.ThreadException += (_, e) => errors.Handle(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            logger.Error("Фатальна помилка.", e.ExceptionObject as Exception);

        AppServices services;
        try
        {
            services = Compose(paths, logger, errors);
        }
        catch (StorageException ex)
        {
            logger.Error("Не вдалося завантажити дані під час запуску.", ex);
            MessageBox.Show(
                $"Не вдалося завантажити дані:\n{ex.Message}\n\nДеталі записано в журнал:\n{paths.LogFile}",
                "Трекер звичок", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        logger.Info("Застосунок запущено.");
        WinApp.Run(new MainForm(services));
        logger.Info("Застосунок закрито.");
    }

    private static AppServices Compose(StoragePaths paths, IAppLogger logger, UiErrorHandler errors)
    {
        Directory.CreateDirectory(paths.DataDirectory);

        var store = new JsonFileStore();
        var categories = new JsonCategoryRepository(store, paths.CategoriesFile, logger);
        var habits = new JsonHabitRepository(store, paths.HabitsFile, logger);
        var records = new JsonHabitRecordRepository(store, paths.RecordsFile, logger);

        var warnings = new List<string>();
        LoadWithRecovery(categories, "категорії", logger, warnings);
        LoadWithRecovery(habits, "звички", logger, warnings);
        LoadWithRecovery(records, "відмітки виконання", logger, warnings);

        TimeProvider time = TimeProvider.System;
        var streaks = new StreakCalculator();
        var categoryService = new CategoryService(categories, habits);
        categoryService.EnsureDefaultCategoriesAsync().GetAwaiter().GetResult();

        if (warnings.Count > 0)
        {
            MessageBox.Show(
                "Деякі файли даних були пошкоджені й перейменовані (*.corrupt-*). "
                + "Для них створено порожні дані; відновити їх можна з резервної копії.\n\n"
                + string.Join("\n", warnings),
                "Трекер звичок", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        return new AppServices(
            new HabitService(habits, categories, records, time),
            categoryService,
            new CompletionService(habits, records, time),
            new HabitQueryService(habits, categories, records, streaks, time),
            new StatisticsService(habits, records, streaks, time),
            new JsonBackupService(paths, store, habits, categories, records, time, logger),
            time,
            errors);
    }

    /// <summary>
    /// Завантажує сховище. Якщо файл пошкоджено, репозиторій уже перейменував його у *.corrupt-*,
    /// тому друга спроба починає з порожніх даних; користувач дізнається про це з повідомлення.
    /// </summary>
    private static void LoadWithRecovery<T>(IRepository<T> repository, string title, IAppLogger logger, List<string> warnings)
        where T : IEntity
    {
        try
        {
            repository.LoadAsync().GetAwaiter().GetResult();
        }
        catch (StorageException ex)
        {
            logger.Error($"Файл «{title}» пошкоджено, запуск з порожніми даними.", ex);
            warnings.Add($"• {title}: {ex.Message}");
            repository.LoadAsync().GetAwaiter().GetResult();
        }
    }
}
