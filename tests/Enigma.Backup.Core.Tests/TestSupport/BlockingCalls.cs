using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Enigma.Backup.Core.Encryption;

namespace Enigma.Backup.Core.Tests.TestSupport;

/// <summary>
/// Notices every use of the container streams' bridge from synchronous to asynchronous code, anywhere in the
/// process, for as long as it exists.
/// </summary>
/// <remarks>
/// The bridge and the streams are internal and the file under them belongs to the services, so there is nothing a
/// test could wrap. But the bridge starts a task, the runtime can report every task that is started, and it does so
/// on the thread that starts it, whose call stack then names who it was.
/// </remarks>
public sealed class BlockingCalls : EventListener
{
    private const string TaskEvents = "System.Threading.Tasks.TplEventSource";
    private const EventKeywords Tasks = (EventKeywords)0x2;

    private static readonly Type Bridge = typeof(IKeyDerivation).Assembly.GetType("Enigma.Backup.Core.Encryption.Blocking", throwOnError: true)!;

    // Set by the first event at the latest: the base constructor enables them before this class's own has run.
    private ConcurrentQueue<string>? _seen;

    /// <summary>The call stack of every use so far.</summary>
    public IReadOnlyList<string> Seen => [.. _seen ?? []];

    /// <summary>Uses the bridge, so that a test can tell whether this would notice.</summary>
    public static void MakeOne()
    {
        MethodInfo run = Bridge.GetMethods(BindingFlags.Public | BindingFlags.Static).Single(static method => !method.IsGenericMethod);

        run.Invoke(null, [(Func<Task>)(static () => Task.CompletedTask)]);
    }

    /// <inheritdoc />
    protected override void OnEventSourceCreated(EventSource eventSource)
    {
        if (eventSource.Name == TaskEvents)
        {
            EnableEvents(eventSource, EventLevel.Informational, Tasks);
        }
    }

    /// <inheritdoc />
    protected override void OnEventWritten(EventWrittenEventArgs eventData)
    {
        if (eventData.EventName != "TaskScheduled")
        {
            return;
        }

        StackTrace stack = new();
        if (stack.GetFrames().Any(static frame => frame.GetMethod()?.DeclaringType == Bridge))
        {
            (_seen ??= new ConcurrentQueue<string>()).Enqueue(stack.ToString());
        }
    }
}
