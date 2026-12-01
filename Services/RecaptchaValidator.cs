/*==============================================================================================================================
| Author        Ignia, LLC
| Client        GoldSim
| Project       Website
\=============================================================================================================================*/
using System.Net;
using System.Text.Json;
using GoldSim.Web.Models.Components;

namespace GoldSim.Web.Services {

  /*============================================================================================================================
  | CLASS: RECAPTCHA (REQUEST VALIDATOR)
  \---------------------------------------------------------------------------------------------------------------------------*/
  /// <summary>
  ///   Validates that a given request is from a human.
  /// </summary>
  internal sealed class RecaptchaValidator : IRequestValidator {

    /*==========================================================================================================================
    | PRIVATE VARIABLES
    \-------------------------------------------------------------------------------------------------------------------------*/
    private readonly            string                          _secret;
    private readonly            string                          _serviceUrl;

    //### TODO JJC20260918: Switch to a named client resolved via IHttpClientFactory once the site adopts .NET's DI container.
    // For now, this follows the same long-lived, manually constructed HttpClient pattern already used elsewhere, since the
    // controller activator that constructs this service runs before the DI container is built.
    private static readonly     HttpClient                      _client                         = new();
    private static readonly     JsonSerializerOptions           _options                        = new() {
      PropertyNameCaseInsensitive = true
    };

    /*==========================================================================================================================
    | CONSTRUCTOR
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Initializes a new instance of the <see cref="RecaptchaValidator"/> with necessary dependencies.
    /// </summary>
    /// <returns>A new instance of the <see cref="RecaptchaValidator"/>.</returns>
    internal RecaptchaValidator(string secret) {
      _secret                   = secret?? throw new ArgumentNullException(nameof(secret));
      _serviceUrl               = "https://www.google.com/recaptcha/api/siteverify";
    }

    /*==========================================================================================================================
    | IS VALID?
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Determines that the request is valid, given a <paramref name="requestToken"/>.
    /// </summary>
    public async Task<bool> IsValid(string requestType, string requestToken) {

      /*------------------------------------------------------------------------------------------------------------------------
      | Validate input
      \-----------------------------------------------------------------------------------------------------------------------*/
      if (String.IsNullOrEmpty(requestToken)) {
        return false;
      }

      /*------------------------------------------------------------------------------------------------------------------------
      | Retrieve value
      >-------------------------------------------------------------------------------------------------------------------------
      | The secret and token are sent as form data, instead of in the query string, so they aren't recorded as part of the URL
      | in e.g. logs or telemetry.
      \-----------------------------------------------------------------------------------------------------------------------*/
      using var content         = new FormUrlEncodedContent([
        new("secret", _secret),
        new("response", requestToken)
      ]);
      var httpResponse          = await _client.PostAsync(new Uri(_serviceUrl), content).ConfigureAwait(true);

      /*------------------------------------------------------------------------------------------------------------------------
      | Validate response
      \-----------------------------------------------------------------------------------------------------------------------*/
      if (httpResponse.StatusCode != HttpStatusCode.OK) {
        return false;
      }

      /*------------------------------------------------------------------------------------------------------------------------
      | Validate score
      \-----------------------------------------------------------------------------------------------------------------------*/
      var jsonResponse          = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(true);
      var recaptchaResponse     = JsonSerializer.Deserialize<RecaptchaResponse>(jsonResponse, _options);

      /*------------------------------------------------------------------------------------------------------------------------
      | Validate response
      \-----------------------------------------------------------------------------------------------------------------------*/
      return
        recaptchaResponse.Success &&
        recaptchaResponse.Score >= 0.5 &&
        recaptchaResponse.Action.Equals(requestType, StringComparison.Ordinal);

    }

  } // Class
} // Namespace