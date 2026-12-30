/*==============================================================================================================================
| Author        Ignia, LLC
| Client        GoldSim
| Project       Website
\=============================================================================================================================*/

namespace GoldSim.Web.Areas.Search.Models {

  /*============================================================================================================================
  | ENUM: SEARCH STATUS
  \---------------------------------------------------------------------------------------------------------------------------*/
  /// <summary>
  ///   Identifies the outcome of a search performed by a search service.
  /// </summary>
  public enum SearchStatus {

    /// <summary>
    ///   The search returned one or more results.
    /// </summary>
    Success,

    /// <summary>
    ///   The search wasn't performed, as no search text was provided.
    /// </summary>
    EmptyQuery,

    /// <summary>
    ///   The search didn't return any results, or the search text can't be searched.
    /// </summary>
    NoResults,

    /// <summary>
    ///   The search couldn't be completed, or its results couldn't be trusted to be in scope.
    /// </summary>
    Unavailable

  } // Enum
} // Namespace