/*==============================================================================================================================
| Author        Ignia, LLC
| Client        Goldsim
| Project       Website
\=============================================================================================================================*/

namespace GoldSim.Web.Areas.Courses.Models {

  /*============================================================================================================================
  | VIEW MODEL: COURSE TOPIC
  \---------------------------------------------------------------------------------------------------------------------------*/
  /// <summary>
  ///   Provides a strongly-typed data transfer object for feeding views with information about a <c>Course</c> topic.
  /// </summary>
  public sealed record CourseTopicViewModel : PageTopicViewModel {

    /*==========================================================================================================================
    | ESTIMATED HOURS
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Gets the estimated number of hours required to complete the course. This is used to identify the expected workload in
    ///   structured data, and is omitted if not set.
    /// </summary>
    public int EstimatedHours { get; init; }

  } // Class

} // Namespace