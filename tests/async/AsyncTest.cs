using System;
using System.Threading;
using System.Threading.Tasks;
using Godot;

/// <summary>
/// async and await on Godot's main thread, and calls into Godot from other threads.
/// The code after an await in a method that started on the main thread runs on the main
/// thread again, at the point of the frame where Godot empties the queue of the
/// synchronization context: never in the middle of _Process. An exception after an await
/// in an "async void" method is reported and ends nothing.
///
/// From another thread (one made in C#, one of the engine's WorkerThreadPool) the test
/// does what is allowed there: it calls singletons that are safe on any thread, makes and
/// uses an object no other thread knows, and hands work to the main thread with
/// CallDeferred and through the synchronization context.
///
/// The checks run one after another in one async method, so their order is always the
/// same. Nothing waits for a number of frames: each step awaits the thing itself, and
/// the test gives up after twenty seconds.
/// </summary>
public partial class AsyncTest : TestCase
{
    private const ulong LimitMsec = 20000UL;

    private int _mainThread;
    private bool _inProcess;
    private ulong _started;
    private Node _target = null!;

    protected override string Area => "async";

    protected override bool FinishesInReady => false;

    protected override void Run()
    {
        _mainThread = System.Environment.CurrentManagedThreadId;
        _started = Time.GetTicksMsec();
        _target = GetNode("Target");
        Check("context.on_the_main_thread", SynchronizationContext.Current is GodotSynchronizationContext && ReferenceEquals(SynchronizationContext.Current, GodotSynchronizationContext.Instance) && GodotSynchronizationContext.IsMainThread);
        Body();
    }

    public override void _Process(double delta)
    {
        _inProcess = true;
        if (!Finished && Time.GetTicksMsec() - _started > LimitMsec)
        {
            Fail("finished_in_time", "the test did not finish in twenty seconds");
            Finish();
        }
        _inProcess = false;
    }

    private bool OnMain => System.Environment.CurrentManagedThreadId == _mainThread;

    private bool InTime => Time.GetTicksMsec() - _started <= LimitMsec;

    /// <summary>An "async void" method: an exception in it goes to the synchronization context, which reports it.</summary>
    private async void Body()
    {
        try
        {
            await Delays();
            await Tasks();
            await MoreTasks();
            await Exceptions();
            await Threads();
            await WorkerPool();
        }
        catch (Exception exception)
        {
            Fail("exception", exception.GetType().Name + ": " + exception.Message);
        }
        if (!Finished)
        {
            Finish();
        }
    }

    private async Task Delays()
    {
        ulong frame = Engine.GetProcessFrames();
        await Task.Delay(5);
        Check("delay.continues_on_the_main_thread", OnMain);
        Check("delay.continues_between_the_frames", !_inProcess && Engine.GetProcessFrames() >= frame);
        Check("delay.context_is_still_there", ReferenceEquals(SynchronizationContext.Current, GodotSynchronizationContext.Instance));
        await Task.Yield();
        Check("yield.continues_on_the_main_thread", OnMain && !_inProcess);
        // What is posted runs in the order it was posted, and what a callback posts runs a frame later.
        string order = "";
        ulong first = 0UL;
        ulong second = 0UL;
        var done = new TaskCompletionSource<bool>();
        GodotSynchronizationContext context = GodotSynchronizationContext.Instance;
        context.Post(_ =>
        {
            order += "a";
            first = Engine.GetProcessFrames();
            context.Post(_ =>
            {
                order += "c";
                second = Engine.GetProcessFrames();
                done.SetResult(true);
            }, null);
        }, null);
        context.Post(_ => order += "b", null);
        await done.Task;
        Check("post.in_order_and_once_a_frame", order == "abc" && second == first + 1UL, order + " " + (second - first));
        bool sent = false;
        context.Send(_ => sent = true, null);
        Check("send.on_the_main_thread_runs_at_once", sent);
        // Awaiting a signal still continues inside the emit, as before.
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Check("signal.continues_on_the_main_thread", OnMain);
    }

    private async Task Tasks()
    {
        int worker = 0;
        int answer = await Task.Run(() =>
        {
            worker = System.Environment.CurrentManagedThreadId;
            return 6 * 7;
        });
        Check("task_run.result", answer == 42);
        Check("task_run.ran_on_another_thread", worker != 0 && worker != _mainThread);
        Check("task_run.continues_on_the_main_thread", OnMain && !_inProcess);

        int sum = await Sum(4);
        Check("chain.result", sum == 10);
        Check("chain.continues_on_the_main_thread", OnMain);

        Task<int> a = Square(3);
        Task<int> b = Square(4);
        // The tasks are given as an array: "Task.WhenAll(a, b)" is, to the compiler of C# 13, the overload
        // that takes a ReadOnlySpan, which the core library of IL2X does not have (see AGENTS.md).
        int[] both = await Task.WhenAll(new Task<int>[] { a, b });
        Check("when_all", both.Length == 2 && both[0] == 9 && both[1] == 16 && OnMain);

        int continuedOn = await WithoutContext();
        Check("configure_await_false.continues_on_another_thread", continuedOn != 0 && continuedOn != _mainThread);
        Check("configure_await_false.the_caller_is_back_on_the_main_thread", OnMain);
    }

