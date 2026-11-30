/*==============================================================================================================================
| Author        Ignia, LLC
| Client        GoldSim
| Project       Website
\=============================================================================================================================*/
using System.Globalization;
using System.Net.Mail;
using System.Text;
using System.Text.Encodings.Web;
using GoldSim.Web.Areas.Forms.HubSpot;
using GoldSim.Web.Areas.Forms.Models;
using GoldSim.Web.Areas.Forms.Models.Partials;
using GoldSim.Web.Models.ContentTypes;
using GoldSim.Web.Services;
using OnTopic;
using OnTopic.AspNetCore.Mvc;
using OnTopic.AspNetCore.Mvc.Controllers;
using OnTopic.Mapping;
using OnTopic.Mapping.Reverse;
using OnTopic.Models;

namespace GoldSim.Web.Areas.Forms.Controllers {

  /*============================================================================================================================
  | CLASS: FORMS CONTROLLER
  \---------------------------------------------------------------------------------------------------------------------------*/
  /// <summary>
  ///   Provides common processing for all GoldSim forms pages. Each form will be represented by a unique action on this
  ///   controller.
  /// </summary>
  [Area("Forms")]
  public sealed class FormsController : TopicController {

    /*==========================================================================================================================
    | PRIVATE VARIABLES
    \-------------------------------------------------------------------------------------------------------------------------*/
    private readonly            ITopicMappingService            _topicMappingService;
    private readonly            IReverseTopicMappingService     _reverseMappingService;
    private readonly            ISmtpService                    _smptService;
    private readonly            IRequestValidator               _requestValidator;
    private readonly            IHubSpotMappingRegistry         _hubSpotMappingRegistry;
    private readonly            IHubSpotContactSyncService      _hubSpotContactSyncService;
    private                     Dictionary<string, string>      _formValues;

    //### TODO JJC20260918: Switch to a named client resolved via IHttpClientFactory once the site adopts .NET's DI container.
    // For now, this follows the same long-lived, manually constructed HttpClient pattern already used elsewhere, since the
    // controller activator that constructs this service runs before the DI container is built.
    private static readonly     HttpClient                      _client                         = new();

    /*==========================================================================================================================
    | CONSTRUCTOR
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Initializes a new instance of a Topic Controller with necessary dependencies.
    /// </summary>
    /// <returns>A topic controller for loading OnTopic views.</returns>
    internal FormsController(
      ITopicRepository topicRepository,
      ITopicMappingService topicMappingService,
      IReverseTopicMappingService reverseTopicMappingService,
      ISmtpService smtpService,
      IRequestValidator requestValidator,
      IHubSpotMappingRegistry hubSpotMappingRegistry,
      IHubSpotContactSyncService hubSpotContactSyncService
    ) : base(
      topicRepository,
      topicMappingService
    ) {
      _topicMappingService      = topicMappingService;
      _reverseMappingService    = reverseTopicMappingService;
      _smptService              = smtpService;
      _requestValidator         = requestValidator;
      _hubSpotMappingRegistry   = hubSpotMappingRegistry;
      _hubSpotContactSyncService = hubSpotContactSyncService;
    }

    /*==========================================================================================================================
    | HELPER: CREATE VIEW MODEL
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Constructs a new view model based on the <typeparamref name="T"/> binding model type.
    /// </summary>
    private async Task<FormPageTopicViewModel<T>> CreateViewModel<T>(T bindingModel = null)
      where T: class, ITopicBindingModel, new() =>
        await _topicMappingService.MapAsync(
          CurrentTopic,
          new FormPageTopicViewModel<T>(bindingModel)
        ).ConfigureAwait(true) as FormPageTopicViewModel<T>;

    /*==========================================================================================================================
    | HELPER: PROCESS FORM
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Helper function to process a form postback request.
    /// </summary>
    [ValidateAntiForgeryToken]
    private async Task<IActionResult> ProcessForm<T>(
      T bindingModel,
      string requestType = ""
    ) where T: CoreContact, ITopicBindingModel, new() {

      /*------------------------------------------------------------------------------------------------------------------------
      | Validate request
      \-----------------------------------------------------------------------------------------------------------------------*/
      if (!await _requestValidator.IsValid(CurrentTopic.Key, bindingModel?.RecaptchaToken).ConfigureAwait(true)) {
        ModelState.AddModelError("reCaptcha", "This request was unsuccessful. Please contact GoldSim.");
      }

