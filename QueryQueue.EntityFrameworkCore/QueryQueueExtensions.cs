using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Query.Internal;
using PipelineExtensions.EntityFrameworkCore;

namespace QueryQueue.EntityFrameworkCore
{
    /// <summary>
    /// Provides extension methods to enable the query queue for Entity Framework Core.
    /// </summary>
    public static partial class QueryQueueExtensions
    {
        /// <summary>
        /// Enables the query queue for the specified <see cref="DbContextOptionsBuilder"/>.
        /// </summary>
        /// <param name="optionsBuilder">The options builder to configure.</param>
        /// <returns>The same builder instance so that multiple calls can be chained.</returns>
        public static DbContextOptionsBuilder UseQueryQueue(this DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.AddQueryCompiler<QueryQueueCompiler>();
            var extension = optionsBuilder.Options.FindExtension<QueryQueueOptionsExtension>() ??
                            new QueryQueueOptionsExtension();
            Type? type = null;
            ((IDbContextOptionsBuilderInfrastructure) optionsBuilder).AddOrUpdateExtension(extension);
            return optionsBuilder;
        }
    }
}