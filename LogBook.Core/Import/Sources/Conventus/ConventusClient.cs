#nullable enable
using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LogBook.Core.Import.Sources.Conventus
{
    /// <summary>
    /// Typed HttpClient for the Conventus address book API
    /// (https://www.conventus.dk/vejledninger/#dokument/12877). One GET returns every member as XML:
    /// &lt;conventus&gt;&lt;medlemmer&gt;&lt;medlem&gt;&lt;id/&gt;&lt;navn/&gt;&lt;email/&gt;&lt;birth/&gt;&lt;slettet/&gt;&lt;relationer&gt;...&lt;/medlem&gt;...
    /// The API key is only ever part of the request; it is never logged or put in an exception.
    /// </summary>
    public sealed class ConventusClient
    {
        private const string MembersPath = "adressebog/get_medlemmer.php";
        private const int Attempts = 3;

        private readonly HttpClient _http;
        private readonly ConventusOptions _options;
        private readonly ILogger<ConventusClient> _logger;

        public ConventusClient(HttpClient http, IOptions<ConventusOptions> options, ILogger<ConventusClient> logger)
        {
            _http = http;
            _options = options.Value;
            _logger = logger;
        }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.Forening) && !string.IsNullOrWhiteSpace(_options.Key);

        /// <summary>Fetches all members with their active group relations.</summary>
        public async Task<XDocument> GetMembersAsync(CancellationToken cancellationToken)
        {
            if (!IsConfigured)
                throw new ImportSourceException("Conventus is not configured: Import:Conventus:Forening and Import:Conventus:Key must be set.");

            var url = new StringBuilder(MembersPath)
                .Append("?forening=").Append(Uri.EscapeDataString(_options.Forening!.Trim()))
                .Append("&key=").Append(Uri.EscapeDataString(_options.Key!.Trim()))
                .Append("&relationer=true&relationer_aktiv=true");
            if (!string.IsNullOrWhiteSpace(_options.Types))
                url.Append("&type=").Append(Uri.EscapeDataString(_options.Types.Replace(" ", string.Empty)));

            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    using var response = await _http.GetAsync(url.ToString(), HttpCompletionOption.ResponseHeadersRead, cancellationToken);

                    if ((int)response.StatusCode >= 500 && attempt < Attempts)
                    {
                        _logger.LogWarning("Conventus answered HTTP {Status}; retrying ({Attempt}/{Attempts})", (int)response.StatusCode, attempt, Attempts);
                        await Task.Delay(TimeSpan.FromSeconds(2 * attempt), cancellationToken);
                        continue;
                    }

                    if (!response.IsSuccessStatusCode)
                        throw new ImportSourceException($"Conventus answered HTTP {(int)response.StatusCode} {response.ReasonPhrase}.");

                    using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                    try
                    {
                        return await XDocument.LoadAsync(stream, LoadOptions.None, cancellationToken);
                    }
                    catch (XmlException ex)
                    {
                        throw new ImportSourceException("Conventus did not return valid XML: " + ex.Message, ex);
                    }
                }
                catch (HttpRequestException ex) when (attempt < Attempts)
                {
                    _logger.LogWarning(ex, "Request to Conventus failed; retrying ({Attempt}/{Attempts})", attempt, Attempts);
                    await Task.Delay(TimeSpan.FromSeconds(2 * attempt), cancellationToken);
                }
                catch (HttpRequestException ex)
                {
                    throw new ImportSourceException("Could not reach Conventus: " + ex.Message, ex);
                }
                catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
                {
                    throw new ImportSourceException($"The request to Conventus timed out after {_options.TimeoutSeconds} seconds.", ex);
                }
            }
        }
    }
}