      if (!VerifyEmailDomain(bindingModel.Email, out var errorMessage)) {
        ModelState.AddModelError("Email", errorMessage);
      }

      /*------------------------------------------------------------------------------------------------------------------------
      | Validate model
      \-----------------------------------------------------------------------------------------------------------------------*/
      var viewModel = await CreateViewModel(bindingModel).ConfigureAwait(true);
      if (!ModelState.IsValid) {
        return View(viewModel);
      }

      /*------------------------------------------------------------------------------------------------------------------------
      | Optionally send internal receipt
      \-----------------------------------------------------------------------------------------------------------------------*/
      if (!viewModel.DisableEmailReceipt) {
        var subject = $"{viewModel.EmailSubject} {requestType}".Trim();
        await SendInternalReceipt(subject, viewModel.EmailRecipient, viewModel.EmailSender).ConfigureAwait(true);
      }

      /*------------------------------------------------------------------------------------------------------------------------
      | Optionally send customer receipt
      \-----------------------------------------------------------------------------------------------------------------------*/
      if (viewModel.CustomerEmail is not null && bindingModel is CoreContact coreContact) {
        await SendCustomerReceipt(viewModel.CustomerEmail, coreContact.Email, viewModel.EmailSender).ConfigureAwait(true);
      }

      /*------------------------------------------------------------------------------------------------------------------------
      | Optionally save as topic
      \-----------------------------------------------------------------------------------------------------------------------*/
      Topic savedTopic          = null;

      if (viewModel.SaveAsTopic) {
        savedTopic              = await SaveToTopic(viewModel.BindingModel).ConfigureAwait(true);
      }

      /*------------------------------------------------------------------------------------------------------------------------
      | Optionally sync to HubSpot
      \-----------------------------------------------------------------------------------------------------------------------*/
      var formIdentifier        = typeof(T).Name.Replace("BindingModel", "", StringComparison.Ordinal);

      if (_hubSpotMappingRegistry.TryGetManifest(formIdentifier, out var manifest)) {
        var hubSpotTopic        = savedTopic?? await MapToTopic(viewModel.BindingModel).ConfigureAwait(true);
        _ = await _hubSpotContactSyncService.SyncAsync(hubSpotTopic, manifest).ConfigureAwait(true);
      }

      /*------------------------------------------------------------------------------------------------------------------------
      | Redirect to configured follow-up page
      \-----------------------------------------------------------------------------------------------------------------------*/
      return RedirectToAction("Redirect", "Redirect", new { topicId = viewModel.FollowUpPage.Id, area = "" });

    }

