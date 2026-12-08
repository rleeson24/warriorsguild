var WarriorsGuild;
((WarriorsGuild2) => {
  class IntroViewModel {
    constructor(app) {
      this.introScroll = (vm, event) => {
        let myDiv = event.currentTarget;
        if (myDiv.offsetHeight + myDiv.scrollTop >= myDiv.scrollHeight) {
          this.dataModel.introScrolledToBottom(true);
        }
      };
      this.signCovenant = () => {
        var self = this;
        self.dataModel.Submitting(true);
        $.ajax({
          method: "post",
          url: `/api/warrior/signcovenant`,
          contentType: "application/json; charset=utf-8",
          data: '"' + self.dataModel.typedName + '"',
          headers: {
            "Authorization": "Bearer " + self.app.dataModel.getAccessToken()
          },
          success: function() {
            window.location.assign("/");
          },
          error: function(err) {
            self.dataModel.Submitting(false);
            BootstrapAlert.alert({
              title: "Signing Failed!",
              message: "Signing covenant failed" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        });
      };
      this.confirmVideoWatched = () => {
        var self = this;
        document.getElementById("btnContinue").disabled = true;
        $.ajax({
          method: "post",
          url: `/api/guardian/confirmVideoWatched`,
          contentType: "application/json; charset=utf-8",
          headers: {
            "Authorization": "Bearer " + self.app.dataModel.getAccessToken()
          },
          success: function() {
            window.location.assign("/");
          },
          error: function(err) {
            document.getElementById("btnContinue").disabled = false;
            BootstrapAlert.alert({
              title: "Confirmation Failed!",
              message: "Failed to confirm watching of video" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        });
      };
      this.app = app;
      var self = this;
      this.dataModel = {
        typedName: ko.observable(),
        introScrolledToBottom: ko.observable(),
        signEnabled: ko.pureComputed(() => {
          return this.dataModel.introScrolledToBottom() && this.dataModel.typedName() > "";
        }),
        Submitting: ko.observable(false)
      };
      app.prepareAjax();
      Sammy(function() {
        this.get("", function(routeParams) {
        });
      });
    }
  }
  WarriorsGuild2.IntroViewModel = IntroViewModel;
})(WarriorsGuild || (WarriorsGuild = {}));
WarriorsGuild.app.addViewModel({
  name: "Intro",
  bindingMemberName: "intro",
  factory: WarriorsGuild.IntroViewModel
});
//# sourceMappingURL=intro.viewmodel.js.map
