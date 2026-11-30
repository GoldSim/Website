/*==============================================================================================================================
| Author        Ignia, LLC
| Client        GoldSim
| Project       Website
\=============================================================================================================================*/
/*
Copyright (c) 2003-2010, CKSource - Frederico Knabben. All rights reserved.
For licensing, see LICENSE.html or http://ckeditor.com/license
*/

/*==============================================================================================================================
| METHOD: EDITOR CONFIG
\-----------------------------------------------------------------------------------------------------------------------------*/
/**
 * Provides configuration settings for CKEditor.
 */
CKEDITOR.plugins.addExternal('mathjax', 'https://cdn.ckeditor.com/4.14.0/standard-all/plugins/mathjax/', 'plugin.js');

CKEDITOR.editorConfig = function(config) {
  config.removePlugins          = 'autosave';
  config.allowedContent         = true;
  config.baseHref               = '/';
  config.skin                   = 'moono-lisa';
  config.versionCheck           = false;
  config.resize_maxWidth        = '800';
  config.fillEmptyBlocks        = false;
  config.shiftEnterMode         = CKEDITOR.ENTER_BR;
  config.contentsCss            = '/Shared/Styles/Views/CkEditor.css';
  config.disableNativeSpellChecker = false;
  config.extraPlugins           = 'mathjax';
  config.mathJaxLib             = '//cdnjs.cloudflare.com/ajax/libs/mathjax/2.7.4/MathJax.js?config=TeX-AMS_HTML';
  config.toolbar                = [
    {
      name                      : 'document',
      items                     : ['Source']
    },
    {
      name                      : 'clipboard',
      items                     : ['Undo', 'Redo', '-', 'Cut', 'Copy', 'Paste']
    },
    {
      name                      : 'blocks',
      items                     : ['ShowBlocks', 'RemoveFormat']
    },
    {
      name                      : 'links',
      items                     : ['Link', 'Unlink', 'Anchor']
    },
    {
      name                      : 'insert',
      items                     : ['Image', 'Table', 'HorizontalRule', 'SpecialChar']
    },
    '/',
    {
      name                      : 'styles',
      items                     : ['Format', 'Styles']
    },
    {
      name                      : 'basicstyles',
      items                     : ['Bold', 'Italic', 'Strike', 'Subscript', 'Superscript']
    },
    {
      name                      : 'position',
      items                     : ['JustifyLeft', 'JustifyCenter', 'JustifyRight']
    },
    {
      name                      : 'paragraph',
      items                     : ['NumberedList', 'BulletedList', 'Outdent', 'Indent', '-', 'Blockquote']
    },
    {
      name                      : 'tools',
      items                     : ['Find', 'Replace', 'SelectAll', 'Maximize']
    }
  ];
  config.toolbarCanCollapse     = true;
  config.stylesCombo_stylesSet  = 'OnTopicStyleSet:/Shared/Scripts/Views/CkEditor/StylesSet.js';
  config.bodyClass              = 'editor';
};

/*==============================================================================================================================
| METHOD: INSTANCE READY
\-----------------------------------------------------------------------------------------------------------------------------*/
/**
 * Provides late binding rules to initialize once the editor instance is ready.
 */
CKEDITOR.on('instanceReady', function (ev) {
  var blockTags                 = ['div', 'h1', 'h2', 'h3', 'h4', 'h5', 'h6', 'p', 'pre', 'ul', 'ol', 'li', 'br'];
  var rules                     = {
    indent                      : false,
    breakBeforeOpen             : false,
    breakAfterOpen              : false,
    breakBeforeClose            : false,
    breakAfterClose             : true
  };
  for (var i = 0; i < blockTags.length; i++) {
    ev.editor.dataProcessor.writer.setRules(blockTags[i], rules);
  }
});
