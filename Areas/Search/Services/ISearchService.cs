/*==============================================================================================================================
| Author        Ignia, LLC
| Client        GoldSim
| Project       Website
\=============================================================================================================================*/

using GoldSim.Web.Areas.Search.Models;

namespace GoldSim.Web.Areas.Search.Services {

  /*============================================================================================================================
  | INTERFACE: SEARCH SERVICE
  \---------------------------------------------------------------------------------------------------------------------------*/
  /// <summary>
  ///   Searches for pages using a search service configured as part of a concrete implementation.
  /// </summary>
  /// <remarks>
  ///   Implementations should never throw exceptions; problems should be reported via the <see cref="SearchResults.Status"
  ///   /> instead, so that an outage or misconfiguration never breaks the search page.
  /// </remarks>
  internal interface ISearchService {

    /*==========================================================================================================================
    | METHOD: SEARCH (ASYNC)
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Searches for pages matching the <paramref name="query"/>, optionally limited to those under the <paramref name=
    ///   "searchPath"/>.
    /// </summary>
    /// <param name="query">The search text, as entered by the user.</param>
    /// <param name="page">The page of results to return, starting at <c>1</c>.</param>
    /// <param name="searchPath">
    ///   The path to limit results to, such as <c>/Courses/BasicGoldSim/</c>, or <c>null</c> to not limit by path.
    /// </param>
    /// <param name="isSpellcheckEnabled">
    ///   Determines whether the search service may correct the spelling of the search text.
    /// </param>
    /// <param name="cancellationToken">A token used to cancel the search, such as when the request is aborted.</param>
    /// <returns>A <see cref="SearchResults"/> describing the outcome and results of the search.</returns>
    Task<SearchResults> SearchAsync(
      string query,
      int page,
      string searchPath,
      bool isSpellcheckEnabled,
      CancellationToken cancellationToken
    );

  } // Interface
} // Namespace