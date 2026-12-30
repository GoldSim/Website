/*==============================================================================================================================
| Author        Ignia, LLC
| Client        GoldSim
| Project       Website
\=============================================================================================================================*/
using GoldSim.Web.Areas.Administration.Controllers;
using GoldSim.Web.Areas.Administration.Services;
using GoldSim.Web.Components;
using GoldSim.Web.Controllers;
using GoldSim.Web.Areas.Courses.Components;
using GoldSim.Web.Areas.Courses.Controllers;
using GoldSim.Web.Areas.Courses.Models;
using GoldSim.Web.Areas.Forms.Components;
using GoldSim.Web.Areas.Forms.Controllers;
using GoldSim.Web.Areas.Forms.HubSpot;
using GoldSim.Web.Areas.Search.Components;
using GoldSim.Web.Areas.Search.Services;
using GoldSim.Web.Models.Components;
using GoldSim.Web.Services;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using OnTopic.AspNetCore.Mvc.Controllers;
using OnTopic.Data.Caching;
using OnTopic.Data.Sql;
using OnTopic.Editor.AspNetCore.Attributes;
using OnTopic.Editor.AspNetCore.Controllers;
using OnTopic.Editor.AspNetCore.Infrastructure;
using OnTopic.Lookup;
using OnTopic.Mapping;
using OnTopic.Mapping.Hierarchical;
using OnTopic.Mapping.Reverse;
using PostmarkDotNet;

namespace GoldSim.Web {

  /*============================================================================================================================
  | CLASS: GOLDSIM ACTIVATOR
  \---------------------------------------------------------------------------------------------------------------------------*/
  /// <summary>
  ///   Responsible for creating instances of factories in response to web requests. Represents the Composition Root for
  ///   Dependency Injection.
  /// </summary>
  internal sealed class GoldSimActivator : IControllerActivator, IViewComponentActivator {

    /*==========================================================================================================================
    | PRIVATE VARIABLES
    \-------------------------------------------------------------------------------------------------------------------------*/
    private readonly            IConfiguration                  _configuration;
    private readonly            ILoggerFactory                  _loggerFactory;
    private readonly            TopicMappingService             _topicMappingService;
    private readonly            CachedTopicRepository           _topicRepository;
    private readonly            PostmarkSmtpService             _smtpService;
    private readonly            IRequestValidator               _requestValidator;
    private readonly            StandardEditorComposer          _standardEditorComposer;
    private readonly            IHubSpotMappingRegistry         _hubSpotMappingRegistry;
    private readonly            IHubSpotContactSyncService      _hubSpotContactSyncService;
    private readonly            ISearchService                  _searchService;

    /*==========================================================================================================================
    | HIERARCHICAL TOPIC MAPPING SERVICE
    \-------------------------------------------------------------------------------------------------------------------------*/
    private readonly IHierarchicalTopicMappingService<NavigationTopicViewModel>          _hierarchicalTopicMappingService;
    private readonly IHierarchicalTopicMappingService<PageLevelNavigationTopicViewModel> _pageViewTopicMappingService;
    private readonly IHierarchicalTopicMappingService<TrackedNavigationTopicViewModel>   _coursewareTopicMappingService;

    /*==========================================================================================================================
    | CONSTRUCTOR
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Establishes a new instance of the <see cref="GoldSimActivator"/>, including any shared dependencies to be used
    ///   across instances of controllers.
    /// </summary>
    /// <remarks>
    ///   The constructor is responsible for establishing dependencies with the singleton lifestyle so that they are available
    ///   to all requests.
    /// </remarks>
    /// <param name="configuration">The application configuration, including connection strings and API keys.</param>
    /// <param name="webHostEnvironment">The hosting environment the application is running in.</param>
    /// <param name="loggerFactory">The factory used to create loggers for services.</param>
    internal GoldSimActivator(
      IConfiguration configuration,
      IWebHostEnvironment webHostEnvironment,
      ILoggerFactory loggerFactory
    ) {

      /*------------------------------------------------------------------------------------------------------------------------
      | Verify dependencies
      \-----------------------------------------------------------------------------------------------------------------------*/
      Contract.Requires(configuration, nameof(configuration));
      Contract.Requires(webHostEnvironment, nameof(webHostEnvironment));
      Contract.Requires(loggerFactory, nameof(loggerFactory));

      /*------------------------------------------------------------------------------------------------------------------------
      | SAVE STANDARD DEPENDENCIES
      \-----------------------------------------------------------------------------------------------------------------------*/
          _configuration        = configuration;
          _loggerFactory        = loggerFactory;
          _requestValidator     = new RecaptchaValidator(configuration.GetValue<string>("reCaptcha:Secret"));
      var connectionString      = configuration.GetConnectionString("OnTopic");
      var sqlTopicRepository    = new SqlTopicRepository(connectionString);
      var cachedTopicRepository = new CachedTopicRepository(sqlTopicRepository);

