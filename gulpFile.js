/*==============================================================================================================================
| Author        Ignia, LLC
| Client        GoldSim
| Project       Website
\=============================================================================================================================*/

/*==============================================================================================================================
| DEPENDENCIES
\-----------------------------------------------------------------------------------------------------------------------------*/
const   {src, dest, parallel}   = require('gulp');

const   concat                  = require('gulp-concat');

const   sass                    = require('gulp-sass')(require('sass')),
        postCss                 = require("gulp-postcss"),
        autoPrefixer            = require("autoprefixer"),
        cssNano                 = require("cssnano"),
        terser                  = require('gulp-terser');

/*==============================================================================================================================
| VARIABLES
\-----------------------------------------------------------------------------------------------------------------------------*/
var     environment             = 'development',
        outputDir               = 'wwwroot',
        isProduction            = false;

/*==============================================================================================================================
| SOURCE FILE PATHS
>-------------------------------------------------------------------------------------------------------------------------------
| Paths to files referenced in the build process. Path names may use any "magic" glob characters, as documented at
| https://github.com/isaacs/node-glob.
>-------------------------------------------------------------------------------------------------------------------------------
| ### NOTE: JJC021715: These paths are only intended for source files. Destination files will not use glob "magic", and will
| be conditional based on the outputDir. As a result, they will likely be hardcoded into each task's dest() method.
\-----------------------------------------------------------------------------------------------------------------------------*/
const files = {
  scss                          : [ 'Shared/Styles/**/*.scss',
                                    'Shared/Styles/**/!*.scss'
                                  ],
  js                            : 'Shared/Scripts/*.js',
  jsViews                       : 'Shared/Scripts/Views/**/*.js'
}

/*==============================================================================================================================
| DEPENDENCIES
>-------------------------------------------------------------------------------------------------------------------------------
| Paths to third-party dependencies that need to by copies into the project. This is exclusively for pre-compiled client-side
| files, such as JavaScript (excluding TypeScript), CSS (excluding SCSS), images, and the occasional font.
\-----------------------------------------------------------------------------------------------------------------------------*/
const dependencies = {
  'Scripts': {
    'DashJS'                    : 'node_modules/dashjs/dist/modern/umd/dash.mediaplayer.*',
    'DataTables'                : 'node_modules/datatables.net/js/dataTables.min.js',
    'jQuery'                    : 'node_modules/jquery/dist/*.*',
    'jQueryValidation'          : 'node_modules/jquery-validation/dist/jquery.validate.min.js',
    'jQueryValidationUnobtrusive': 'node_modules/jquery-validation-unobtrusive/dist/jquery.validate.unobtrusive.min.js',
    'MathJax'                   : [
                                    'node_modules/mathjax/es5/**',
                                    '!node_modules/mathjax/es5/{core,latest,loader,node-main,startup}.js',
                                    '!node_modules/mathjax/es5/{mml-chtml,mml-svg,tex-mml-chtml,tex-mml-svg}.js',
                                    '!node_modules/mathjax/es5/{tex-chtml-full,tex-chtml-full-speech,tex-svg,tex-svg-full}.js'
                                  ],
    'OwlCarousel'               : 'node_modules/owl.carousel/dist/*.js',
    'ZURB'                      : 'node_modules/foundation-sites/dist/js/**/*.min.*',
  },
  'Styles': {
    'DataTables'                : 'node_modules/datatables.net-dt/css/dataTables.dataTables.min.css',
    'OwlCarousel'               : 'node_modules/owl.carousel/dist/assets/*.*'
  },
  'Fonts': {
   'FontAwesome'                : 'node_modules/@fortawesome/fontawesome-free/webfonts/*'
  }
}

/*==============================================================================================================================
| SET ENVIRONMENT
>-------------------------------------------------------------------------------------------------------------------------------
| Looks for an environment variable and conditionally set local context accordingly.
\-----------------------------------------------------------------------------------------------------------------------------*/
environment                     = process.env.BUILD_ENVIRONMENT || environment;

// Environment: Development
if (environment === 'development') {
  isProduction                  = false;
}

