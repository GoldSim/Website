/*==============================================================================================================================
| Author        Ignia, LLC
| Client        Goldsim
| Project       Website
\=============================================================================================================================*/

namespace GoldSim.Web.Models.ContentTypes {

  /*============================================================================================================================
  | VIEW MODEL: APPLICATION BASE PAGE TOPIC
  \---------------------------------------------------------------------------------------------------------------------------*/
  /// <summary>
  ///   Provides a strongly-typed data transfer object for feeding views with information about a <c>ApplicationBasePage</c>
  ///   topic.
  /// </summary>
  /// <remarks>
  ///   It is not expected that any topics will directly implement the <c>ApplicationBasePage</c> content type that corresponds
  ///   to this view model. That said, it provides a base schema definition for e.g. <see cref="ApplicationPageTopicViewModel"/>
  ///   and <see cref="ExampleApplicationTopicViewModel"/>.
  /// </remarks>
  public record ApplicationBasePageTopicViewModel : PageTopicViewModel, ICardViewModel {

    /*==========================================================================================================================
    | CONSTRUCTOR
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Initializes a new <see cref="ApplicationBasePageTopicViewModel"/> with an <paramref name="attributes"/> dictionary.
    /// </summary>
    /// <param name="attributes">An <see cref="AttributeDictionary"/> of attribute values.</param>
    public ApplicationBasePageTopicViewModel(AttributeDictionary attributes) : base(attributes) {
      Contract.Requires(attributes, nameof(attributes));
      ThumbnailImage            = attributes.GetValue(nameof(ThumbnailImage));
      Category                  = attributes.GetValue(nameof(Category));
    }

    /// <summary>
    ///   Initializes a new <see cref="ApplicationBasePageTopicViewModel"/> with no parameters.
    /// </summary>
    public ApplicationBasePageTopicViewModel() { }

    /*==========================================================================================================================
    | THUMBNAIL IMAGE
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Provides a thumbnail image to display in the card format. This is not usually displayed on the page itself.
    /// </summary>
    public string ThumbnailImage { get; init; }

    /*==========================================================================================================================
    | LAST MODIFIED BY
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Gets the name of the user who last modified the topic. This is used to identify the author in structured data.
    /// </summary>
    public string LastModifiedBy { get; init; }

    /*==========================================================================================================================
    | CATEGORY
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Gets or sets the category key that the current topic is associated with (e.g., "EnvironmentalSystems").
    /// </summary>
    /// <remarks>
    ///   This is typically used to optionally group a list of applications by category on an index page.
    /// </remarks>
    public string Category { get; init; }

    /*==========================================================================================================================
    | CATEGORIES
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Provides a full list of available categories. This will not change between applications.
    /// </summary>
    /// <remarks>
    ///   The purpose of the categories lookup is to provide the <see cref="GetCategoryTitle(String)"/> method a way to lookup
    ///   the friendly name of the current title based on the key name. This allows the label of the category to be changed at
    ///   any time without needing to update the <see cref="Category"/> of each application.
    /// </remarks>
    [Metadata("ApplicationCategories")]
    public TopicViewModelCollection<LookupListItemTopicViewModel> Categories { get; } = [];

    /*==========================================================================================================================
    | GET CATEGORY TITLE
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Looks up a category from the <see cref="Categories"/> collection based on the <see
    ///   cref="LookupListItemTopicViewModel.Key"/> and returns the corresponding <see
    ///   cref="LookupListItemTopicViewModel.Title"/>.
    /// </summary>
    /// <param name="category"></param>
    /// <returns>The title corresponding to the category key.</returns>
    public string GetCategoryTitle(string category) =>
      Categories.FirstOrDefault(t => t.Key.Equals(category, StringComparison.Ordinal))?.Title;

  } // Class
} // Namespace