using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Threading;

namespace QueryQueue.EntityFrameworkCore
{
    /// <summary>
    /// Manages the queuing and execution of tasks for a <see cref="Microsoft.EntityFrameworkCore.DbContext"/>.
    /// </summary>
    public class QueryQueueTaskManager:IDisposable
    {
        private readonly AsyncQueue<Action> _syncQueue = new();
        private readonly AsyncQueue<Func<Task>> _asyncQueue = new();
        private readonly CancellationTokenSource _cts;

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryQueueTaskManager"/> class.
        /// </summary>
        public QueryQueueTaskManager()
        {
            _cts = new CancellationTokenSource();
#pragma warning disable VSTHRD110
            Task.Run(ProcessQueueAsync);
#pragma warning restore VSTHRD110
        }

        private async Task ProcessQueueAsync()
        {
            var syncTask = _syncQueue.DequeueAsync(_cts.Token);
            var asyncTask = _asyncQueue.DequeueAsync(_cts.Token);
            while (true)
            {
                if (_cts.IsCancellationRequested)
                {
                    break;
                }
                await Task.WhenAny(syncTask, asyncTask);
                if (syncTask.IsCompleted)
                {
#pragma warning disable VSTHRD103
                    syncTask.Result();
#pragma warning restore VSTHRD103
                    syncTask = _syncQueue.DequeueAsync(_cts.Token);
                    continue;
                }

                if (asyncTask.IsCompleted)
                {
#pragma warning disable VSTHRD103
                    await asyncTask.Result();
#pragma warning restore VSTHRD103
                    asyncTask = _asyncQueue.DequeueAsync(_cts.Token);
                }
            }
        }

        /// <summary>
        /// Enqueues a synchronous function and waits for its execution.
        /// </summary>
        /// <typeparam name="T">The type of the result.</typeparam>
        /// <param name="func">The function to execute.</param>
        /// <returns>The result of the function execution.</returns>
        public T EnqueueAndWait<T>(Func<T> func)
        {
            var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            _syncQueue.Enqueue(() =>
            {
                try
                {
                    tcs.SetResult(func());
                }
                catch (Exception e)
                {
                    tcs.SetException(e);
                }
            });
#pragma warning disable VSTHRD002
            return tcs.Task.Result;
#pragma warning restore VSTHRD002
        }

        /// <summary>
        /// Enqueues an asynchronous function and waits for its execution.
        /// </summary>
        /// <typeparam name="T">The type of the result.</typeparam>
        /// <param name="func">The asynchronous function to execute.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the function result.</returns>
        public async Task<T> EnqueueAndWaitAsync<T>(Func<Task<T>> func)
        {
            var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            _asyncQueue.Enqueue(async () =>
            {
                try
                {
                    tcs.SetResult(await func());
                }
                catch (Exception e)
                {
                    tcs.SetException(e);
                }
            });
#pragma warning disable VSTHRD002
            return await tcs.Task;
#pragma warning restore VSTHRD002
        }

        /// <summary>
        /// Disposes the task manager and cancels any pending operations.
        /// </summary>
        public void Dispose()
        {
            _syncQueue.Complete();
            _asyncQueue.Complete();
            _cts.Cancel();
        }
    }
}
