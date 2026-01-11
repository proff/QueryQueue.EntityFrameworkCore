using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Query;
using PipelineExtensions.EntityFrameworkCore;

namespace QueryQueue.EntityFrameworkCore
{
    /// <summary>
    /// Represents a query compiler that serializes query execution through a task manager.
    /// This ensures that only one query is executed at a time on the underlying <see cref="Microsoft.EntityFrameworkCore.DbContext"/>.
    /// </summary>
    public class QueryQueueCompiler : IPipelineQueryCompiler
    {
        private readonly QueryQueueTaskManager _taskManager;
        private StackTrace? _stack;
        private AsyncLocal<StackTrace> _asyncLocalStack = new AsyncLocal<StackTrace>();

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryQueueCompiler"/> class.
        /// </summary>
        /// <param name="taskManager">The task manager used to queue and execute queries.</param>
        public QueryQueueCompiler(QueryQueueTaskManager taskManager)
        {
            _taskManager = taskManager;
        }

        /// <summary>
        /// Executes the given query expression.
        /// </summary>
        /// <typeparam name="T">The type of the query result.</typeparam>
        /// <param name="query">The query expression to execute.</param>
        /// <param name="next">The delegate to the next compiler in the pipeline.</param>
        /// <returns>The result of the query execution.</returns>
        public T Execute<T>(Expression query, Func<Expression, T> next)
        {
            if (_asyncLocalStack.Value != null)
            {
                return next(query);
            }
            return _taskManager.EnqueueAndWait(() =>
            {
                try
                {
                    _stack = new StackTrace();
                    _asyncLocalStack.Value = _stack;
                    var result = next(query);
                    return result;
                }
                finally
                {
                    _stack = null;
                    _asyncLocalStack.Value = _stack;
                }
            });
        }

        /// <summary>
        /// Creates a compiled query for the given expression.
        /// </summary>
        /// <typeparam name="T">The type of the query result.</typeparam>
        /// <param name="query">The query expression to compile.</param>
        /// <param name="next">The delegate to the next compiler in the pipeline.</param>
        /// <returns>A delegate that represents the compiled query.</returns>
        /// <exception cref="NotImplementedException">Thrown because compiled queries are not yet supported.</exception>
        public Func<QueryContext, T> CreateCompiledQuery<T>(Expression query, Func<Expression, Func<QueryContext, T>> next)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Executes the given query expression and returns an enumerable result.
        /// </summary>
        /// <typeparam name="T">The type of the elements in the result.</typeparam>
        /// <param name="query">The query expression to execute.</param>
        /// <param name="next">The delegate to the next compiler in the pipeline.</param>
        /// <returns>The enumerable result of the query execution.</returns>
        public IEnumerable<T> ExecuteEnumerable<T>(Expression query, Func<Expression, IEnumerable<T>> next)
        {
            if (_asyncLocalStack.Value != null)
            {
                return next(query).ToArray();
            }
            return _taskManager.EnqueueAndWait(() =>
            {
                try
                {
                    _stack = new StackTrace();
                    _asyncLocalStack.Value = _stack;
                    var result = next(query).ToArray();
                    return result;
                }
                finally
                {
                    _stack = null;
                    _asyncLocalStack.Value = _stack;
                }
            });
        }

        /// <summary>
        /// Asynchronously executes the given query expression.
        /// </summary>
        /// <typeparam name="T">The type of the query result.</typeparam>
        /// <param name="query">The query expression to execute.</param>
        /// <param name="cancellationToken">A token to observe while waiting for the task to complete.</param>
        /// <param name="next">The delegate to the next compiler in the pipeline.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the query result.</returns>
        public async Task<T> ExecuteAsyncTask<T>(Expression query, CancellationToken cancellationToken, Func<Expression, CancellationToken, Task<T>> next)
        {
            if (_asyncLocalStack.Value != null)
            {
                return await next(query, cancellationToken);
            }
            return await _taskManager.EnqueueAndWaitAsync(async () =>
            {
                try
                {
                    _stack = new StackTrace();
                    _asyncLocalStack.Value = _stack;
                    var result = await next(query, cancellationToken);
                    return result;
                }
                finally
                {
                    _stack = null;
                    _asyncLocalStack.Value = _stack;
                }
            });
        }

        /// <summary>
        /// Asynchronously executes the given query expression and returns an async enumerable result.
        /// </summary>
        /// <typeparam name="T">The type of the elements in the result.</typeparam>
        /// <param name="query">The query expression to execute.</param>
        /// <param name="cancellationToken">A token to observe while waiting for the task to complete.</param>
        /// <param name="next">The delegate to the next compiler in the pipeline.</param>
        /// <returns>An async enumerable result of the query execution.</returns>
        public async IAsyncEnumerable<T> ExecuteAsyncEnumerable<T>(Expression query, CancellationToken cancellationToken, Func<Expression, CancellationToken, IAsyncEnumerable<T>> next)
        {
            List<T>? result;
            if (_asyncLocalStack.Value != null)
            {
                result = new List<T>();
                await foreach (var item in next(query, cancellationToken))
                {
                    result.Add(item);
                }
            }
            else
            {
                result = await _taskManager.EnqueueAndWaitAsync(async () =>
                {
                    try
                    {
                        _stack = new StackTrace();
                        _asyncLocalStack.Value = _stack;
                        var result = new List<T>();
                        await foreach (var item in next(query, cancellationToken))
                        {
                            result.Add(item);
                        }

                        return result;
                    }
                    finally
                    {
                        _stack = null;
                        _asyncLocalStack.Value = _stack;
                    }
                });
            }

            foreach (var item in result) yield return item;
        }

        /// <summary>
        /// Creates a compiled query for the given expression that returns an enumerable result.
        /// </summary>
        /// <typeparam name="T">The type of the elements in the result.</typeparam>
        /// <param name="query">The query expression to compile.</param>
        /// <param name="next">The delegate to the next compiler in the pipeline.</param>
        /// <returns>A delegate that represents the compiled query.</returns>
        /// <exception cref="NotImplementedException">Thrown because compiled queries are not yet supported.</exception>
        public Func<QueryContext, IEnumerable<T>> CreateCompiledQueryEnumerable<T>(Expression query, Func<Expression, Func<QueryContext, IEnumerable<T>>> next)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Creates a compiled query for the given expression that returns a task result.
        /// </summary>
        /// <typeparam name="T">The type of the query result.</typeparam>
        /// <param name="query">The query expression to compile.</param>
        /// <param name="next">The delegate to the next compiler in the pipeline.</param>
        /// <returns>A delegate that represents the compiled query.</returns>
        /// <exception cref="NotImplementedException">Thrown because compiled queries are not yet supported.</exception>
        public Func<QueryContext, Task<T>> CreateCompiledAsyncQueryTask<T>(Expression query, Func<Expression, Func<QueryContext, Task<T>>> next)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Creates a compiled query for the given expression that returns an async enumerable result.
        /// </summary>
        /// <typeparam name="T">The type of the elements in the result.</typeparam>
        /// <param name="query">The query expression to compile.</param>
        /// <param name="next">The delegate to the next compiler in the pipeline.</param>
        /// <returns>A delegate that represents the compiled query.</returns>
        /// <exception cref="NotImplementedException">Thrown because compiled queries are not yet supported.</exception>
        public Func<QueryContext, IAsyncEnumerable<T>> CreateCompiledAsyncQueryEnumerable<T>(Expression query, Func<Expression, Func<QueryContext, IAsyncEnumerable<T>>> next)
        {
            throw new NotImplementedException();
        }
    }
}