    /*==========================================================================================================================
    | FORM: TRIAL
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Request a trial of the product.
    /// </summary>
    [HttpGet, HttpHead]
    [ValidateTopic]
    public async Task<IActionResult> TrialAsync() =>
      View(await CreateViewModel<TrialFormBindingModel>().ConfigureAwait(true));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TrialAsync(TrialFormBindingModel bindingModel) =>
      await ProcessForm(bindingModel).ConfigureAwait(true);

    /*==========================================================================================================================
    | FORM: DEMO
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Request a demonstration of the product.
    /// </summary>
    [HttpGet, HttpHead]
    [ValidateTopic]
    public async Task<IActionResult> DemoAsync() =>
      View(await CreateViewModel<DemoFormBindingModel>().ConfigureAwait(true));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DemoAsync(DemoFormBindingModel bindingModel) =>
      await ProcessForm(bindingModel).ConfigureAwait(true);

    /*==========================================================================================================================
    | FORM: QUOTE
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Request a quote for the product
    /// </summary>
    [HttpGet, HttpHead]
    [ValidateTopic]
    public async Task<IActionResult> QuoteAsync() =>
      View(await CreateViewModel<QuoteFormBindingModel>().ConfigureAwait(true));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuoteAsync(QuoteFormBindingModel bindingModel) =>
      await ProcessForm(bindingModel).ConfigureAwait(true);

    /*==========================================================================================================================
    | FORM: ACADEMIC (INSTRUCTOR)
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Request an academic license of the product for faculty.
    /// </summary>
    [HttpGet, HttpHead]
    [ValidateTopic]
    public async Task<IActionResult> InstructorAcademicAsync()
      => View(await CreateViewModel<InstructorAcademicFormBindingModel>().ConfigureAwait(true));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> InstructorAcademicAsync(InstructorAcademicFormBindingModel bindingModel) =>
      await ProcessForm(bindingModel).ConfigureAwait(true);

    /*==========================================================================================================================
    | FORM: ACADEMIC (STUDENT)
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Request an academic license of the product for faculty.
    /// </summary>
    [HttpGet, HttpHead]
    [ValidateTopic]
    public async Task<IActionResult> StudentAcademicAsync() =>
      View(await CreateViewModel<StudentAcademicFormBindingModel>().ConfigureAwait(true));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StudentAcademicAsync(StudentAcademicFormBindingModel bindingModel) =>
      await ProcessForm(bindingModel).ConfigureAwait(true);

    /*==========================================================================================================================
    | ACTION: VERIFY EMAIL
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Given an email address, ensures that it doesn't contain any of the public email domains.
    /// </summary>
    [HttpGet, HttpHead]
    public IActionResult VerifyEmail([Bind(Prefix="BindingModel.Email")] string email) =>
      VerifyEmailDomain(email, out var errorMessage)? Json(data: true) : Json(errorMessage);

    /*==========================================================================================================================
    | HELPER: VERIFY EMAIL DOMAIN
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Given an email address, determines if it uses an invalid domain. If it does, returns an error message.
    /// </summary>
    private bool VerifyEmailDomain(string email, out string errorMessage) {

      // Establish output variable
      errorMessage = null;

      // Validate input
      if (String.IsNullOrWhiteSpace(email)) {
        return true;
      }

      // Determine invalid domains
      const string lookupPath   = "Root:Configuration:Metadata:GenericEmailDomains:LookupList";
      var genericEmailDomains   = TopicRepository.Load(lookupPath)?.Children?? [];
      var invalidDomain         = genericEmailDomains.FirstOrDefault(m =>
        email.Contains(m.Title, StringComparison.OrdinalIgnoreCase)
      );

      // Set error message, if applicable
      if (invalidDomain is not null) {
        errorMessage = $"Please use an email address with an institutional domain; '@{invalidDomain.Title}' is not valid.";
      }

      // Return status
      return invalidDomain is null;

    }

    /*==========================================================================================================================
    | HELPER: SEND INTERNAL RECEIPT (ASYNC)
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Send an email to GoldSim containing all of the form values.
    /// </summary>
    private async Task SendInternalReceipt(string subject = null, string recipient = null, string sender = null) {

      /*------------------------------------------------------------------------------------------------------------------------
      | Establish variables
      \-----------------------------------------------------------------------------------------------------------------------*/
      subject                   ??= $"GoldSim.com/Forms: {CurrentTopic.Key}";
      recipient                 ??= "Software@GoldSim.com";
      sender                    ??= "Software@GoldSim.com";

      /*------------------------------------------------------------------------------------------------------------------------
      | Assemble email
      \-----------------------------------------------------------------------------------------------------------------------*/
      using var mail            = new MailMessage(new MailAddress(sender), new(recipient));

      mail.Subject              = subject;
      mail.Body                 = GetEmailBody();
      mail.IsBodyHtml           = true;