// Environment: Production
else {
  isProduction                  = true;
}

/*==============================================================================================================================
| TASK: SCSS
>-------------------------------------------------------------------------------------------------------------------------------
| Compiles the SCSS files, including views, and moves them to the build directory.
\-----------------------------------------------------------------------------------------------------------------------------*/
function scssTask() {
  return src(files.scss, { base: 'Shared/Styles', sourcemaps: true })
    //.pipe(autoPrefixer({ browsers: ['last 2 versions', 'safari 5', 'ie 8', 'ie 9', 'opera 12.1', 'ios 6', 'android 4'] }))
    //.pipe(sassUnicode())
    .pipe(sass({
      loadPaths: [
        './Shared/Styles',
        './node_modules',
        './node_modules/foundation-sites/scss',
        './node_modules/@fortawesome'
      ]
    }))
    .on("error", sass.logError)
    .pipe(postCss([
      autoPrefixer(),
      cssNano()
    ]))
    .pipe(dest(`${outputDir}/Shared/Styles/`, { sourcemaps: '.' }));
}

/*==============================================================================================================================
| TASK: JAVASCRIPT FILES
>-------------------------------------------------------------------------------------------------------------------------------
| Minimizes JavaScript files as part of production process.
\-----------------------------------------------------------------------------------------------------------------------------*/
function jsTask() {
  return src(files.js, { base: 'Shared/Scripts', sourcemaps: true })
    .pipe(concat('Scripts.js'))
    .pipe(terser())
    .pipe(dest(`${outputDir}/Shared/Scripts/`, { sourcemaps: '.' }));
}

/*==============================================================================================================================
| TASK: JAVASCRIPT VIEWS
>-------------------------------------------------------------------------------------------------------------------------------
| Minimizes JavaScript files associated with views as part of production process.
\-----------------------------------------------------------------------------------------------------------------------------*/
function jsViewsTask() {
  return src(files.jsViews, { sourcemaps: true })
    .pipe(terser())
    .pipe(dest(`${outputDir}/Shared/Scripts/Views/`, { sourcemaps: '.' }));
}

/*==============================================================================================================================
| TASK: DEPENDENCIES
>-------------------------------------------------------------------------------------------------------------------------------
| Copies static dependencies from their source folders and into their appropriate build folders.
\-----------------------------------------------------------------------------------------------------------------------------*/
function dependenciesTask(done) {
  console.log("Beginning dependencies task");
  var copyTasks = [];
  for (var contentType in dependencies) {
    for (var dependency in dependencies[contentType]) {
      copyTasks.push(
        copyDependency(contentType, dependency)
      );
    }
  }
  return parallel(...copyTasks)(done);
}

function copyDependency(contentType, dependency) {
  return function() {
    return src(dependencies[contentType][dependency], { encoding: false })
      .pipe(dest(outputDir.concat('/Shared/', contentType, '/Vendor/', dependency)));
  };
}

/*==============================================================================================================================
| EXPORT TASKS
>-------------------------------------------------------------------------------------------------------------------------------
| Exports the above defined tasks for use by gulp.
\-----------------------------------------------------------------------------------------------------------------------------*/
exports.scss                    = scssTask;
exports.dependencies            = dependenciesTask;
exports.js                      = parallel(jsTask, jsViewsTask);

/*==============================================================================================================================
| TASK: BUILD
>-------------------------------------------------------------------------------------------------------------------------------
| Composite task that will call all build-related tasks.
\-----------------------------------------------------------------------------------------------------------------------------*/
exports.build = parallel(scssTask, dependenciesTask, jsTask, jsViewsTask);

/*==============================================================================================================================
| TASK: DEFAULT
>-------------------------------------------------------------------------------------------------------------------------------
| The default task when Gulp runs, assuming no task is specified. Assuming the environment variable isn't explicitly defined
| otherwise, will run on development-oriented tasks.
\-----------------------------------------------------------------------------------------------------------------------------*/
exports.default = parallel(scssTask, dependenciesTask, jsTask, jsViewsTask);