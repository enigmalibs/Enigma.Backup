using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Backup.Desktop.Services;

/// <summary>For a task that is started where nothing can wait for it.</summary>
public static class DiscardedTaskExtensions
{
    extension(Task task)
    {
        /// <summary>Lets the task go on alone, and hands its failure to the safety net if it has one.</summary>
        /// <remarks>
        /// A failure nobody looks at is otherwise reported when the garbage collector comes across it: late,
        /// out of its context, or never. A cancelled task is not a failure.
        /// </remarks>
        public void ReportFault() => _ = task.ContinueWith(
            static ended =>
            {
                if (ended.Exception is { } exception)
                {
                    UnhandledExceptionHooks.Report(exception, UnhandledErrorSource.UnobservedTask);
                }
            },
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }
}
