using System.Diagnostics;

namespace HabitTracker.Tests.Support;

/// <summary>Тимчасова папка для файлових тестів; видаляється разом із вмістом після тесту.</summary>
internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        FullPath = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "HabitTrackerTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(FullPath);
    }

    public string FullPath { get; }

    public void Dispose()
    {
        try
        {
            Directory.Delete(FullPath, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Не вдалося видалити тимчасову папку {FullPath}: {ex.Message}");
        }
    }
}
