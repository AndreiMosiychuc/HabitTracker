using HabitTracker.Application.Abstractions;

namespace HabitTracker.Presentation.ViewModels;

/// <summary>Елемент списку резервних копій.</summary>
public sealed record BackupItem(string Path, string Title);

/// <summary>Дані екрана «Резервні копії».</summary>
public sealed class BackupViewModel
{
    private readonly IBackupService _backup;

    /// <summary>Створює BackupViewModel із потрібними залежностями.</summary>
    public BackupViewModel(IBackupService backup)
    {
        _backup = backup ?? throw new ArgumentNullException(nameof(backup));
    }

    /// <summary>Наявні копії, найновіші першими.</summary>
    public IReadOnlyList<BackupItem> Items { get; private set; } = Array.Empty<BackupItem>();

    /// <summary>Перечитує список копій.</summary>
    public void Refresh() =>
        Items = _backup.GetBackups()
            .Select(path => new BackupItem(path, System.IO.Path.GetFileName(path)))
            .ToList();

    /// <summary>Створює копію й повертає шлях до неї.</summary>
    public async Task<string> CreateAsync()
    {
        string path = await _backup.CreateBackupAsync();
        Refresh();
        return path;
    }

    /// <summary>Відновлює дані з копії.</summary>
    public async Task RestoreAsync(string path)
    {
        await _backup.RestoreAsync(path);
        Refresh();
    }
}
