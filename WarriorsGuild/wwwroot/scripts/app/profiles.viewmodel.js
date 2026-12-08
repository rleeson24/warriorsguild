var WarriorsGuild;
((WarriorsGuild2) => {
  class ProfilesViewModel {
    constructor(app) {
      this.registerNewUser = () => {
        var self = this;
        $.ajax({
          method: "get",
          url: "/api/guardian/CanAddWarrior",
          contentType: "application/json; charset=utf-8",
          headers: {
            "Authorization": "Bearer " + self.app.dataModel.getAccessToken()
          },
          success: function(data) {
            if (data) {
              window.location.assign(self.dataModel.RegistrationUrl);
            } else {
              BootstrapAlert.warning({
                title: "Insufficient Subscription",
                message: "You must update your subscription to add additional Warriors"
              });
            }
          },
          error: function(jqXHR) {
            BootstrapAlert.alert({
              title: "Unexpected error",
              message: "You must update your subscription to add additional Warriors"
            });
          }
        });
      };
      this.app = app;
      var self = this;
      this.dataModel = {
        MeUrl: profileUrls.meUrl,
        RegistrationUrl: profileUrls.registrationUrl,
        AvatarUploadUrl: profileUrls.avatarUploadUrl,
        GetAvatarUrl: profileUrls.getAvatarUrl,
        me: new WarriorsGuild2.ObservableUser(),
        ChildUsers: ko.observableArray([])
      };
      app.prepareAjax();
      Sammy(function() {
        this.get("#manageProfiles", function() {
          $.ajax({
            method: "get",
            url: self.dataModel.MeUrl,
            contentType: "application/json; charset=utf-8",
            headers: {
              "Authorization": "Bearer " + app.dataModel.getAccessToken()
            },
            success: function(data) {
              self.dataModel.me.id(data.me.id);
              self.dataModel.me.firstName(data.me.firstName);
              self.dataModel.me.lastName(data.me.lastName);
              self.dataModel.me.addressLine1(data.me.addressLine1);
              self.dataModel.me.addressLine2(data.me.addressLine2);
              self.dataModel.me.city(data.me.city);
              self.dataModel.me.state(data.me.state);
              self.dataModel.me.postalCode(data.me.postalCode);
              self.dataModel.me.phoneNumber(data.me.phoneNumber);
              self.dataModel.me.shirtSize(data.me.shirtSize);
              self.dataModel.me.email(data.me.email);
              self.dataModel.me.userName(data.me.userName);
              $.each(data.childUsers, function(i, d) {
                self.dataModel.ChildUsers.push(d);
              });
            }
          });
        });
        this.post("", function() {
          return true;
        });
        this.get("/Manage/ManageProfiles", function() {
          this.app.runRoute("get", "#manageProfiles");
        });
      });
    }
  }
  WarriorsGuild2.ProfilesViewModel = ProfilesViewModel;
  class ManageProfilesModel {
  }
})(WarriorsGuild || (WarriorsGuild = {}));
WarriorsGuild.app.addViewModel({
  name: "Profiles",
  bindingMemberName: "profile",
  factory: WarriorsGuild.ProfilesViewModel
});
//# sourceMappingURL=profiles.viewmodel.js.map
