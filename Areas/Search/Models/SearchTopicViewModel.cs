/*==============================================================================================================================
| Author        Ignia, LLC
| Client        Goldsim
| Project       Website
\=============================================================================================================================*/

namespace GoldSim.Web.Areas.Search.Models {

  /*============================================================================================================================
  | VIEW MODEL: SEARCH TOPIC
  \---------------------------------------------------------------------------------------------------------------------------*/
  /// <summary>
  ///   Provides a strongly-typed data transfer object for feeding views with information about a <c>Search</c> topic.
  /// </summary>
  public sealed record SearchTopicViewModel : PageTopicViewModel {

    /*==========================================================================================================================
    | CONSTRUCTOR
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Initializes a new <see cref="SearchTopicViewModel"/> with an <paramref name="attributes"/> dictionary.
    /// </summary>
    /// <param name="attributes">An <see cref="AttributeDictionary"/> of attribute values.</param>
    public SearchTopicViewModel(AttributeDictionary attributes) : base(attributes) {
      Contract.Requires(attributes, nameof(attributes));
      EmptyQueryMessage         = attributes.GetValue(nameof(EmptyQueryMessage));
      NoResultsMessage          = attributes.GetValue(nameof(NoResultsMessage));
      UnavailableMessage        = attributes.GetValue(nameof(UnavailableMessage));
      CorrectedQueryLabel       = attributes.GetValue(nameof(CorrectedQueryLabel));
      OriginalQueryLabel        = attributes.GetValue(nameof(OriginalQueryLabel));
    }

    /// <summary>
    ///   Initializes a new <see cref="SearchTopicViewModel"/> with no parameters.
    /// </summary>
    public SearchTopicViewModel() { }

    /*==========================================================================================================================
    | EMPTY QUERY MESSAGE
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Provides the message displayed when a search is submitted without any search text.
    /// </summary>
    public string EmptyQueryMessage { get; init; }

    /*==========================================================================================================================
    | NO RESULTS MESSAGE
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Provides the message displayed when a search doesn't return any results.
    /// </summary>
    public string NoResultsMessage { get; init; }

    /*==========================================================================================================================
    | UNAVAILABLE MESSAGE
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Provides the message displayed when the search service can't be reached or doesn't return usable results.
    /// </summary>
    public string UnavailableMessage { get; init; }

    /*==========================================================================================================================
    | CORRECTED QUERY LABEL
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Provides the label displayed before a search query that was corrected for spelling, such as "Showing results for".
    /// </summary>
    public string CorrectedQueryLabel { get; init; }

    /*==========================================================================================================================
    | ORIGINAL QUERY LABEL
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Provides the label displayed before a link to search for the original query, without spelling correction, such as
    ///   "Search instead for".
    /// </summary>
    public string OriginalQueryLabel { get; init; }

    /*==========================================================================================================================
    | RESULTS
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Provides the outcome and results of the current search.
    /// </summary>
    /// <remarks>
    ///   This is set by the search results view component for each request, and isn't mapped from the topic.
    /// </remarks>
    [DisableMapping]
    public SearchResults Results { get; init; }

    /*==========================================================================================================================
    | PREVIOUS PAGE URL
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Provides a link to the previous page of results, or <c>null</c> if the current page is the first.
    /// </summary>
    [DisableMapping]
    public Uri PreviousPageUrl { get; init; }

    /*==========================================================================================================================
    | NEXT PAGE URL
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Provides a link to the next page of results, or <c>null</c> if no more results are available.
    /// </summary>
    [DisableMapping]
    public Uri NextPageUrl { get; init; }

    /*==========================================================================================================================
    | ORIGINAL QUERY URL
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Provides a link to search for the original query without spelling correction, or <c>null</c> if the query wasn't
    ///   corrected.
    /// </summary>
    [DisableMapping]
    public Uri OriginalQueryUrl { get; init; }

  } // Class
} // Namespace