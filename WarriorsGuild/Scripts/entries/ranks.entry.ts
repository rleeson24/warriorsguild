/**
 * Ranks bundle entry - imports in dependency order.
 * jquery, ko loaded by layout. sammy, jqueryui, jquery.form bundled here from wwwroot/lib.
 */
import '../main.js';
import '../../wwwroot/lib/sammy.js/sammy.min.js';
import '../../wwwroot/lib/jqueryui/jquery-ui.min.js';
import '../../wwwroot/lib/jquery.form/jquery.form.min.js';
import '../app/common';
import '../app/Utilities/ImageManager';
import '../app/Utilities/BaseService';
import '../app/Utilities/dateConversion';
import '../app/app.datamodel';
import '../app/Services/profile.service';
import '../app/app.viewmodel';
import '../app/ranks.datamodels';
import '../app/rings.datamodels';
import '../app/crosses.datamodels';
import '../app/Services/rank.service';
import '../app/Services/ring.service';
import '../app/Services/cross.service';
import '../app/ranks.viewmodel';
import '../app/Components/Other/customCheckbox.component';
import '../app/_run';
