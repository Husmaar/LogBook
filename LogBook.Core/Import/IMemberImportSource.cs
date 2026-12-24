#nullable enable
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace LogBook.Core.Import
{
    /// <summary>
    /// One member system. Exactly one implementation is registered per installation (see ServiceCollectionExtensions).
    /// An adapter talks to its system and maps to <see cref="ImportedMember"/>; it never touches the database.
    /// </summary>
    public interface IMemberImportSource
    {
        /// <summary>Short name shown in the UI and written to Rowers.ExternalSource and the log, e.g. "Conventus".</summary>
        string Name { get; }

        ImportSourceCapabilities Capabilities { get; }

        /// <summary>Reads every member from the source. Throws <see cref="ImportSourceException"/> when the source cannot be read.</summary>
        Task<ImportBatch> FetchAsync(ImportRequest request, CancellationToken cancellationToken);
    }

    [Flags]
    public enum ImportSourceCapabilities
    {
        None = 0,

        /// <summary>The import page shows a file input and passes the stream in <see cref="ImportRequest"/>.</summary>
        NeedsUpload = 1,

        /// <summary>Group memberships are delivered, so permissions (Permissions) can be synchronised.</summary>
        ProvidesGroups = 2,

        /// <summary>Resigned/passive comes from the source; otherwise the status of existing members is left alone.</summary>
        ProvidesStatus = 4,
    }

    /// <summary>What the admin page hands to the source. The file is only set for <see cref="ImportSourceCapabilities.NeedsUpload"/> sources.</summary>
    public sealed record ImportRequest(Stream? UploadedFile = null, string? UploadedFileName = null)
    {
        public static readonly ImportRequest Empty = new();
    }

    /// <summary>The source could not be read (network, credentials, unexpected payload). The message is safe to show to an administrator.</summary>
    public class ImportSourceException : Exception
    {
        public ImportSourceException(string message) : base(message)
        {
        }

        public ImportSourceException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