    /// <summary>
    /// ConfigureAwait(false) gives the context up: the code after the await runs on the thread
    /// that completed the task, here the one of the timer, and must not use the scene tree.
    /// The method that awaits this one has its own await, and is back on the main thread.
    /// </summary>
    private static async Task<int> WithoutContext()
    {
        await Task.Delay(50).ConfigureAwait(false);
        return System.Environment.CurrentManagedThreadId;
    }

    /// <summary>The other things a game awaits: the first of several tasks, a ValueTask, a stream of values, a wait that is cancelled.</summary>
    private async Task MoreTasks()
    {
        Task<int> slow = After(2000, 1);
        Task<int> fast = After(1, 2);
        Task<int> first = await Task.WhenAny(new Task<int>[] { slow, fast });
        Check("when_any", ReferenceEquals(first, fast) && await first == 2 && OnMain);

        int cached = await Cached(true);
        int computed = await Cached(false);
        Check("value_task", cached == 7 && computed == 8 && OnMain);

        int total = 0;
        bool alwaysOnMain = true;
        await foreach (int value in Count(4))
        {
            total += value;
            alwaysOnMain &= OnMain;
        }
        Check("await_foreach", total == 10 && alwaysOnMain);

        // A wait that is given up: the await throws, on the main thread.
        var source = new CancellationTokenSource();
        Task waiting = Task.Delay(60000, source.Token);
        source.Cancel();
        bool cancelled = false;
        try
        {
            await waiting;
        }
        catch (OperationCanceledException)
        {
            cancelled = true;
        }
        Check("cancelled_delay", cancelled && waiting.IsCanceled && OnMain);
        source.Dispose();

        // A timer calls on a thread of its own, and hands the result to the main thread.
        var rang = new TaskCompletionSource<int>();
        var timer = new System.Threading.Timer(_ => rang.TrySetResult(System.Environment.CurrentManagedThreadId), null, 5, Timeout.Infinite);
        int timerThread = await rang.Task;
        timer.Dispose();
        Check("timer", timerThread != _mainThread && OnMain);
    }

    private static async Task<int> After(int milliseconds, int result)
    {
        await Task.Delay(milliseconds);
        return result;
    }

    private static async ValueTask<int> Cached(bool known)
    {
        if (known)
        {
            return 7;
        }
        await Task.Delay(1);
        return 8;
    }

    private static async System.Collections.Generic.IAsyncEnumerable<int> Count(int upTo)
    {
        for (int i = 1; i <= upTo; i++)
        {
            await Task.Delay(1);
            yield return i;
        }
    }

    /// <summary>1 + 2 + ... + n, one awaited step for each number.</summary>
    private async Task<int> Sum(int n)
    {
        if (n == 0)
        {
            return 0;
        }
        await Task.Delay(1);
        return n + await Sum(n - 1);
    }

    private static async Task<int> Square(int value)
    {
        await Task.Yield();
        return value * value;
    }

    private async Task Exceptions()
    {
        // An exception that an awaited method throws arrives at the await.
        string caught = "";
        try
        {
            await FailsLater();
        }
        catch (InvalidOperationException exception)
        {
            caught = exception.Message;
        }
        Check("exception.of_an_awaited_task_arrives", caught == "from a task" && OnMain);

        // Nobody awaits an "async void" method: its exception is reported, and the game goes on.
        int before = GodotSynchronizationContext.ExceptionsReported;
        ThrowsAfterADelay();
        while (GodotSynchronizationContext.ExceptionsReported == before && InTime)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Check("exception.after_await_in_async_void_is_reported", GodotSynchronizationContext.ExceptionsReported == before + 1);
        before = GodotSynchronizationContext.ExceptionsReported;
        ThrowsAfterASignal();
        while (GodotSynchronizationContext.ExceptionsReported == before && InTime)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Check("exception.after_a_signal_in_async_void_is_reported", GodotSynchronizationContext.ExceptionsReported == before + 1);
        await Task.Delay(1);
        Check("exception.the_game_goes_on", OnMain);
    }