      /*------------------------------------------------------------------------------------------------------------------------
      | PRELOAD REPOSITORY
      \-----------------------------------------------------------------------------------------------------------------------*/
      _topicRepository          = cachedTopicRepository;
      var typeLookupService     = new CompositeTypeLookupService(
        new GoldSimTopicViewModelLookupService(),
        new TopicViewModelLookupService(),
        new EditorViewModelLookupService()
      );
      _topicMappingService      = new(_topicRepository, typeLookupService);

      _topicRepository.Load();

      /*------------------------------------------------------------------------------------------------------------------------
      | INITIALIZE EDITOR COMPOSER
      \-----------------------------------------------------------------------------------------------------------------------*/
      _standardEditorComposer   = new(_topicRepository, webHostEnvironment);

      /*------------------------------------------------------------------------------------------------------------------------
      | CONSTRUCT SMTP CLIENT
      \-----------------------------------------------------------------------------------------------------------------------*/
      var postmarkApiKey        = _configuration.GetValue<string>("Postmark:ApiKey");
      var postmarkClient        = new PostmarkClient(postmarkApiKey);

      _smtpService              = new(postmarkClient);

      /*------------------------------------------------------------------------------------------------------------------------
      | CONSTRUCT HUBSPOT SYNC SERVICE
      \-----------------------------------------------------------------------------------------------------------------------*/
      var hubSpotHttpClient     = CreateHttpClient();

      hubSpotHttpClient.BaseAddress = new("https://api.hubapi.com");
      var hubSpotPayloadBuilder = new HubSpotPayloadBuilder();

      _hubSpotMappingRegistry   = new HubSpotMappingRegistry(webHostEnvironment);
      _hubSpotContactSyncService = new HubSpotContactSyncService(hubSpotHttpClient, hubSpotPayloadBuilder, _configuration);

      /*------------------------------------------------------------------------------------------------------------------------
      | CONSTRUCT SEARCH SERVICE
      \-----------------------------------------------------------------------------------------------------------------------*/
      var searchHttpClient      = CreateHttpClient();
      var searchLogger          = _loggerFactory.CreateLogger<BraveSearchService>();

      _searchService            = new BraveSearchService(searchHttpClient, _configuration, searchLogger);

      /*------------------------------------------------------------------------------------------------------------------------
      | CONSTRUCT HIERARCHICAL TOPIC MAPPING SERVICES
      \-----------------------------------------------------------------------------------------------------------------------*/
      _hierarchicalTopicMappingService = new CachedHierarchicalTopicMappingService<NavigationTopicViewModel>(
        new HierarchicalTopicMappingService<NavigationTopicViewModel>(
          _topicRepository,
          _topicMappingService
        )
      );

      _pageViewTopicMappingService = new CachedHierarchicalTopicMappingService<PageLevelNavigationTopicViewModel>(
        new HierarchicalTopicMappingService<PageLevelNavigationTopicViewModel>(
          _topicRepository,
          _topicMappingService
        )
      );

      _coursewareTopicMappingService = new CachedHierarchicalTopicMappingService<TrackedNavigationTopicViewModel>(
        new HierarchicalTopicMappingService<TrackedNavigationTopicViewModel>(
          _topicRepository,
          _topicMappingService
        )
      );

    }

    /*==========================================================================================================================
    | METHOD: CREATE
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Registers dependencies, and injects them into new instances of controllers in response to each request.
    /// </summary>
    /// <returns>A concrete instance of an <see cref="Controller"/>.</returns>
    public object Create(ControllerContext context) {

      /*------------------------------------------------------------------------------------------------------------------------
      | Validate input
      \-----------------------------------------------------------------------------------------------------------------------*/
      Contract.Requires(context, nameof(context));

      /*------------------------------------------------------------------------------------------------------------------------
      | Determine controller type
      \-----------------------------------------------------------------------------------------------------------------------*/
      var controllerType = context.ActionDescriptor.ControllerTypeInfo.AsType();

