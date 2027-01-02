/*==============================================================================================================================
| Author        Ignia, LLC
| Client        GoldSim
| Project       Website
\=============================================================================================================================*/

/*==============================================================================================================================
| DEPENDENCIES
\-----------------------------------------------------------------------------------------------------------------------------*/
import js from '@eslint/js';
import globals from 'globals';

/*==============================================================================================================================
| CONFIGURATION
>-------------------------------------------------------------------------------------------------------------------------------
| Lints the site's own client-side scripts, which are loaded directly by the browser as classic scripts, rather than modules,
| and depend on third-party libraries, such as jQuery and Foundation, as globals. Run via `npm run lint`.
>-------------------------------------------------------------------------------------------------------------------------------
| ### NOTE: The scripts wrap their code in closures that accept an `undefined` parameter, guaranteeing its value, and define
| top-level functions that are intentionally shared as globals, such as `trackEvent()` and `confirmDelete()`. Neither is
| reported. Unused arguments, such as `event`, are also permitted, since they document callback signatures.
\-----------------------------------------------------------------------------------------------------------------------------*/
export default [
  {
    files                       : ['Shared/Scripts/**/*.js'],
    languageOptions             : {
      ecmaVersion               : 'latest',
      sourceType                : 'script',
      globals                   : {
        ...globals.browser,
        ...globals.jquery,
        CKEDITOR                : 'readonly',
        dashjs                  : 'readonly',
        Foundation              : 'readonly',
        ga                      : 'readonly',
        gtag                    : 'readonly'
      }
    },
    rules                       : {
      ...js.configs.recommended.rules,
      'no-shadow-restricted-names': 'off',
      'no-unused-vars'          : ['error', { vars: 'local', args: 'none' }]
    }
  },
  {
    files                       : ['Shared/Scripts/Menu.js'],
    languageOptions             : {
      globals                   : {
        trackEvent              : 'readonly'
      }
    }
  }
];