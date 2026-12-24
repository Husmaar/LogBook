#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using LogBook.Core.Import;

namespace LogBook.Tests.Import.TestSupport
{
    /// <summary>A source that returns whatever the test puts in <see cref="Members"/>.</summary>
    public sealed class StubMemberImportSource : IMemberImportSource
    {
        public const string SourceName = "Stub";

        public string Name { get; set; } = SourceName;

        public ImportSourceCapabilities Capabilities { get; set; } =
            ImportSourceCapabilities.ProvidesGroups | ImportSourceCapabilities.ProvidesStatus;

        public List<ImportedMember> Members { get; } = new();

        public List<ImportWarning> Warnings { get; } = new();

        public int Fetches { get; private set; }

        public Task<ImportBatch> FetchAsync(ImportRequest request, CancellationToken cancellationToken)
        {
            Fetches++;
            return Task.FromResult(new ImportBatch(Name, DateTime.Now, Members.ToList(), Warnings.ToList()));
        }
    }
}
