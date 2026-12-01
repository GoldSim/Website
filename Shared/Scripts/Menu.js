/*==============================================================================================================================
| Author        Ignia, LLC
| Client        GoldSim
| Project       Website
\=============================================================================================================================*/

/**
 * (GOLDSIM WEB) MENU SCRIPTS
 * @file Defines functionality associated with the primary (desktop) navigation menu, the (mobile) hamburger menu, or the
 * (mobile) page-level navigation on the GoldSim website.
 * @namespace goldSimWeb
 */
;(function(window, document, goldSimWeb, $, undefined) {
  'use strict';

  /*============================================================================================================================
  | JQUERY: WIRE UP ACTIONS
  \---------------------------------------------------------------------------------------------------------------------------*/
  $(document).ready(function () {

    /**
     * Work around need to double-click primary navigation parent links on touchscreen devices
     */
    $('.is-dropdown-submenu-parent > a').on('click touchend', function(e) {
      var
        $clickedLink            = $(this),
        linkHref                = $clickedLink.attr('href');
      window.location           = linkHref;
    });

    /**
     * Handle page-level navigation changes for small screens
     */
    $('#PageNavigationSmallScreen select').change(function() {
      var newUrl                = new URL($(this).val(), window.location.href);

      // Only navigate to web addresses, never script URLs
      if (newUrl.protocol === 'http:' || newUrl.protocol === 'https:') {
        window.location.href    = newUrl.href;
      }
    });

    /**
     * Add custom click tracking events
     */
    $('nav.primary a').on('click', function (e) {
      var indentLevel = $(this).data('indent-level');
      var targetUrl = $(this).attr('href');
      if (targetUrl !== '#') {
        trackEvent(
          this,
          'Navigation',
          'Click',
          `Tier ${indentLevel}: ${targetUrl}`
        );
      }
    });

  });

}(window, document, window.goldSimWeb = window.goldSimWeb || {}, jQuery));