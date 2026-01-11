# QueryQueue.EntityFrameworkCore

[![NuGet](https://img.shields.io/nuget/v/QueryQueue.EntityFrameworkCore.svg)](https://www.nuget.org/packages/QueryQueue.EntityFrameworkCore/)

`QueryQueue.EntityFrameworkCore` is a library for Entity Framework Core that enables thread-safe concurrent execution of queries on a single `DbContext` instance by automatically queuing them.

## The Problem

By default, Entity Framework Core does not support multiple parallel operations being run on the same `DbContext` instance. If you attempt to execute multiple queries concurrently (e.g., using `Task.WhenAll`), you will encounter the following error:

> "A second operation was started on this context instance before a previous operation completed. This is usually caused by different threads using the same instance of DbContext."

## The Solution

`QueryQueue.EntityFrameworkCore` solves this problem by introducing a query compiler that serializes access to the database. Instead of failing when multiple queries are started simultaneously, it places them in a queue and executes them one by one.

## Key Features

- **Parallelism-Friendly**: Safely use `Task.WhenAll` or multiple `await` calls on the same context without manual synchronization.
- **Easy Integration**: Minimal configuration required via a single extension method.
- **Transparent**: Works under the hood by extending the EF Core query compilation pipeline.
- **Supports Async & Sync**: Handles both asynchronous and synchronous query executions.

## Installation

You can install the package via NuGet:

```bash
dotnet add package QueryQueue.EntityFrameworkCore
```

## Usage

### 1. Enable Query Queue

To enable the query queue, call `UseQueryQueue()` when configuring your `DbContextOptions`.

```csharp
protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
{
    optionsBuilder
        .UseSqlServer("your_connection_string")
        .UseQueryQueue(); // Enable Query Queue
}
```

Or when registering the context in Dependency Injection:

```csharp
services.AddDbContext<MyDbContext>(options =>
    options.UseSqlServer(connectionString)
           .UseQueryQueue());
```

### 2. Run Parallel Queries

Now you can safely execute multiple queries in parallel:

```csharp
var tasks = new List<Task<AddressType[]>>();

for (var i = 0; i < 10; i++)
{
    // These queries will be queued and executed sequentially under the hood
    tasks.Add(context.AddressTypes.ToArrayAsync());
}

await Task.WhenAll(tasks);
```

### 3. Queue Custom Actions

You can also manually queue any action to be executed on the `DbContext` thread-safely:

```csharp
await context.QueryQueueEnqueueAndWaitAsync(async () => {
    // Your custom logic using context
    context.SomeEntities.Add(newEntity);
    await context.SaveChangesAsync();
    return true;
});
```

## How It Works

1. **`QueryQueueCompiler`**: Replaces the default `IQueryCompiler`. It wraps query execution logic and redirects it through the task manager.
2. **`QueryQueueTaskManager`**: Maintains an internal `AsyncQueue` to serialize execution. It ensures that only one query is processed at a time for a given context instance.
3. **AsyncLocal Tracking**: Uses `AsyncLocal` to prevent deadlocks when a query execution triggers another query (e.g., during lazy loading or within a custom execution strategy).

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.
