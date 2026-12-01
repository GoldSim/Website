/*==============================================================================================================================
| Author        Ignia, LLC
| Client        GoldSim
| Project       Website
\=============================================================================================================================*/
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using GoldSim.Web.Models.Associations;
using GoldSim.Web.Models.Controllers;
using Microsoft.AspNetCore.Authorization;
using OnTopic;
using OnTopic.Querying;

namespace GoldSim.Web.Controllers {

  /*============================================================================================================================
  | CLASS: TOPIC SEARCH CONTROLLER
  \---------------------------------------------------------------------------------------------------------------------------*/
  /// <summary>
  ///   Allows searching for topics containing particular search patterns based on Regular Expressions.
  /// </summary>
  /// <remarks>
  ///   Initializes a new instance of a Topic Search Controller with necessary dependencies.
  /// </remarks>
  /// <returns>A topic search controller for loading OnTopic results.</returns>
  [Authorize]
  public sealed class TopicSearchController(ITopicRepository topicRepository) : Controller {

    /*==========================================================================================================================
    | PRIVATE VARIABLES
    \-------------------------------------------------------------------------------------------------------------------------*/
    private const               RegexOptions                    _options                        = RegexOptions.Compiled;

    /// <summary>
    ///   The maximum time allowed for each regular expression match, so that a slow pattern can't tie up the server.
    /// </summary>
    private static readonly     TimeSpan                        _matchTimeout                   = TimeSpan.FromSeconds(2);

    /*==========================================================================================================================
    | INDEX
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Searches all topics in the supplied <see cref="topicRepository"/> for the <paramref name="query"/>, if provided.
    /// </summary>
    /// <remarks>
    ///   Replacements are only previewed; confirmed replacements must be submitted via <see cref="Replace"/>.
    /// </remarks>
    /// <param name="action">The type of request being submitted, based on <see cref="TopicSearchAction"/>.</param>
    /// <param name="scope">The scope of the topic tree to search; defaults to "/Web/".</param>
    /// <param name="isRegularExpression">Determines whether the search should support regular expressions; defaults to false.</param>
    /// <param name="isCaseSensitive">Determines whether the search should be case sensitive; defaults to false.</param>
    /// <param name="query">The search term to look for in each attribute.</param>
    /// <param name="replace">The optional expression to replace all search results with.</param>
    [HttpGet]
    [SuppressMessage("Security", "CA3012", Justification = "Internal tool, so source is trusted")]
    public IActionResult Index(
      [FromQuery]TopicSearchAction action,
      string scope = "/Web/",
      bool isRegularExpression = false,
      bool isCaseSensitive = false,
      string query = null,
      string replace = null
    ) {

      /*-------------------------------------------------------------------------------------------------------------------------
      | Find topics
      \------------------------------------------------------------------------------------------------------------------------*/
      var results               = new Dictionary<AssociatedTopicViewModel, Collection<TopicSearchResult>>();
      var errors                = new Collection<string>();

      /*-------------------------------------------------------------------------------------------------------------------------
      | Find scope
      \------------------------------------------------------------------------------------------------------------------------*/
      var scopedTopic           = GetScopedTopic(scope);

      /*-------------------------------------------------------------------------------------------------------------------------
      | Validate inputs
      \------------------------------------------------------------------------------------------------------------------------*/

      // Validate scope
      if (scopedTopic is null) {
        errors.Add("No topic could be found at the scope. Please confirm the path.");
      }

      // Validate regular expression
      if (isRegularExpression && query is not null) {
        try {
          _ = Regex.Match(String.Empty, query, RegexOptions.None, _matchTimeout);
        }
        catch (ArgumentException) {
          errors.Add("The regular expression provided is not valid. Please check the syntax.");
        }
      }

      /*-------------------------------------------------------------------------------------------------------------------------
      | Find the topic with the correct PageID.
      \------------------------------------------------------------------------------------------------------------------------*/
      if (errors.Count is 0 && scopedTopic is not null && !String.IsNullOrWhiteSpace(query)) {

        // Report a pattern that takes too long to evaluate as an error, instead of showing partial results
        try {
          FindTopics(
            scopedTopic,
            isRegularExpression? query : Regex.Escape(query),
            replace,
            GetOptions(isCaseSensitive),
            results
          );
        }
        catch (RegexMatchTimeoutException) {
          errors.Add("The regular expression took too long to evaluate. Please simplify it.");
        }

      }

