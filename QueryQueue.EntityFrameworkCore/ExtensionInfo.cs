using System.Collections.Generic;
using System.Globalization;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace QueryQueue.EntityFrameworkCore
{
    internal class ExtensionInfo : DbContextOptionsExtensionInfo
    {
        public ExtensionInfo(QueryQueueOptionsExtension extension) : base(extension)
        {
        }

        private new QueryQueueOptionsExtension Extension => (QueryQueueOptionsExtension) base.Extension;

        public override bool IsDatabaseProvider => false;
        public override string LogFragment => string.Empty;
#if NET6_0_OR_GREATER
        public override int GetServiceProviderHashCode()
        {
            return 0;
        }

        public override bool ShouldUseSameServiceProvider(DbContextOptionsExtensionInfo other)
        {
            return true;
        }
#else
        public override long GetServiceProviderHashCode()
        {
            return 0L;
        }
#endif

        public override void PopulateDebugInfo(IDictionary<string, string> debugInfo)
        {
        }
    }
}