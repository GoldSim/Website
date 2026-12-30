/*==============================================================================================================================
| Author        Ignia, LLC
| Client        GoldSim
| Project       Website
\=============================================================================================================================*/
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Threading.RateLimiting;
using GoldSim.Web.Areas.Search.Models;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.WebUtilities;

namespace GoldSim.Web.Areas.Search.Services {

  /*============================================================================================================================
  | CLASS: BRAVE SEARCH SERVICE
  \---------------------------------------------------------------------------------------------------------------------------*/
  /// <summary>
  ///   Default implementation of <see cref="ISearchService"/>, which searches GoldSim's sites using the Brave Search API's
  ///   web search endpoint.
  /// </summary>
  /// <remarks>
  ///   <para>
  ///     Results are limited to GoldSim's sites, or to the pages under a search path on GoldSim's main site, using an inline
  ///     Goggle. Brave silently ignores Goggles on plans that don't support them, so results are also checked against the same
  ///     scope. If most results are out of scope, the Goggle is assumed to have been ignored, and the search is reported as
  ///     unavailable; otherwise, any stray results are dropped.
  ///   </para>
  ///   <para>
  ///     If an API key isn't configured, that's reported as unavailable, without attempting the call. Every other problem, such
  ///     as an unreachable host, a timeout, or an unsuccessful response, is also reported via the returned <see cref=
  ///     "SearchResults"/>, per the interface's contract. Results aren't cached, as Brave's terms only permit transient
  ///     use.
  ///   </para>
  /// </remarks>
  internal sealed partial class BraveSearchService : ISearchService {

    /*==========================================================================================================================
    | CONSTANTS
    \-------------------------------------------------------------------------------------------------------------------------*/

    /// <summary>
    ///   Gets the address of the Brave Search API's web search endpoint.
    /// </summary>
    private const string        _requestUri                     = "https://api.search.brave.com/res/v1/web/search";

    /// <summary>
    ///   Gets the number of results requested for each page.
    /// </summary>
    private const int           _resultsPerPage                 = 10;

    /// <summary>
    ///   Gets the highest page that can be requested, as Brave rejects an <c>offset</c> greater than <c>9</c>.
    /// </summary>
    private const int           _maximumPage                    = 10;

    /// <summary>
    ///   Gets the longest search query, in characters, that Brave accepts.
    /// </summary>
    private const int           _maximumQueryLength             = 400;

    /// <summary>
    ///   Gets the most words in the search query that Brave accepts.
    /// </summary>
    private const int           _maximumQueryWords              = 50;

    /// <summary>
    ///   Gets the host of GoldSim's main site, which a search path is applied to.
    /// </summary>
    private const string        _primaryHost                    = "www.goldsim.com";

    /*==========================================================================================================================
    | STATIC VARIABLES
    \-------------------------------------------------------------------------------------------------------------------------*/

    /// <summary>
    ///   Gets the hosts of GoldSim's sites that results are limited to.
    /// </summary>
    private static readonly     string[]                        _hosts                          = [
      "www.goldsim.com",
      "support.goldsim.com",
      "blog.goldsim.com",
      "help.goldsim.com",
      "player.help.goldsim.com",
      "tutorial.goldsim.com"
    ];

    /// <summary>
    ///   Gets the Goggle used to limit results to GoldSim's sites.
    /// </summary>
    private static readonly     string                          _siteGoggle                     = string.Join(
      '\n',
      _hosts.Select(host => $"$boost,site={host}").Prepend("$discard")
    );

    /// <summary>
    ///   Limits the number of searches made across the application, so that the application alone can't exceed the free plan's
    ///   monthly quota of 1,000 searches.
    /// </summary>
    /// <remarks>
    ///   <para>
    ///     In practice, we don't expect close to 1,000 legitimate searches per month. As such, this is intended to prevent
    ///     abuse by runaway bot traffic.
    ///   </para>
    ///   <para>
    ///     This is a backstop, not a precise quota. The window begins when the application starts, and is reset whenever the
    ///     application restarts. It's static, so that it's shared across instances without making the service disposable.
    ///   </para>
    /// </remarks>
    private static readonly     FixedWindowRateLimiter          _rateLimiter                    = new(
      new() {
        PermitLimit             = 32,
        Window                  = TimeSpan.FromDays(1),
        QueueLimit              = 0,
        AutoReplenishment       = true
      }
    );

    /*==========================================================================================================================
    | PRIVATE VARIABLES
    \-------------------------------------------------------------------------------------------------------------------------*/
    private readonly            string                          _apiKey;
    private readonly            HttpClient                      _httpClient;
    private readonly            ILogger<BraveSearchService>     _logger;

