var WarriorsGuild;
((WarriorsGuild2) => {
  class InviteToTrialViewModel {
    constructor(app, dataModel) {
      this.invite = () => {
        var self = this;
        $.ajax({
          method: "post",
          url: "/api/Product/Invite?emailAddress=" + self.dataModel.emailAddress(),
          data: ko.toJSON({ EmailAddress: self.dataModel.emailAddress() }),
          contentType: "application/json; charset=utf-8",
          headers: {
            "Authorization": "Bearer " + self.app.dataModel.getAccessToken()
          },
          success: function() {
            BootstrapAlert.success({
              title: "Guardian Invited!",
              message: "The Guardian has been successfully invited"
            });
          },
          error: function(err) {
            BootstrapAlert.alert({
              title: "Invitation Failed!",
              message: "The invitation process failed" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        });
      };
      this.app = app;
      var self = this;
      this.dataModel = {
        Submitting: ko.observable(false),
        emailAddress: ko.observable("")
      };
      self.submissionResult = ko.observable("");
      app.prepareAjax();
      Sammy(function() {
        this.get("/Invite", function() {
          this.app.runRoute("get", "/invite");
        });
        this.get("/invite", function() {
        });
      });
    }
  }
  WarriorsGuild2.InviteToTrialViewModel = InviteToTrialViewModel;
})(WarriorsGuild || (WarriorsGuild = {}));
WarriorsGuild.app.addViewModel({
  name: "InviteToTrial",
  bindingMemberName: "inviteToTrial",
  factory: WarriorsGuild.InviteToTrialViewModel,
  allowUnauthorized: false
});
//# sourceMappingURL=inviteToTrial.viewmodel.js.map