      /*-------------------------------------------------------------------------------------------------------------------------
      | Assemble view model
      \------------------------------------------------------------------------------------------------------------------------*/
      var viewModel             = new TopicSearchViewModel {
        Id                      = -1,
        WebPath                 = "/TopicSearch/",
        UniqueKey               = "TopicSearch",
        Key                     = "Root:TopicSearch",
        Title                   = "Topic Search",
        Action                  = action,
        Scope                   = scope,
        IsRegularExpression     = isRegularExpression,
        IsCaseSensitive         = isCaseSensitive,
        Query                   = query,
        Replace                 = replace,
        Results                 = new(results),
        Errors                  = new(errors)
      };

      /*-------------------------------------------------------------------------------------------------------------------------
      | Show results
      \------------------------------------------------------------------------------------------------------------------------*/
      return View(viewModel);

    }

    /*==========================================================================================================================
    | REPLACE
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Replaces all matches of the <paramref name="query"/> in the <see cref="topicRepository"/> with the <paramref name=
    ///   "replace"/> expression, saves the changes, and redirects to the updated search results.
    /// </summary>
    /// <remarks>
    ///   Requires a <c>POST</c> request with a valid antiforgery token, to prevent a link from modifying topics. The number of
    ///   replacements is passed to the view via <see cref="Controller.TempData"/>, so it is only reported once. If a match takes
    ///   too long to evaluate, replacing stops, and the search results report the timeout. Any topics already saved by then
    ///   remain modified.
    /// </remarks>
    /// <param name="scope">The scope of the topic tree to replace within, as previewed.</param>
    /// <param name="isRegularExpression">
    ///   Determines whether the search should support regular expressions; defaults to false.
    /// </param>
    /// <param name="isCaseSensitive">Determines whether the search should be case-sensitive; defaults to false.</param>
    /// <param name="query">The search term to look for in each attribute.</param>
    /// <param name="replace">The optional expression to replace all search results with.</param>
    [HttpPost, ActionName("Index")]
    [ValidateAntiForgeryToken]
    public IActionResult Replace(
      string scope,
      bool isRegularExpression = false,
      bool isCaseSensitive = false,
      string query = null,
      string replace = null
    ) {

      /*-------------------------------------------------------------------------------------------------------------------------
      | Replace topics
      \------------------------------------------------------------------------------------------------------------------------*/
      var scopedTopic           = GetScopedTopic(scope);

      if (scopedTopic is not null && !String.IsNullOrWhiteSpace(query)) {

        // Stop replacing if a pattern takes too long to evaluate
        try {
          var (instances, topics) = ReplaceTopics(
            scopedTopic,
            isRegularExpression? query : Regex.Escape(query),
            replace,
            GetOptions(isCaseSensitive)
          );
          TempData["ReplacedInstances"] = instances;
          TempData["ReplacedTopics"] = topics;
        }
        catch (RegexMatchTimeoutException) {
          // The redirect to the search results, below, reports the timeout, since they evaluate the same pattern
        }

      }

