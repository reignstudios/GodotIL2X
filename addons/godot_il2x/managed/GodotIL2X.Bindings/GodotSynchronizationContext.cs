using System;
using System.Collections.Generic;
using System.Threading;
using Godot.NativeInterop;

namespace Godot;

/// <summary>
/// The synchronization context of Godot's main thread. With it the code after an
/// <c>await</c> in a method that was started on the main thread runs on the main thread
/// again: after <c>await Task.Delay(...)</c>, <c>await Task.Run(...)</c> or any other task.
///
/// What is posted to it runs once a frame, at one fixed point: after every node was
/// processed, in the order it was posted. What is posted while that runs waits for the
/// next frame. An exception there is caught and reported in Godot's error output, which
/// is where the exception of an <c>async void</c> method ends up.
///
/// Any thread may post to it. That is also the way from another thread back to the main
/// thread: <c>GodotSynchronizationContext.Instance.Post(_ => label.Text = text, null)</c>.
/// </summary>
public sealed class GodotSynchronizationContext : SynchronizationContext
{
    private struct Work
    {
        public SendOrPostCallback Callback;
        public object? State;
        public ManualResetEventSlim? Done;
    }

    private static GodotSynchronizationContext? s_instance;
    private static int s_exceptionsReported;

    private readonly object _lock = new object();
    private List<Work> _pending = new List<Work>();
    private List<Work> _running = new List<Work>();

    /// <summary>The context of Godot's main thread, from the start of the extension to its end.</summary>
    public static GodotSynchronizationContext Instance => s_instance ?? throw new InvalidOperationException("Godot has not initialized the extension.");

    /// <summary>How many exceptions of posted work this context has caught and reported since the start.</summary>
    public static int ExceptionsReported => s_exceptionsReported;

    /// <summary>True on Godot's main thread, the thread that processes the nodes.</summary>
    public static bool IsMainThread => ExtensionMain.IsMainThread;

    /// <summary>Runs the work on the main thread, in the frame that is running or the next one. Returns at once.</summary>
    public override void Post(SendOrPostCallback d, object? state)
    {
        var work = new Work { Callback = d, State = state };
        lock (_lock)
        {
            _pending.Add(work);
        }
    }

    /// <summary>
    /// Runs the work on the main thread and returns when it has run: at once when called on
    /// the main thread, otherwise after the main thread reached the point of its frame.
    /// </summary>
    public override void Send(SendOrPostCallback d, object? state)
    {
        if (ExtensionMain.IsMainThread)
        {
            d(state);
            return;
        }
        var done = new ManualResetEventSlim(false);
        var work = new Work { Callback = d, State = state, Done = done };
        lock (_lock)
        {
            _pending.Add(work);
        }
        done.Wait();
        done.Dispose();
    }

    /// <summary>There is one main thread, so the copy is the context itself.</summary>
    public override SynchronizationContext CreateCopy() => this;

    /// <summary>Makes the context and gives it to the calling thread, which is Godot's main thread.</summary>
    internal static void Install()
    {
        s_instance = new GodotSynchronizationContext();
        SetSynchronizationContext(s_instance);
    }

    /// <summary>Takes the context from the main thread again. Work that is still waiting does not run.</summary>
    internal static void Uninstall()
    {
        GodotSynchronizationContext? context = s_instance;
        if (context == null)
        {
            return;
        }
        if (ReferenceEquals(Current, context))
        {
            SetSynchronizationContext(null);
        }
        s_instance = null;
        // A thread that waits in Send must not wait forever.
        lock (context._lock)
        {
            for (int i = 0; i < context._pending.Count; i++)
            {
                context._pending[i].Done?.Set();
            }
            context._pending.Clear();
        }
    }

    /// <summary>Runs what was posted, once a frame on the main thread.</summary>
    internal static void ExecutePending()
    {
        GodotSynchronizationContext? context = s_instance;
        if (context == null)
        {
            return;
        }
        // Code that Godot calls sees the context: a thread has one context, but a runtime
        // may hand a call from outside a fresh state.
        if (!ReferenceEquals(Current, context))
        {
            SetSynchronizationContext(context);
        }
        List<Work> running;
        lock (context._lock)
        {
            if (context._pending.Count == 0)
            {
                return;
            }
            running = context._pending;
            context._pending = context._running;
            context._running = running;
        }
        for (int i = 0; i < running.Count; i++)
        {
            Work work = running[i];
            try
            {
                work.Callback(work.State);
            }
            catch (Exception exception)
            {
                Interlocked.Increment(ref s_exceptionsReported);
                ErrorReporting.Report(exception, "code that continues after an await");
            }
            if (work.Done != null)
            {
                work.Done.Set();
            }
        }
        running.Clear();
    }
}
