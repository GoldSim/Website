/*==============================================================================================================================
| Author        Ignia, LLC
| Client        GoldSim
| Project       Website
\=============================================================================================================================*/
using Microsoft.AspNetCore.Html;

namespace GoldSim.Web.Areas.Search.Models {

  /*============================================================================================================================
  | MODEL: SEARCH RESULT
  \---------------------------------------------------------------------------------------------------------------------------*/
  /// <summary>
  ///   Provides a single page returned by a search.
  /// </summary>
  public sealed record SearchResult {

    /*==========================================================================================================================
    | PROPERTY: TITLE
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Gets the title of the page, as HTML.
    /// </summary>
    /// <remarks>
    ///   Implementations are expected to escape the page's text, but may add elements, such as <c>strong</c>, to highlight the
    ///   search terms.
    /// </remarks>
    public required IHtmlContent Title                          { get; init; }

    /*==========================================================================================================================
    | PROPERTY: EXCERPT
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Gets a short excerpt from the page, as HTML.
    /// </summary>
    /// <remarks>
    ///   Implementations are expected to escape the page's text, but may add elements, such as <c>strong</c>, to highlight the
    ///   search terms.
    /// </remarks>
    public required IHtmlContent Excerpt                        { get; init; }

    /*==========================================================================================================================
    | PROPERTY: URL
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Gets the address of the page.
    /// </summary>
    public required Uri         Url                             { get; init; }

    /*==========================================================================================================================
    | PROPERTY: DISPLAY ADDRESS
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Gets a shortened address of the page to display, including its host and path.
    /// </summary>
    public required string      DisplayAddress                  { get; init; }

  } // Class
} // Namespace