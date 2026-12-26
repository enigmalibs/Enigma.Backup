using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using Enigma.Backup.Desktop.Settings;
using Microsoft.Extensions.Logging;

namespace Enigma.Backup.Desktop.Logging;

/// <summary>
/// Writes the app's log to a file beside the settings, so what happened can still be read once the app
/// has closed.
/// </summary>
/// <remarks>
/// <para>
/// <c>enigma-backup.log</c> is always the current file. When it is full it becomes
/// <c>enigma-backup.1.log</c>, the older ones move up by one, and the oldest is deleted — so the log never
/// takes more than its number of files times their size.
/// </para>
/// <para>
/// The file is opened for each entry and closed again. The app logs a few lines a run, so that costs
/// nothing that shows, and in return the last line before a crash is on disk, nothing has to be flushed on
/// exit, and two running copies of the app can write to the same log.
/// </para>
/// <para>
/// A log that cannot be written loses the line and says nothing: it is where failures are reported, so it
/// has nowhere to report its own, and it must never be what stops a backup.
/// </para>
/// </remarks>
public sealed class RollingFileLoggerProvider : ILoggerProvider
{
    private const string FileStem = "enigma-backup";
    private const string FileExtension = ".log";
    private const string TimestampFormat = "yyyy-MM-dd HH:mm:ss.fff zzz";

    private readonly Lock _gate = new();
    private readonly string _directory;
    private readonly TimeProvider _timeProvider;
    private readonly long _maximumFileSize;
    private readonly int _maximumFiles;

    /// <summary>Creates a provider; nothing is created on disk until something is logged.</summary>
    /// <param name="directory">The folder the files are written to, created when needed.</param>
    /// <param name="timeProvider">Dates each entry, in local time.</param>
    /// <param name="maximumFileSize">The size, in bytes, a file is not grown beyond.</param>
    /// <param name="maximumFiles">How many files are kept, the current one included.</param>
    public RollingFileLoggerProvider(
        string directory,
        TimeProvider timeProvider,
        long maximumFileSize = 1024 * 1024,
        int maximumFiles = 5)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumFileSize, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumFiles, 1);

        _directory = Path.GetFullPath(directory);
        _timeProvider = timeProvider;
        _maximumFileSize = maximumFileSize;
        _maximumFiles = maximumFiles;
    }

    /// <summary>The <c>logs</c> folder beside <c>settings.json</c> and the profiles.</summary>
    public static string DefaultDirectory { get; } = Path.Combine(AppSettingsStore.DefaultDirectory, "logs");

    /// <summary>The file entries are written to now.</summary>
    public string CurrentFilePath => PathOf(0);

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    /// <inheritdoc />
    public void Dispose()
    {
        // Nothing is held open between two entries.
    }

    private void Write(LogLevel level, string category, string message, Exception? exception)
    {
        string text = string.Create(
            CultureInfo.InvariantCulture,
            $"{_timeProvider.GetLocalNow().ToString(TimestampFormat, CultureInfo.InvariantCulture)} [{Label(level)}] {category}: {message}");

        if (exception is not null)
        {
            text += Environment.NewLine + exception;
        }

        // An entry's further lines are indented, so only an entry starts at the margin — whatever a stack
        // trace, or a file name with a line break in it, contains.
        byte[] entry = Encoding.UTF8.GetBytes(text.ReplaceLineEndings(Environment.NewLine + "    ") + Environment.NewLine);

        lock (_gate)
        {
            try
            {
                Directory.CreateDirectory(_directory);
                RollWhenFull(entry.Length);

                using FileStream file = new(CurrentFilePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
                file.Write(entry);
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                // See the remarks: the line is lost, and the app goes on.
            }
        }
    }

    private void RollWhenFull(int entryLength)
    {
        FileInfo current = new(CurrentFilePath);
        if (!current.Exists || current.Length == 0 || current.Length + entryLength <= _maximumFileSize)
        {
            return;
        }

        File.Delete(PathOf(_maximumFiles - 1));

        for (int index = _maximumFiles - 2; index >= 0; index--)
        {
            if (File.Exists(PathOf(index)))
            {
                File.Move(PathOf(index), PathOf(index + 1), overwrite: true);
            }
        }
    }

    /// <summary>The path of a log file: 0 is the current one, and the higher the number the older the file.</summary>
    private string PathOf(int index) =>
        Path.Combine(_directory, index == 0 ? FileStem + FileExtension : $"{FileStem}.{index}{FileExtension}");

    private static string Label(LogLevel level) => level switch
    {
        LogLevel.Information => "info",
        LogLevel.Warning => "warn",
        LogLevel.Error => "error",
        LogLevel.Critical => "critical",
        _ => level.ToString(),
    };

    /// <summary>One category's logger; everything it writes goes to the provider's one file.</summary>
    private sealed class FileLogger : ILogger
    {
        private readonly RollingFileLoggerProvider _provider;
        private readonly string _category;

        public FileLogger(RollingFileLoggerProvider provider, string category)
        {
            _provider = provider;
            _category = category;
        }

        /// <remarks>Whatever the app's own level is set to: a debug log would push the runs out of the files.</remarks>
        public bool IsEnabled(LogLevel logLevel) => logLevel is >= LogLevel.Information and not LogLevel.None;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull =>
            null;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);

            if (IsEnabled(logLevel))
            {
                _provider.Write(logLevel, _category, formatter(state, exception), exception);
            }
        }
    }
}