    private static async Task FailsLater()
    {
        await Task.Delay(1);
        throw new InvalidOperationException("from a task");
    }

    private static async void ThrowsAfterADelay()
    {
        await Task.Delay(1);
        throw new InvalidOperationException("deliberate, thrown by the test async.exception.after_await_in_async_void_is_reported");
    }

    private async void ThrowsAfterASignal()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        throw new InvalidOperationException("deliberate, thrown by the test async.exception.after_a_signal_in_async_void_is_reported");
    }

    /// <summary>A thread made in C# does what a thread may do.</summary>
    private async Task Threads()
    {
        var finished = new TaskCompletionSource<bool>();
        GodotSynchronizationContext context = GodotSynchronizationContext.Instance;
        int threadId = 0;
        bool ticks = false;
        bool sawNoContext = false;
        bool notMain = false;
        Color pixel = default;
        int deferredOn = 0;
        int postedOn = 0;
        int sentOn = 0;
        string nameAfterwards = "";
        string failure = "";
        var thread = new Thread(() =>
        {
            try
            {
                threadId = System.Environment.CurrentManagedThreadId;
                sawNoContext = SynchronizationContext.Current == null;
                notMain = !GodotSynchronizationContext.IsMainThread;
                // Singletons that are safe on any thread.
                ticks = Time.GetTicksUsec() > 0UL && OS.GetName().Length > 0;
                // An object made here, which no other thread knows.
                Image image = Image.CreateEmpty(4, 4, false, Image.Format.Rgba8);
                image.Fill(Colors.Green);
                pixel = image.GetPixel(2, 2);
                // The scene tree belongs to the main thread: Godot refuses this with an error, and nothing changes.
                _target.Name = "FromTheThread";
                nameAfterwards = _target.Name;
                // Work for the main thread, three ways.
                _target.CallDeferred("set_name", "Renamed");
                Callable.From(() => deferredOn = System.Environment.CurrentManagedThreadId).CallDeferred();
                context.Post(_ => postedOn = System.Environment.CurrentManagedThreadId, null);
                // Send waits here until the main thread has run it.
                context.Send(_ => sentOn = System.Environment.CurrentManagedThreadId, null);
                if (sentOn == 0)
                {
                    failure = "Send returned before the work ran";
                }
            }
            catch (Exception exception)
            {
                failure = exception.GetType().Name + ": " + exception.Message;
            }
            finished.SetResult(true);
        });
        thread.Start();
        await finished.Task;
        // CallDeferred runs when the engine empties its queue, which may be a frame later.
        while ((deferredOn == 0 || _target.Name != "Renamed") && InTime)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Check("thread.ran", failure == "" && threadId != 0 && threadId != _mainThread && notMain, failure);
        Check("thread.has_no_context_of_its_own", sawNoContext);
        Check("thread.safe_singletons", ticks);
        Check("thread.object_of_its_own", pixel == Colors.Green);
        Check("thread.changing_the_tree_is_refused", nameAfterwards == "Target", nameAfterwards);
        Check("thread.call_deferred_runs_on_the_main_thread", _target.Name == "Renamed" && deferredOn == _mainThread);
        Check("thread.post_and_send_run_on_the_main_thread", postedOn == _mainThread && sentOn == _mainThread);
        Check("thread.await_continues_on_the_main_thread", OnMain);
    }

    /// <summary>The engine's own threads call C#: a callable given to the WorkerThreadPool.</summary>
    private async Task WorkerPool()
    {
        int workerThread = 0;
        long sum = 0;
        long task = WorkerThreadPool.AddTask(Callable.From(() =>
        {
            workerThread = System.Environment.CurrentManagedThreadId;
            long total = 0;
            for (int i = 1; i <= 1000; i++)
            {
                total += i;
            }
            sum = total;
        }));
        while (!WorkerThreadPool.IsTaskCompleted(task) && InTime)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Error waited = WorkerThreadPool.WaitForTaskCompletion(task);
        Check("worker_pool.task", waited == Error.Ok && sum == 500500L && workerThread != 0 && workerThread != _mainThread);

        int total2 = 0;
        int calls = 0;
        long group = WorkerThreadPool.AddGroupTask(Callable.From<int>(index =>
        {
            Interlocked.Add(ref total2, index);
            Interlocked.Increment(ref calls);
        }), 16);
        while (!WorkerThreadPool.IsGroupTaskCompleted(group) && InTime)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        WorkerThreadPool.WaitForGroupTaskCompletion(group);
        Check("worker_pool.group_task", calls == 16 && total2 == 120, calls + " " + total2);
        Check("worker_pool.await_continues_on_the_main_thread", OnMain);
    }
}
