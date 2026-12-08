var WarriorsGuild;
((WarriorsGuild2) => {
  class AppViewModel {
    constructor(dataModel) {
      this._CSRF_TOKEN_KEY = "X-XSRF-Token";
      this.userManager = null;
      this.getUser = () => {
        let result = null;
        this.userManager.getUser().then((user) => {
          result = user;
        });
        return result;
      };
      this.prepareAjax = (requireUser = true) => {
        return WarriorsGuild2.serviceBase.prepareAjax(requireUser);
      };
      // Private operations
      this.cleanUpLocation = () => {
        var self = this;
        window.location.hash = "";
        if (typeof history.pushState !== "undefined") {
          history.pushState("", document.title, location.pathname);
        }
      };
      // UI operations
      this.SetWarriorProfile = (warrior) => {
        if (warrior) {
          this.profileService.setWarriorProfile(warrior.id);
        }
        return true;
      };
      // UI operations
      this.TogglePreviewMode = () => {
        var self = this;
        this.profileService.togglePreviewMode(
          () => {
            window.location.reload();
          },
          (err) => {
          }
        );
      };
      var self = this;
      this.dataModel = dataModel;
      this.userManager = oidcManager;
      this.profileService = new WarriorsGuild2.ProfileService();
      this.Views = {
        Loading: {}
        // Other views are added dynamically by app.addViewModel(...).
      };
      this.view = ko.observable(this.Views.Loading);
      this.loading = ko.computed(() => {
        return self.view() === self.Views.Loading;
      });
    }
    login() {
      this.userManager.signinRedirect({ state: { user_callback_page: window.location } });
    }
    api() {
      let me = this;
      this.userManager.getUser().then(function(user) {
      });
    }
    logout() {
      this.userManager.signoutRedirect();
    }
    // Other navigateToX functions are added dynamically by app.addViewModel(...).
    // Other operations
    addViewModel(options) {
      var me = this;
      var viewItem = new options.factory(me, me.dataModel), navigator;
      me[options.name] = viewItem;
      me[options.bindingMemberName] = ko.computed(function() {
        if (!me.dataModel.getAccessToken()) {
          var fragment = WarriorsGuild2.common.getFragment();
          if (fragment.access_token) {
            window.location.hash = fragment.state != null && fragment.state != "#_=_" ? fragment.state : "";
            me.dataModel.setAccessToken(fragment.access_token);
          } else {
          }
        }
        return me[options.name];
      });
      if (typeof options.navigatorFactory !== "undefined") {
        navigator = options.navigatorFactory(this, this.dataModel);
      } else {
        navigator = function() {
          window.location.hash = options.bindingMemberName;
        };
      }
      me["navigateTo" + options.name] = navigator;
    }
    initialize() {
      Sammy().run();
    }
  }
  WarriorsGuild2.AppViewModel = AppViewModel;
  WarriorsGuild2.app = new AppViewModel(new WarriorsGuild2.AppDataModel());
})(WarriorsGuild || (WarriorsGuild = {}));
function log(...args) {
  Array.prototype.forEach.call(args, function(msg) {
    if (msg instanceof Error) {
      msg = "Error: " + msg.message;
    } else if (typeof msg !== "string") {
      msg = JSON.stringify(msg, null, 2);
    }
    console.log(msg);
  });
}
(typeof globalThis !== "undefined" ? globalThis : window).log = log;
(function __wgMerge__(g, ns) {
  g.WarriorsGuild = g.WarriorsGuild || {};
  for (var k in ns) g.WarriorsGuild[k] = ns[k];
})(typeof globalThis !== "undefined" ? globalThis : window, WarriorsGuild);
//# sourceMappingURL=app.viewmodel.js.map
