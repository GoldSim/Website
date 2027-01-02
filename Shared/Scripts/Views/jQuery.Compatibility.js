/*==============================================================================================================================
| Author        Ignia, LLC
| Client        GoldSim
| Project       Website
\=============================================================================================================================*/

/**
 * JQUERY: COMPATIBILITY
 * @file jQuery 4 removed a number of deprecated utility functions that some of the site's third-party plugins still depend on.
 * Neither plugin has a release that supports jQuery 4, so this restores minimal implementations of each function, matching
 * their jQuery 3 behavior for the values the plugins pass to them. They're only defined if jQuery doesn't already provide them.
 * This must be loaded after jQuery, and before any of those plugins are initialized. Each function notes the plugin that needs
 * it, so it can be removed once that plugin is updated or replaced.
 */
;(function(window, document, $, undefined) {

  /*============================================================================================================================
  | JQUERY: TYPE
  \---------------------------------------------------------------------------------------------------------------------------*/
  /**
   * Determines the internal JavaScript type of an object, such as `string`, `array`, or `null`. This is required by Owl
   * Carousel 2.3.4.
   * @param {*} object - The object to evaluate.
   * @returns {String} - The lowercase name of the object's type.
   */
  if (typeof $.type !== 'function') {
    $.type = function(object) {

      /*------------------------------------------------------------------------------------------------------------------------
      | Handle null and undefined
      \-----------------------------------------------------------------------------------------------------------------------*/
      if (object == null) {
        return String(object);
      }

      /*------------------------------------------------------------------------------------------------------------------------
      | Handle primitives and objects
      \-----------------------------------------------------------------------------------------------------------------------*/
      if (typeof object === 'object' || typeof object === 'function') {
        return Object.prototype.toString.call(object).slice(8, -1).toLowerCase();
      }
      return typeof object;

    };
  }

  /*============================================================================================================================
  | JQUERY: CAMEL CASE
  \---------------------------------------------------------------------------------------------------------------------------*/
  /**
   * Converts a dashed string, such as `on-changed-owl`, to camel case, such as `onChangedOwl`. This is required by Owl
   * Carousel 2.3.4.
   * @param {String} value - The dashed string to convert.
   * @returns {String} - The camel cased string.
   */
  if (typeof $.camelCase !== 'function') {
    $.camelCase = function(value) {
      return value.replace(/^-ms-/, 'ms-').replace(/-([a-z])/g, function(match, letter) {
        return letter.toUpperCase();
      });
    };
  }

  /*============================================================================================================================
  | JQUERY: IS FUNCTION
  \---------------------------------------------------------------------------------------------------------------------------*/
  /**
   * Determines whether an object is a function. This is required by jQuery Validation Unobtrusive 4.0.0.
   * @param {*} object - The object to evaluate.
   * @returns {Boolean} - True if the object is a function.
   */
  if (typeof $.isFunction !== 'function') {
    $.isFunction = function(object) {
      return typeof object === 'function';
    };
  }

  /*============================================================================================================================
  | JQUERY: PARSE JSON
  \---------------------------------------------------------------------------------------------------------------------------*/
  /**
   * Parses a JSON string, such as the `true` or `false` value of a `data-valmsg-replace` attribute. This is required by jQuery
   * Validation Unobtrusive 4.0.0.
   * @param {String} value - The JSON string to parse.
   * @returns {*} - The parsed value.
   */
  if (typeof $.parseJSON !== 'function') {
    $.parseJSON = function(value) {
      return JSON.parse(String(value));
    };
  }

}(window, document, jQuery));