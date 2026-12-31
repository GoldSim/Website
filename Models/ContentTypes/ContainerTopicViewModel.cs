/*==============================================================================================================================
| Author        Ignia, LLC
| Client        Goldsim
| Project       Website
\=============================================================================================================================*/

namespace GoldSim.Web.Models.ContentTypes {

  /*============================================================================================================================
  | VIEW MODEL: CONTAINER TOPIC
  \---------------------------------------------------------------------------------------------------------------------------*/
  /// <summary>
  ///   Provides a strongly-typed data transfer object for feeding views with information about a <c>Container</c> topic.
  /// </summary>
  /// <remarks>
  ///   Containers aren't rendered as pages, but they do sit between pages in the topic hierarchy. Without a view model, the
  ///   <see cref="TopicViewModel.Parent"/> chain would end at the first container, cutting short e.g. breadcrumbs.
  /// </remarks>
  public sealed record ContainerTopicViewModel : TopicViewModel {

    /*==========================================================================================================================
    | CONSTRUCTOR
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Initializes a new <see cref="ContainerTopicViewModel"/> with an <paramref name="attributes"/> dictionary.
    /// </summary>
    /// <param name="attributes">An <see cref="AttributeDictionary"/> of attribute values.</param>
    public ContainerTopicViewModel(AttributeDictionary attributes) : base(attributes) { }

    /// <summary>
    ///   Initializes a new <see cref="ContainerTopicViewModel"/> with no parameters.
    /// </summary>
    public ContainerTopicViewModel() { }

  } // Class
} // Namespace