    /*==========================================================================================================================
    | CONSTRUCTOR
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Establishes a new instance of a <see cref="BraveSearchService"/>.
    /// </summary>
    /// <param name="httpClient">The <see cref="HttpClient"/> used to call the Brave Search API.</param>
    /// <param name="configuration">The <see cref="IConfiguration"/> that the Brave Search API key is read from.</param>
    /// <param name="logger">The <see cref="ILogger{TCategoryName}"/> used to report problems with searches.</param>
    public BraveSearchService(
      HttpClient httpClient,
      IConfiguration configuration,
      ILogger<BraveSearchService> logger
    ) {

      // Validate parameters
      Contract.Requires(httpClient, nameof(httpClient));
      Contract.Requires(configuration, nameof(configuration));
      Contract.Requires(logger, nameof(logger));

      // Set local values
      _apiKey                   = configuration.GetValue<string>("BraveSearch:ApiKey")?.Trim();
      _httpClient               = httpClient;
      _logger                   = logger;

    }

    /*==========================================================================================================================
    | METHOD: SEARCH (ASYNC)
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <inheritdoc/>
    public async Task<SearchResults> SearchAsync(
      string query,
      int page,
      string searchPath,
      bool isSpellcheckEnabled,
      CancellationToken cancellationToken
    ) {

      /*------------------------------------------------------------------------------------------------------------------------
      | VALIDATE INPUT
      \-----------------------------------------------------------------------------------------------------------------------*/

      // Normalize search text
      var words                 = query?.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries)?? [];
      var normalizedQuery       = string.Join(' ', words);

      // Keep page within the range Brave accepts
      page                      = Math.Clamp(page, 1, _maximumPage);

      // Skip search if no search text is provided
      if (words.Length is 0) {
        return CreateResults(SearchStatus.EmptyQuery, normalizedQuery, page);
      }

      // Skip search if Brave would reject the search text
      if (normalizedQuery.Length > _maximumQueryLength || words.Length > _maximumQueryWords) {
        return CreateResults(SearchStatus.NoResults, normalizedQuery, page);
      }

      // Skip search if no API key is configured
      if (string.IsNullOrEmpty(_apiKey)) {
        LogMissingApiKey(_logger);
        return CreateResults(SearchStatus.Unavailable, normalizedQuery, page);
      }

      // Skip search if the daily limit has been reached
      using var lease           = _rateLimiter.AttemptAcquire();
      if (!lease.IsAcquired) {
        LogRateLimited(_logger);
        return CreateResults(SearchStatus.Unavailable, normalizedQuery, page);
      }

      /*------------------------------------------------------------------------------------------------------------------------
      | QUERY BRAVE
      \-----------------------------------------------------------------------------------------------------------------------*/

      // Attempt search, reporting any problem via the result rather than throwing
      try {

        // Construct request
        var goggle              = searchPath is null? _siteGoggle : $"$discard\n|https://{_primaryHost}{searchPath}$boost";
        var requestUri          = QueryHelpers.AddQueryString(
          _requestUri,
          new Dictionary<string, string> {
            ["q"]               = normalizedQuery,
            ["count"]           = _resultsPerPage.ToString(CultureInfo.InvariantCulture),
            ["offset"]          = (page - 1).ToString(CultureInfo.InvariantCulture),
            ["spellcheck"]      = isSpellcheckEnabled? "1" : "0",
            ["goggles"]         = goggle,
            ["result_filter"]   = "web"
          }
        );
        using var request       = new HttpRequestMessage(HttpMethod.Get, requestUri);

        // Assign headers
        request.Headers.Add("X-Subscription-Token", _apiKey);
        request.Headers.Accept.Add(new("application/json"));

        // Send request
        using var response      = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(true);

        // Report no results if Brave rejects the search text
        if (response.StatusCode is HttpStatusCode.UnprocessableEntity) {
          return CreateResults(SearchStatus.NoResults, normalizedQuery, page);
        }

        // Report unavailable for any other unsuccessful response
        if (!response.IsSuccessStatusCode) {
          LogUnsuccessfulResponse(_logger, (int)response.StatusCode);
          return CreateResults(SearchStatus.Unavailable, normalizedQuery, page);
        }

        // Parse response
        using var stream        = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(true);
        using var document      = await JsonDocument.ParseAsync(stream, default, cancellationToken).ConfigureAwait(true);

        return ReadResults(document.RootElement, normalizedQuery, page, searchPath);

      }

      /*------------------------------------------------------------------------------------------------------------------------
      | HANDLE EXCEPTIONS
      \-----------------------------------------------------------------------------------------------------------------------*/

