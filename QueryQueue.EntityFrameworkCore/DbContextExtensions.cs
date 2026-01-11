using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Query.Internal;

namespace QueryQueue.EntityFrameworkCore
{
    /// <summary>
    /// Provides extension methods for <see cref="DbContext"/> to interact with the query queue.
    /// </summary>
    public static class DbContextExtensions
    {
        /// <summary>
        /// Enqueues a synchronous function to be executed thread-safely on the <see cref="DbContext"/>.
        /// </summary>
        /// <typeparam name="T">The type of the result returned by the function.</typeparam>
        /// <param name="dbContext">The database context instance.</param>
        /// <param name="func">The function to execute.</param>
        /// <returns>The result of the function execution.</returns>
        public static T QueryQueueEnqueueAndWait<T>(this DbContext dbContext, Func<T> func)
        {
            var taskManager = dbContext.GetService<QueryQueueTaskManager>();
            return taskManager.EnqueueAndWait(func);
        }

        /// <summary>
        /// Enqueues an asynchronous function to be executed thread-safely on the <see cref="DbContext"/>.
        /// </summary>
        /// <typeparam name="T">The type of the result returned by the task.</typeparam>
        /// <param name="dbContext">The database context instance.</param>
        /// <param name="func">The asynchronous function to execute.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the function result.</returns>
        public static Task<T> QueryQueueEnqueueAndWaitAsync<T>(this DbContext dbContext, Func<Task<T>> func)
        {
            var taskManager = dbContext.GetService<QueryQueueTaskManager>();
            return taskManager.EnqueueAndWaitAsync(func);
        }
    }
}
