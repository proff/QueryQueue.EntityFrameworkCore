using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Query.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace QueryQueue.EntityFrameworkCore
{
    /// <summary>
    /// Represents the options extension for the query queue.
    /// </summary>
    internal class QueryQueueOptionsExtension : IDbContextOptionsExtension
        {
            private ExtensionInfo? _info;

            /// <summary>
            /// Adds the services required for the query queue to the service collection.
            /// </summary>
            /// <param name="services">The service collection to add services to.</param>
            public void ApplyServices(IServiceCollection services)
            {
                /*services.TryAddScoped<QueryCompiler>();
                if (PreviousQueryCompiler != null)
                    services.TryAddScoped(PreviousQueryCompiler);*/
                services.TryAddScoped<QueryQueueTaskManager>();
            }

            /// <summary>
            /// Validates the options.
            /// </summary>
            /// <param name="options">The options to validate.</param>
            public void Validate(IDbContextOptions options)
            {
            }

            /// <summary>
            /// Gets the extension info.
            /// </summary>
            public DbContextOptionsExtensionInfo Info => _info ??= new ExtensionInfo(this);
        }
}