      // Handle cancellation of the request, which isn't a problem to report
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
        return CreateResults(SearchStatus.Unavailable, normalizedQuery, page);
      }

      // Handle any other expected exceptions, including timeouts and an API key that isn't a valid header value
      catch (Exception exception) when (
        exception is HttpRequestException or JsonException or OperationCanceledException or FormatException
      ) {
        LogRequestFailed(_logger, exception);
        return CreateResults(SearchStatus.Unavailable, normalizedQuery, page);
      }

    }

    /*==========================================================================================================================
    | METHOD: READ RESULTS (PRIVATE)
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Reads a <see cref="SearchResults"/> from the JSON response returned by the Brave Search API.
    /// </summary>
    /// <param name="root">The root JSON element of the response.</param>
    /// <param name="query">The normalized search text.</param>
    /// <param name="page">The page of results, starting at <c>1</c>.</param>
    /// <param name="searchPath">The path that results are limited to, or <c>null</c> if they aren't limited by path.</param>
    /// <returns>A <see cref="SearchResults"/> with the results returned by Brave.</returns>
    private SearchResults ReadResults(JsonElement root, string query, int page, string searchPath) {

      /*------------------------------------------------------------------------------------------------------------------------
      | PARSE RESULTS
      \-----------------------------------------------------------------------------------------------------------------------*/

      // Read query details
      var alteredQuery          = (string)null;
      var hasMoreResults        = false;
      if (root.TryGetProperty("query", out var queryElement) && queryElement.ValueKind is JsonValueKind.Object) {
        alteredQuery            = GetString(queryElement, "altered");
        hasMoreResults          = queryElement.TryGetProperty("more_results_available", out var more) &&
                                  more.ValueKind is JsonValueKind.True;
      }

      // Ignore an altered query that matches the original
      if (string.Equals(alteredQuery, query, StringComparison.OrdinalIgnoreCase)) {
        alteredQuery            = null;
      }

      // Setup return object
      var results               = CreateResults(SearchStatus.NoResults, query, page) with {
        AlteredQuery            = alteredQuery,
        HasMoreResults          = hasMoreResults && page < _maximumPage
      };

      /*------------------------------------------------------------------------------------------------------------------------
      | VALIDATE RESULTS
      \-----------------------------------------------------------------------------------------------------------------------*/

      // Report no results if the response doesn't include any
      if (
        !root.TryGetProperty("web", out var web) ||
        web.ValueKind is not JsonValueKind.Object ||
        !web.TryGetProperty("results", out var webResults) ||
        webResults.ValueKind is not JsonValueKind.Array
      ) {
        return results;
      }

      /*------------------------------------------------------------------------------------------------------------------------
      | POPULATE RESULTS
      \-----------------------------------------------------------------------------------------------------------------------*/

      // Map each result with a valid address within the search's scope, skipping duplicates
      var matches               = new List<SearchResult>();
      var urls                  = new HashSet<string>(StringComparer.Ordinal);
      var total                 = 0;
      var outOfScope            = 0;
      foreach (var result in webResults.EnumerateArray()) {
        total++;
        if (!TryGetUrl(result, out var url) || !IsInScope(url, searchPath)) {
          outOfScope++;
          continue;
        }
        if (!urls.Add(url.AbsoluteUri)) {
          continue;
        }
        matches.Add(CreateResult(result, url));
      }

      /*------------------------------------------------------------------------------------------------------------------------
      | VALIDATE SCOPE
      \-----------------------------------------------------------------------------------------------------------------------*/

      // Report unavailable if most results are out of scope, as the Goggle was likely ignored; at least two must be out of
      // scope, so that a search whose only result is a stray reports no results, not unavailable
      if (outOfScope > 1 && outOfScope * 2 > total) {
        LogGoggleIgnored(_logger, outOfScope, total, searchPath);
        return results with {
          Status                = SearchStatus.Unavailable,
          HasMoreResults        = false
        };
      }

      /*------------------------------------------------------------------------------------------------------------------------
      | RETURN RESULTS
      \-----------------------------------------------------------------------------------------------------------------------*/
      return results with {
        Status                  = matches.Count > 0? SearchStatus.Success : SearchStatus.NoResults,
        Results                 = matches
      };

    }

    /*==========================================================================================================================
    | METHOD: CREATE RESULTS (PRIVATE)
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Creates a <see cref="SearchResults"/> with the <paramref name="status"/>, and no results.
    /// </summary>
    /// <param name="status">The outcome of the search.</param>
    /// <param name="query">The normalized search text.</param>
    /// <param name="page">The page of results, starting at <c>1</c>.</param>
    /// <returns>A <see cref="SearchResults"/> with the <paramref name="status"/>, and no results.</returns>
    private static SearchResults CreateResults(SearchStatus status, string query, int page) => new() {
      Status                    = status,
      Query                     = query,
      Page                      = page
    };

    /*==========================================================================================================================
    | METHOD: CREATE RESULT (PRIVATE)
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Creates a <see cref="SearchResult"/> from a single search result returned by the Brave Search API.
    /// </summary>
    /// <remarks>
    ///   Brave's title and description are passed through as HTML, so that its <c>strong</c> highlighting is kept. Brave
    ///   already escapes the page's own text.
    /// </remarks>
    /// <param name="result">The JSON element of a single search result.</param>
    /// <param name="url">The parsed address of the search result.</param>
    /// <returns>A <see cref="SearchResult"/> for the search result.</returns>
    private static SearchResult CreateResult(JsonElement result, Uri url) => new() {
      Title                     = GetString(result, "title") is { } title?
                                  new HtmlString(title) :
                                  new HtmlString(WebUtility.HtmlEncode(url.AbsoluteUri)),
      Excerpt                   = new HtmlString(GetString(result, "description")?? ""),
      Url                       = url,
      DisplayAddress            = $"{url.Host}{url.AbsolutePath}"
    };

    /*==========================================================================================================================
    | METHOD: TRY GET URL (PRIVATE)
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Attempts to read the address of a search result.
    /// </summary>
    /// <param name="result">The JSON element of a single search result.</param>
    /// <param name="url">The address of the search result, if it's valid.</param>
    /// <returns><c>true</c> if the search result has a valid <c>http</c> or <c>https</c> address.</returns>
    private static bool TryGetUrl(JsonElement result, out Uri url) =>
      Uri.TryCreate(GetString(result, "url"), UriKind.Absolute, out url) &&
      (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp);

    /*==========================================================================================================================
    | METHOD: IS IN SCOPE (PRIVATE)
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Determines whether the address of a search result is within the scope of the search.
    /// </summary>
    /// <remarks>
    ///   A Goggle's <c>site</c> rule may also match subdomains of each host, so each host should be checked exactly to
    ///   eliminate these occasional strays. The search path is anchored in the Goggle, but is also checked, so that an ignored
    ///   Goggle is still detected when searching under a path.
    /// </remarks>
    /// <param name="url">The address of the search result.</param>
    /// <param name="searchPath">The path that results are limited to, or <c>null</c> if they aren't limited by path.</param>
    /// <returns><c>true</c> if the address is on one of GoldSim's sites, and under the search path, if any.</returns>
    private static bool IsInScope(Uri url, string searchPath) {

      // Check search path, which only applies to GoldSim's main site
      if (searchPath is not null) {
        return
          url.Host.Equals(_primaryHost, StringComparison.OrdinalIgnoreCase) &&
          url.AbsolutePath.StartsWith(searchPath, StringComparison.OrdinalIgnoreCase);
      }

      // Check site
      return _hosts.Contains(url.Host, StringComparer.OrdinalIgnoreCase);

    }

    /*==========================================================================================================================
    | METHOD: GET STRING (PRIVATE)
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Gets the value of a string property from a JSON object, if it exists.
    /// </summary>
    /// <param name="element">The JSON object to read the property from.</param>
    /// <param name="propertyName">The name of the property to read.</param>
    /// <returns>The value of the property, or <c>null</c> if it doesn't exist or isn't a string.</returns>
    private static string GetString(JsonElement element, string propertyName) =>
      element.ValueKind is JsonValueKind.Object &&
      element.TryGetProperty(propertyName, out var property) &&
      property.ValueKind is JsonValueKind.String? property.GetString() : null;

    /*==========================================================================================================================
    | LOG MESSAGES
    \-------------------------------------------------------------------------------------------------------------------------*/
    [LoggerMessage(Level = LogLevel.Warning, Message = "Brave search skipped, as no API key is configured.")]
    private static partial void LogMissingApiKey(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Brave search skipped, as the daily search limit was reached.")]
    private static partial void LogRateLimited(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Brave search returned an unsuccessful status code of {StatusCode}.")]
    private static partial void LogUnsuccessfulResponse(ILogger logger, int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Brave search failed.")]
    private static partial void LogRequestFailed(ILogger logger, Exception exception);

    [LoggerMessage(
      Level                     = LogLevel.Warning,
      Message                   = "Brave search returned {OutOfScope} of {Total} results out of scope for {SearchPath}; the " +
                                  "Goggle may have been ignored."
    )]
    private static partial void LogGoggleIgnored(ILogger logger, int outOfScope, int total, string searchPath);

  } // Class
} // Namespace