      /*------------------------------------------------------------------------------------------------------------------------
      | Send email
      \-----------------------------------------------------------------------------------------------------------------------*/
      await _smptService.SendAsync(mail).ConfigureAwait(true);

    }

    /*==========================================================================================================================
    | HELPER: SEND CUSTOMER RECEIPT (ASYNC)
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Send email to the customer containing the contents of a configured webpage.
    /// </summary>
    private async Task SendCustomerReceipt(EmailTopicViewModel webpage, string recipient, string sender = null) {

      /*------------------------------------------------------------------------------------------------------------------------
      | Establish variables
      \-----------------------------------------------------------------------------------------------------------------------*/
      var subject               = webpage.ShortTitle?? webpage.Title;
      var request               = HttpContext.Request;
      var url                   = new Uri($"{request.Scheme}://{request.Host}{webpage.WebPath}");
      sender                    ??= "Software@GoldSim.com";

      /*------------------------------------------------------------------------------------------------------------------------
      | Assemble body
      \-----------------------------------------------------------------------------------------------------------------------*/
      var response              = await _client.GetAsync(url).ConfigureAwait(true);
      var pageContents          = await response.Content.ReadAsStringAsync().ConfigureAwait(true);

      /*------------------------------------------------------------------------------------------------------------------------
      | Assemble email
      \-----------------------------------------------------------------------------------------------------------------------*/
      using var mail            = new MailMessage(new MailAddress(sender), new(recipient));

      mail.Subject              = subject;
      mail.Body                 = pageContents;
      mail.IsBodyHtml           = true;

      /*------------------------------------------------------------------------------------------------------------------------
      | Send email
      \-----------------------------------------------------------------------------------------------------------------------*/
      await _smptService.SendAsync(mail).ConfigureAwait(true);

    }

    /*==========================================================================================================================
    | HELPER: GET EMAIL BODY
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Retrieves a list of form values from the <see cref="ControllerContext"/> and returns it as an HTML string.
    /// </summary>
    private string GetEmailBody() {

      /*------------------------------------------------------------------------------------------------------------------------
      | Define variables
      \-----------------------------------------------------------------------------------------------------------------------*/
      var output = new StringBuilder();

      /*------------------------------------------------------------------------------------------------------------------------
      | Loop over form values
      \-----------------------------------------------------------------------------------------------------------------------*/
      foreach (var field in GetFormValues()) {
        var fieldName = HtmlEncoder.Default.Encode(ToTitleCase(field.Key.Replace(".", ": ", StringComparison.Ordinal)));
        var fieldValue = HtmlEncoder.Default.Encode(field.Value);
        output.Append(CultureInfo.InvariantCulture, $"<b>{fieldName}:</b> {fieldValue}<br />");
      }

      /*------------------------------------------------------------------------------------------------------------------------
      | Return form values
      \-----------------------------------------------------------------------------------------------------------------------*/
      return output.ToString();

    }

    /*==========================================================================================================================
    | HELPER: SAVE TO TOPIC
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Adds the form values to a new <see cref="Topic"/>, and saves it to the <see cref="ITopicRepository"/>.
    /// </summary>
    /// <returns>The <see cref="Topic"/> that was mapped and saved.</returns>
    private async Task<Topic> SaveToTopic(CoreContact bindingModel) {

      /*------------------------------------------------------------------------------------------------------------------------
      | Map binding model to new topic
      \-----------------------------------------------------------------------------------------------------------------------*/
      var topic                 = await MapToTopic(bindingModel).ConfigureAwait(true);

      /*------------------------------------------------------------------------------------------------------------------------
      | Validate Topic Parent
      \-----------------------------------------------------------------------------------------------------------------------*/
      const string parentKey    = "Administration:Licenses";
      const string errorMessage = $"The topic '{parentKey}' could not be found. A root topic to store forms to is required.";
      var parentTopic           = TopicRepository.Load(parentKey);

      /*------------------------------------------------------------------------------------------------------------------------
      | Set Topic values
      \-----------------------------------------------------------------------------------------------------------------------*/
      topic.Parent              = parentTopic?? throw new InvalidOperationException(errorMessage);
      topic.LastModified        = DateTime.Now;

      /*------------------------------------------------------------------------------------------------------------------------
      | Save form Topic
      \-----------------------------------------------------------------------------------------------------------------------*/
      TopicRepository.Save(topic);

      /*------------------------------------------------------------------------------------------------------------------------
      | Return topic
      \-----------------------------------------------------------------------------------------------------------------------*/
      return topic;

    }

    /*==========================================================================================================================
    | HELPER: MAP TO TOPIC
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Maps a <paramref name="bindingModel"/> to a new <see cref="Topic"/>.
    /// </summary>
    /// <remarks>
    ///   This first populating <see cref="CoreContact.ContentType"/> and <see cref="CoreContact.Key"/>, since <see cref=
    ///   "IReverseTopicMappingService"/> requires both, and neither is otherwise set on the binding model. The <see cref=
    ///   "CoreContact.Key"/> combines a timestamp with a random suffix, since submissions processed in parallel can otherwise
    ///   share a timestamp, and duplicate sibling keys prevent the topic graph from loading.
    /// </remarks>
    /// <returns>The mapped, unsaved <see cref="Topic"/>.</returns>
    private async Task<Topic> MapToTopic(CoreContact bindingModel) {

      /*------------------------------------------------------------------------------------------------------------------------
      | Establish variables
      \-----------------------------------------------------------------------------------------------------------------------*/
      var contentType           = bindingModel.GetType().Name.Replace("BindingModel", "", StringComparison.Ordinal);
      var timestamp             = DateTime.Now.ToString("yyyyMMddHHmmssffff", CultureInfo.InvariantCulture);
      var suffix                = Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture)[..8];

      bindingModel              = bindingModel with {
        ContentType             = contentType,
        Key                     = $"{contentType}_{timestamp}_{suffix}"
      };

      /*------------------------------------------------------------------------------------------------------------------------
      | Map binding model to new topic
      \-----------------------------------------------------------------------------------------------------------------------*/
      return await _reverseMappingService.MapAsync(bindingModel).ConfigureAwait(true);

    }

    /*==========================================================================================================================
    | HELPER: GET FORM VALUES
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Retrieves a list of form values from the <see cref="ControllerContext"/> and returns it as dictionary.
    /// </summary>
    /// <remarks>
    ///   Only fields that were bound to the binding model, and thus have an entry in the <see cref="ModelState"/>, are included.
    ///   This excludes any additional fields added to the request.
    /// </remarks>
    private Dictionary<string, string> GetFormValues() {

      /*------------------------------------------------------------------------------------------------------------------------
      | Check cache
      \-----------------------------------------------------------------------------------------------------------------------*/
      if (_formValues is not null) {
        return _formValues;
      }

      /*------------------------------------------------------------------------------------------------------------------------
      | Define variables
      \-----------------------------------------------------------------------------------------------------------------------*/
      _formValues = [];

      /*------------------------------------------------------------------------------------------------------------------------
      | Loop over form values
      \-----------------------------------------------------------------------------------------------------------------------*/
      foreach (var field in HttpContext.Request.Form.Keys.Where(key => key.StartsWith("BindingModel", StringComparison.OrdinalIgnoreCase))) {
        if (field.EndsWith("RecaptchaToken", StringComparison.OrdinalIgnoreCase)) {
          continue;
        }

        // Skip fields that weren't bound to the binding model
        if (!ModelState.ContainsKey(field)) {
          continue;
        }

        var fieldName = field.Replace("_", ".", StringComparison.Ordinal).Replace("BindingModel.", "", StringComparison.Ordinal);
        HttpContext.Request.Form.TryGetValue(field, out var fieldValues);
        if (fieldValues.Count > 1 && fieldValues[0] is "true") {
          fieldValues = fieldValues[0];
        }
        _formValues.Add(fieldName, fieldValues.ToString());
      }

      /*------------------------------------------------------------------------------------------------------------------------
      | Return form values
      \-----------------------------------------------------------------------------------------------------------------------*/
      return _formValues;

    }

    /*==========================================================================================================================
    | HELPER: TO TITLE CASE
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Given a string in PascalCase, will conert to Title Case.
    /// </summary>
    private static string ToTitleCase(string input) {

      if (String.IsNullOrEmpty(input)) return input;

      var sb = new StringBuilder();
      sb.Append(Char.ToUpper(input[0], CultureInfo.InvariantCulture));

      for(var i=1; i < input.Length; i++) {
        if(Char.IsUpper(input[i]) || Char.IsDigit(input[i])) sb.Append(' ');
        sb.Append(input[i]);
      }

      return sb.ToString();
    }

  } // Class
} // Namespace