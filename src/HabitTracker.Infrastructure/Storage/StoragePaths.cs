namespace HabitTracker.Infrastructure.Storage;

/// <summary>
/// Розташування папок і файлів даних. Кореневу папку задає корінь композиції;
/// у тестах вона вказує на тимчасову папку.
/// </summary>
public sealed class StoragePaths
{
    /// <summary>Створює набір шляхів відносно кореневої папки.</summary>
    /// <param name="rootDirectory">Коренева папка даних застосунку.</param>
    public StoragePaths(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        RootDirectory = rootDirectory;
        DataDirectory = Path.Combine(rootDirectory, "data");
        HabitsFile = Path.Combine(DataDirectory, "habits.json");
        CategoriesFile = Path.Combine(DataDirectory, "categories.json");
        RecordsFile = Path.Combine(DataDirectory, "records.json");
        BackupsDirectory = Path.Combine(rootDirectory, "backups");
        LogsDirectory = Path.Combine(rootDirectory, "logs");
        LogFile = Path.Combine(LogsDirectory, "app.log");
    }

    /// <summary>Коренева папка даних.</summary>
    public string RootDirectory { get; }

    /// <summary>Папка з файлами даних.</summary>
    public string DataDirectory { get; }

    /// <summary>Файл звичок.</summary>
    public string HabitsFile { get; }

    /// <summary>Файл категорій.</summary>
    public string CategoriesFile { get; }

    /// <summary>Файл записів виконання.</summary>
    public string RecordsFile { get; }

    /// <summary>Папка резервних копій.</summary>
    public string BackupsDirectory { get; }

    /// <summary>Папка журналів.</summary>
    public string LogsDirectory { get; }

    /// <summary>Файл журналу застосунку.</summary>
    public string LogFile { get; }

    /// <summary>Усі три файли даних (звички, категорії, записи).</summary>
    public IReadOnlyList<string> DataFiles => new[] { HabitsFile, CategoriesFile, RecordsFile };

    /// <summary>Стандартне розташування: <c>%APPDATA%\HabitTracker</c>.</summary>
    public static StoragePaths CreateDefault() =>
        new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HabitTracker"));
}
