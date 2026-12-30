/*==============================================================================================================================
| Author        Ignia, LLC
| Client        GoldSim
| Project       Website
\=============================================================================================================================*/
using System.Globalization;
using GoldSim.Web.Areas.Search.Models;
using GoldSim.Web.Areas.Search.Services;

namespace GoldSim.Web.Areas.Search.Components {

  /*============================================================================================================================
  | CLASS: SEARCH RESULTS VIEW COMPONENT
  \---------------------------------------------------------------------------------------------------------------------------*/
  /// <summary>
  ///   Defines a <see cref="ViewComponent"/> which renders search results within the page of a <c>Search</c> topic.
  /// </summary>
  /// <remarks>
  ///   The <c>Search</c> topic's page is served by either the <c>TopicController</c> or the <c>CoursesController</c>, so a
  ///   view component allows both to render results without requiring a new route.
  /// </remarks>
  public sealed class SearchResultsViewComponent : ViewComponent {

    /*==========================================================================================================================
    | CONSTANTS
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Gets the full path of the view, as the component is invoked from views outside the <c>Search</c> area.
    /// </summary>
    private const string        _viewPath                       =
      "~/Areas/Search/Views/Shared/Components/SearchResults/Default.cshtml";

    /*==========================================================================================================================
    | DEPENDENCIES
    \-------------------------------------------------------------------------------------------------------------------------*/
    private readonly            ISearchService                  _searchService;

    /*==========================================================================================================================
    | CONSTRUCTOR
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Initializes a new instance of a <see cref="SearchResultsViewComponent"/> with necessary dependencies.
    /// </summary>
    /// <param name="searchService">The <see cref="ISearchService"/> used to retrieve search results.</param>
    internal SearchResultsViewComponent(ISearchService searchService) {
      Contract.Requires(searchService, nameof(searchService));
      _searchService            = searchService;
    }

    /*==========================================================================================================================
    | METHOD: INVOKE (ASYNC)
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Searches for the query provided in the request's query string, and renders the results.
    /// </summary>
    /// <param name="topic">The <see cref="SearchTopicViewModel"/> of the current page.</param>
    /// <returns>The search results view, with a copy of the <paramref name="topic"/> including the results.</returns>
    public async Task<IViewComponentResult> InvokeAsync(SearchTopicViewModel topic) {

      /*------------------------------------------------------------------------------------------------------------------------
      | Validate input
      \-----------------------------------------------------------------------------------------------------------------------*/
      Contract.Requires(topic, nameof(topic));

      // Skip search for HEAD requests, which don't render a body
      if (HttpMethods.IsHead(Request.Method)) {
        return Content(string.Empty);
      }

      /*------------------------------------------------------------------------------------------------------------------------
      | Read query string
      \-----------------------------------------------------------------------------------------------------------------------*/
      var query                 = Request.Query["SearchText"].ToString();
      var isSpellcheckEnabled   = !"false".Equals(Request.Query["Spellcheck"], StringComparison.OrdinalIgnoreCase);

      // Default to the first page for a missing, invalid, or nonpositive page
      if (!int.TryParse(Request.Query["Page"], NumberStyles.None, CultureInfo.InvariantCulture, out var page) || page < 1) {
        page                    = 1;
      }

      // Limit results to the current Course, if any
      var searchPath            = topic.Parent?.ContentType is "Course"? topic.Parent.WebPath : null;

      /*------------------------------------------------------------------------------------------------------------------------
      | Retrieve results
      \-----------------------------------------------------------------------------------------------------------------------*/
      var results               = await _searchService.SearchAsync(
        query,
        page,
        searchPath,
        isSpellcheckEnabled,
        HttpContext.RequestAborted
      ).ConfigureAwait(true);

      /*------------------------------------------------------------------------------------------------------------------------
      | Identify adjacent pages
      \-----------------------------------------------------------------------------------------------------------------------*/
      var previousPage          = results.Page - 1;
      var nextPage              = results.Page + 1;

      /*------------------------------------------------------------------------------------------------------------------------
      | Return the corresponding view
      \-----------------------------------------------------------------------------------------------------------------------*/
      return View(
        _viewPath,
        topic with {
          Results               = results,
          PreviousPageUrl       = previousPage > 0? CreateLink(results.Query, previousPage, isSpellcheckEnabled) : null,
          NextPageUrl           = results.HasMoreResults? CreateLink(results.Query, nextPage, isSpellcheckEnabled) : null,
          OriginalQueryUrl      = results.AlteredQuery is not null? CreateLink(results.Query, 1, false) : null
        }
      );

    }

    /*==========================================================================================================================
    | METHOD: CREATE LINK (PRIVATE)
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Creates a link to the current page for the <paramref name="query"/>, <paramref name="page"/>, and spelling correction
    ///   setting.
    /// </summary>
    /// <param name="query">The search text.</param>
    /// <param name="page">The page of results, starting at <c>1</c>.</param>
    /// <param name="isSpellcheckEnabled">
    ///   Determines whether the search service may correct the spelling of the search text.
    /// </param>
    /// <returns>A relative link to the current page, with the search parameters in its query string.</returns>
    private Uri CreateLink(string query, int page, bool isSpellcheckEnabled) {

      // Establish parameters, omitting those that match the defaults
      var parameters            = new List<KeyValuePair<string, string>> {
        new("SearchText", query)
      };
      if (page > 1) {
        parameters.Add(new("Page", page.ToString(CultureInfo.InvariantCulture)));
      }
      if (!isSpellcheckEnabled) {
        parameters.Add(new("Spellcheck", "false"));
      }

      // Return link
      return new((Request.PathBase + Request.Path).Add(QueryString.Create(parameters)), UriKind.Relative);

    }

  } // Class
} // Namespace