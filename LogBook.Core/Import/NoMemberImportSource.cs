#nullable enable
using System.Threading;
using System.Threading.Tasks;

namespace LogBook.Core.Import
{
    /// <summary>Registered when no member system is configured, so the site runs and the import page can explain what to set.</summary>
    public sealed class NoMemberImportSource : IMemberImportSource
    {
        public const string SourceName = "None";

        public string Name => SourceName;

        public ImportSourceCapabilities Capabilities => ImportSourceCapabilities.None;

        public Task<ImportBatch> FetchAsync(ImportRequest request, CancellationToken cancellationToken) =>
            throw new ImportSourceException("No member system is configured. Set Import:Source in appsettings.json.");
    }
}