      /*-------------------------------------------------------------------------------------------------------------------------
      | Show results
      >-------------------------------------------------------------------------------------------------------------------------
      | Redirecting to the search results retains the query in the URL, and prevents refreshing the page from replacing again.
      \------------------------------------------------------------------------------------------------------------------------*/
      return RedirectToAction(nameof(Index), new { scope, isRegularExpression, isCaseSensitive, query, replace });

    }

    /*==========================================================================================================================
    | FIND TOPICS
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Recursively searches all topics in the <paramref name="topic"/> tree for the supplied <paramref name="query"/> and
    ///   adds any results to the <paramref name="results"/> set. Does not modify any topics.
    /// </summary>
    /// <param name="topic">The <see cref="Topic"/> to search within.</param>
    /// <param name="query">The search term to look for in each attribute.</param>
    /// <param name="replace">The expression used to preview the replacement of all search results.</param>
    /// <param name="options">The <see cref="RegexOptions"/> to apply when searching.</param>
    /// <param name="results">The collection of positive matches.</param>
    /// <exception cref="RegexMatchTimeoutException">Thrown if any match takes longer than the timeout.</exception>
    [SuppressMessage("Security", "CA3012", Justification = "Risk of RegEx injection acceptable for admin tool")]
    private static void FindTopics(
      Topic topic,
      string query,
      string replace,
      RegexOptions options,
      Dictionary<AssociatedTopicViewModel, Collection<TopicSearchResult>> results
    ) {

      AssociatedTopicViewModel topicReference = null;

      // Search each attribute for the given query
      foreach (var attribute in topic.Attributes.ToList()) {
        var matches             = Regex.Matches(attribute.Value, query, options, _matchTimeout);
        if (matches.Count > 0) {
          topicReference        ??= new() {
            Title               = topic.Title,
            ShortTitle          = topic.Title,
            WebPath             = topic.GetWebPath()
          };
          if (!results.TryGetValue(topicReference, out var attributeResults)) {
            attributeResults    = [];
            results.Add(topicReference, attributeResults);
          }
          foreach (Match match in matches) {
            var result          = String.IsNullOrEmpty(replace)? null : match.Result(replace);
            attributeResults.Add(
              new() {
                AttributeKey    = attribute.Key,
                Match           = match.Value,
                RelaceResult    = result
              }
            );
          }
        }
      }

      // Recursively find results for each child topic, other than the configuration
      foreach (var childTopic in topic.Children.Where(IsSearchable)) {
        FindTopics(childTopic, query, replace, options, results);
      }

    }

    /*==========================================================================================================================
    | REPLACE TOPICS
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Recursively replaces all matches for the <paramref name="query"/> within the attributes of the <paramref
    ///   name="topic"/> tree with the <paramref name="replace"/> expression, and saves any modified topics.
    /// </summary>
    /// <param name="topic">The <see cref="Topic"/> to replace within.</param>
    /// <param name="query">The search term to look for in each attribute.</param>
    /// <param name="replace">The expression to replace all search results with.</param>
    /// <param name="options">The <see cref="RegexOptions"/> to apply when searching.</param>
    /// <returns>The number of instances replaced, and the number of topics that contained them.</returns>
    /// <exception cref="RegexMatchTimeoutException">Thrown if any match takes longer than the timeout.</exception>
    [SuppressMessage("Security", "CA3012", Justification = "Risk of RegEx injection acceptable for admin tool")]
    private (int Instances, int Topics) ReplaceTopics(Topic topic, string query, string replace, RegexOptions options) {

      var instances             = 0;
      var topics                = 0;
      var isModified            = false;

      // Replace matches in each attribute
      foreach (var attribute in topic.Attributes.ToList()) {
        if (
          attribute is { Key: not null, Value: not null } &&
          Regex.Count(attribute.Value, query, options, _matchTimeout) is var matchCount and > 0
        ) {
          var result            = Regex.Replace(attribute.Value, query, replace, options, _matchTimeout);
          topic.Attributes.SetValue(attribute.Key, result);
          instances             += matchCount;
          isModified            = true;
        }
      }

      // Save the topic, if modified
      if (isModified) {
        topicRepository.Save(topic);
        topics++;
      }

      // Recursively replace results for each child topic, other than the configuration
      foreach (var childTopic in topic.Children.Where(IsSearchable)) {
        var childResult         = ReplaceTopics(childTopic, query, replace, options);
        instances               += childResult.Instances;
        topics                  += childResult.Topics;
      }

      // Report the total number of replacements
      return (instances, topics);

    }

    /*==========================================================================================================================
    | IS SEARCHABLE
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Determines if the <paramref name="topic"/> should be included when recursively searching or replacing, which excludes
    ///   the root <c>Configuration</c> topic that describes the content types and attributes of the topic tree.
    /// </summary>
    /// <remarks>
    ///   Because the configuration is excluded when it is reached from the root, a search or replacement across the entire
    ///   topic tree can't modify it by accident. It can still be searched by explicitly including it in the scope, since the
    ///   search then starts beneath the configuration root.
    /// </remarks>
    /// <param name="topic">The <see cref="Topic"/> to evaluate.</param>
    private static bool IsSearchable(Topic topic) => !(topic.Parent is { Parent: null } && topic.Key is "Configuration");

    /*==========================================================================================================================
    | GET OPTIONS
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Establishes the <see cref="RegexOptions"/> to use when searching, based on whether the search is case-sensitive.
    /// </summary>
    /// <param name="isCaseSensitive">Determines whether the search should be case-sensitive.</param>
    private static RegexOptions GetOptions(bool isCaseSensitive) {

      /*-------------------------------------------------------------------------------------------------------------------------
      | Establish options
      \------------------------------------------------------------------------------------------------------------------------*/
      return isCaseSensitive? _options : _options | RegexOptions.IgnoreCase;

    }

    /*==========================================================================================================================
    | GET SCOPED TOPIC
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Retrieves the <see cref="Topic"/> from the <see cref="topicRepository"/> that corresponds to the <paramref
    ///   name="scope"/>, if it exists.
    /// </summary>
    /// <param name="scope">The scope of the topic tree to search.</param>
    private Topic GetScopedTopic(string scope) {

      /*-------------------------------------------------------------------------------------------------------------------------
      | Find scope
      \------------------------------------------------------------------------------------------------------------------------*/
      var uniqueKey             = $"Root:{scope?.Replace("/", ":", StringComparison.Ordinal).Trim(':')}";

      return topicRepository.Load()?.GetByUniqueKey(uniqueKey);

    }

  } // Class
} // Namespace