      /*------------------------------------------------------------------------------------------------------------------------
      | Resolve
      \-----------------------------------------------------------------------------------------------------------------------*/
      return controllerType.Name switch {

        nameof(TopicController) => new TopicController(_topicRepository, _topicMappingService),

        nameof(RedirectController) => new RedirectController(_topicRepository),

        nameof(LegacyRedirectController) => new LegacyRedirectController(_topicRepository),

        nameof(SitemapController) => new SitemapController(_topicRepository),

        nameof(ErrorController) => new ErrorController(
          _topicRepository,
          _topicMappingService
        ),

        nameof(CoursesController) => new CoursesController(
          _topicRepository,
          _topicMappingService
        ),

        nameof(FormsController) => new FormsController(
          _topicRepository,
          _topicMappingService,
          new ReverseTopicMappingService(_topicRepository),
          _smtpService,
          _requestValidator,
          _hubSpotMappingRegistry,
          _hubSpotContactSyncService
        ),

        nameof(LicensesController) => new LicensesController(
          _topicRepository,
          _topicMappingService,
          new LicenseExportService()
        ),

        nameof(EditorController) => new EditorController(_topicRepository, _topicMappingService),

        nameof(TopicSearchController) => new TopicSearchController(_topicRepository),

        _ => throw new InvalidOperationException($"Unknown controller {controllerType.Name}")

      };
    }

    /// <summary>
    ///   Registers dependencies, and injects them into new instances of view components in response to each request.
    /// </summary>
    /// <returns>A concrete instance of an <see cref="Controller"/>.</returns>
    public object Create(ViewComponentContext context) {

      /*------------------------------------------------------------------------------------------------------------------------
      | Validate input
      \-----------------------------------------------------------------------------------------------------------------------*/
      Contract.Requires(context, nameof(context));

      /*------------------------------------------------------------------------------------------------------------------------
      | Determine view component type
      \-----------------------------------------------------------------------------------------------------------------------*/
      var viewComponentType = context.ViewComponentDescriptor.TypeInfo.AsType();

      /*------------------------------------------------------------------------------------------------------------------------
      | Resolve
      \-----------------------------------------------------------------------------------------------------------------------*/

      //Handle standard topic editor view components
      if (StandardEditorComposer.IsEditorComponent(viewComponentType)) {
        return _standardEditorComposer.ActivateEditorComponent(
          viewComponentType,
          _topicRepository
        );
      }

      //Handle GoldSim-specific view components
      return viewComponentType.Name switch {

        nameof(AnnouncementViewComponent)
          => new AnnouncementViewComponent(_topicRepository),

        nameof(CookiesNoticeViewComponent)
          => new CookiesNoticeViewComponent(),

        nameof(MetadataLookupViewComponent)
          => new MetadataLookupViewComponent(_topicRepository),

        nameof(MenuViewComponent)
          => new MenuViewComponent(_topicRepository, _hierarchicalTopicMappingService),

        nameof(PageLevelNavigationViewComponent)
          => new PageLevelNavigationViewComponent(_topicRepository, _pageViewTopicMappingService),

        nameof(CallsToActionViewComponent)
          => new CallsToActionViewComponent(_topicRepository, _hierarchicalTopicMappingService),

        nameof(FooterViewComponent)
          => new FooterViewComponent(_topicRepository, _hierarchicalTopicMappingService),

        nameof(CourseListViewComponent)
          => new CourseListViewComponent(_topicRepository, _coursewareTopicMappingService),

        nameof(UnitListViewComponent)
          => new UnitListViewComponent(_topicRepository, _coursewareTopicMappingService),

        nameof(LessonListViewComponent)
          => new LessonListViewComponent(_topicRepository, _coursewareTopicMappingService),

        nameof(LessonPagingViewComponent)
          => new LessonPagingViewComponent(_topicRepository, _topicMappingService),

        nameof(RecaptchaViewComponent)
          => new RecaptchaViewComponent(_configuration.GetValue<string>("reCaptcha:SiteKey")),

        nameof(SearchResultsViewComponent)
          => new SearchResultsViewComponent(_searchService),

        _ => throw new InvalidOperationException($"Unknown view component {viewComponentType.Name}")

      };
    }

    /*==========================================================================================================================
    | METHOD: RELEASE
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Responds to a request to release resources associated with a particular controller.
    /// </summary>
    public void Release(ControllerContext context, object controller) { }

    /// <summary>
    ///   Responds to a request to release resources associated with a particular view component.
    /// </summary>
    public void Release(ViewComponentContext context, object viewComponent) { }

    /*==========================================================================================================================
    | METHOD: CREATE HTTP CLIENT (PRIVATE)
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Creates an <see cref="HttpClient"/> for a service that keeps it for the life of the application.
    /// </summary>
    /// <remarks>
    ///   Pooled connections are recycled periodically, so that DNS changes are picked up despite the client never being
    ///   replaced. The timeout is also kept short, so that a slow response from an external service won't otherwise hold up a
    ///   request.
    /// </remarks>
    /// <returns>A new <see cref="HttpClient"/>.</returns>
    private static HttpClient CreateHttpClient() {
      #pragma warning disable CA2000 // The handler is owned by the HttpClient, which is kept for the life of the application
      return new(
        new SocketsHttpHandler {
          PooledConnectionLifetime = TimeSpan.FromMinutes(5)
        }
      ) {
        Timeout                 = TimeSpan.FromSeconds(5)
      };
      #pragma warning restore CA2000
    }

  } //Class
} //Namespace