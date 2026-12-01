/*==============================================================================================================================
| Author        Ignia, LLC
| Client        GoldSim
| Project       Website
\=============================================================================================================================*/
using Braintree;
using Braintree.Exceptions;

namespace GoldSim.Web.Areas.Payments.Services {

  /*============================================================================================================================
  | CLASS: BRAINTREE CONFIGURATION
  \---------------------------------------------------------------------------------------------------------------------------*/
  /// <summary>
  ///   Provides a strongly-typed data transfer object for communication with the Braintree Payment Gateway.
  /// </summary>
  /// <remarks>
  ///   Reference: <see href="https://www.braintreepayments.com/">https://www.braintreepayments.com/</see>.
  /// </remarks>
  internal sealed class BraintreeConfiguration : IBraintreeConfiguration {

    /*==========================================================================================================================
    | PRIVATE VARIABLES
    \-------------------------------------------------------------------------------------------------------------------------*/
    private                     IBraintreeGateway               _braintreeGateway;
    private readonly            IConfiguration                  _configuration;

    /*==========================================================================================================================
    | CONSTRUCTOR
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Establishes a new instance of the <see cref="BraintreeConfiguration"/>, including any shared dependencies to be used
    ///   across instances of controllers.
    /// </summary>
    /// <param name="configuration">The application configuration, which contains the Braintree settings.</param>
    internal BraintreeConfiguration(IConfiguration configuration) {
      _configuration            = configuration;
    }

    /*==========================================================================================================================
    | CREATE GATEWAY
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Instantiates the Braintree communication gateway, utilizing the appropriate Braintree environment and API credentials.
    /// </summary>
    /// <remarks>
    ///   The Braintree environment is read from <c>Braintree:Environment</c>, and defaults to <c>production</c>. Test sites can
    ///   optionally set it to <c>sandbox</c>, along with credentials for the Braintree sandbox.
    /// </remarks>
    /// <returns>The configured Braintree payments gateway.</returns>
    /// <exception cref="ConfigurationException">
    ///   Thrown if the Braintree environment isn't supported, or if any of the API credentials are missing.
    /// </exception>
    private BraintreeGateway CreateGateway() =>
      new(
        Braintree.Environment.ParseEnvironment(GetConfigurationSetting("Environment", "production")),
        GetConfigurationSetting("MerchantId"),
        GetConfigurationSetting("PublicKey"),
        GetConfigurationSetting("PrivateKey")
      );

    /*==========================================================================================================================
    | GET GATEWAY
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <inheritdoc />
    public IBraintreeGateway GetGateway() => _braintreeGateway ??= CreateGateway();

    /*==========================================================================================================================
    | GET CONFIGURATION SETTING
    \-------------------------------------------------------------------------------------------------------------------------*/
    /// <summary>
    ///   Gets a Braintree setting from the application configuration, falling back to a default value if it isn't set.
    /// </summary>
    /// <remarks>
    ///   Settings are read from the <c>Braintree</c> section of the <see cref="IConfiguration"/> provider, which includes
    ///   environment variables and, during development, user secrets.
    /// </remarks>
    /// <param name="setting">The name of the setting within the <c>Braintree</c> section, such as <c>MerchantId</c>.</param>
    /// <param name="defaultValue">The value to return if the setting is missing or empty.</param>
    /// <returns>The configured value for the given setting.</returns>
    private string GetConfigurationSetting(string setting, string defaultValue = null) {

      /*------------------------------------------------------------------------------------------------------------------------
      | Get setting from the application configuration
      \-----------------------------------------------------------------------------------------------------------------------*/
      var value                 = _configuration[$"Braintree:{setting}"];

      /*------------------------------------------------------------------------------------------------------------------------
      | Return the configured value
      \-----------------------------------------------------------------------------------------------------------------------*/
      return String.IsNullOrEmpty(value) ? defaultValue : value;

    }

  } // Class
} // Namespace