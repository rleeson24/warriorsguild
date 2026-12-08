var WarriorsGuild;
((WarriorsGuild2) => {
  class AppDataModel {
    constructor() {
      this.userInfoUrl = "/api/Profile";
      this.WarriorDropDownItems = warriorDropDownItems;
      this.selectedWarrior = ko.observable(selectedWarrior);
    }
    // Data access operations
    setAccessToken(accessToken) {
      WarriorsGuild2.serviceBase.setAccessToken(accessToken);
    }
    getAccessToken() {
      return WarriorsGuild2.serviceBase.getAccessToken();
    }
    removeAccessToken() {
      WarriorsGuild2.serviceBase.removeAccessToken();
    }
  }
  WarriorsGuild2.AppDataModel = AppDataModel;
  class Warrior {
  }
  WarriorsGuild2.Warrior = Warrior;
  class Guardian {
  }
  WarriorsGuild2.Guardian = Guardian;
  class ApplicationUser {
  }
  WarriorsGuild2.ApplicationUser = ApplicationUser;
  class ObservableUser {
    constructor() {
      this.userName = ko.observable("");
      this.firstName = ko.observable("");
      this.lastName = ko.observable("");
      this.addressLine1 = ko.observable("");
      this.addressLine2 = ko.observable("");
      this.city = ko.observable("");
      this.state = ko.observable("");
      this.postalCode = ko.observable("");
      this.phoneNumber = ko.observable("");
      this.shirtSize = ko.observable("");
      this.email = ko.observable("");
      this.id = ko.observable("");
    }
  }
  WarriorsGuild2.ObservableUser = ObservableUser;
})(WarriorsGuild || (WarriorsGuild = {}));
(function __wgMerge__(g, ns) {
  g.WarriorsGuild = g.WarriorsGuild || {};
  for (var k in ns) g.WarriorsGuild[k] = ns[k];
})(typeof globalThis !== "undefined" ? globalThis : window, WarriorsGuild);
//# sourceMappingURL=app.datamodel.js.map
