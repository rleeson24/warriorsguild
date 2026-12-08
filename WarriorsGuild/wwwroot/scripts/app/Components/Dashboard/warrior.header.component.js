var WarriorsGuild;
((WarriorsGuild2) => {
  class WarriorHeaderViewModel {
    constructor(params) {
      this.hasAvatar = ko.observable(false);
      this.username = ko.observable("");
      this.userFullName = ko.observable("");
      this.showFavoriteData = false;
      this.favoriteVerse = ko.observable("");
      this.hobbies = ko.observable("");
      this.interestingFact = ko.observable("");
      this.favoriteMovie = ko.observable("");
      this.hasFavoriteVerse = ko.pureComputed(() => this.favoriteVerse() && this.favoriteVerse().length > 0);
      this.hasHobbies = ko.pureComputed(() => this.hobbies() && this.hobbies().length > 0);
      this.hasInterestingFact = ko.pureComputed(() => this.interestingFact() && this.interestingFact().length > 0);
      this.hasFavoriteMovie = ko.pureComputed(() => this.favoriteMovie() && this.favoriteMovie().length > 0);
      this.CompletedCrosses = ko.observableArray([]);
      this.CompletedSilverRings = ko.observableArray([]);
      this.CompletedGoldRings = ko.observableArray([]);
      this.CompletedPlatinumRings = ko.observableArray([]);
      this.avatarPath = ko.pureComputed(() => {
        return "/api/Profile/" + this.profileId + "/Avatar";
      });
      this.loadProfileData = (warriorDashboardViewModel) => {
        this.userFullName(warriorDashboardViewModel.userFullName);
        this.favoriteVerse(warriorDashboardViewModel.favoriteVerse);
        this.hobbies(warriorDashboardViewModel.hobbies);
        this.interestingFact(warriorDashboardViewModel.interestingFact);
        this.favoriteMovie(warriorDashboardViewModel.favoriteMovie);
      };
      this.getCompletedRings = () => {
        let self = this;
        this.ringService.getCompletedRings(
          this.profileId,
          (data) => {
            var silver = "Silver", gold = "Gold", platinum = "Platinum";
            $.each(data.sort((a, b) => a.name.localeCompare(b.name)), function(i, v) {
              var oRing = ko.mapping.fromJS(v, self.koMapperConfiguration, new WarriorsGuild2.ObservableRing());
              switch (v.type) {
                case silver:
                  self.CompletedSilverRings.push(oRing);
                  break;
                case gold:
                  self.CompletedGoldRings.push(oRing);
                  break;
                case platinum:
                  self.CompletedPlatinumRings.push(oRing);
                  break;
              }
            });
          },
          (err) => {
            var errMessage = WarriorsGuild2.ParseResponseError(err);
            if (errMessage > "") {
              BootstrapAlert.alert({
                title: "Retrieve Failure!",
                message: errMessage
              });
            } else {
              BootstrapAlert.alert({
                title: "Retrieve Failure!",
                message: "A problem has been occurred retrieving completed rings"
              });
            }
          }
        );
      };
      this.getCompletedCrosses = () => {
        let self = this;
        this.crossService.getCompletedCrossesForUser(
          this.profileId,
          (data) => {
            $.each(data.sort((a, b) => a.name.localeCompare(b.name)), function(i, v) {
              var oCross = ko.mapping.fromJS(v, self.koMapperConfiguration, new WarriorsGuild2.ObservableCross());
              self.CompletedCrosses.push(oCross);
            });
          },
          (err) => {
            var errMessage = WarriorsGuild2.ParseResponseError(err);
            if (errMessage > "") {
              BootstrapAlert.alert({
                title: "Retrieve Failure!",
                message: errMessage
              });
            } else {
              BootstrapAlert.alert({
                title: "Retrieve Failure!",
                message: "A problem has been occurred retrieving completed crosses"
              });
            }
          }
        );
      };
      this.koMapperConfiguration = /* @__PURE__ */ (() => {
        var self = this;
        return {
          "completed": {
            update: function(options) {
              return WarriorsGuild2.DateConversion.convertStringToNullableDate(options.data);
            }
          },
          "confirmed": {
            update: function(options) {
              return WarriorsGuild2.DateConversion.convertStringToNullableDate(options.data);
            }
          },
          "imageUploaded": {
            update: function(options) {
              return WarriorsGuild2.DateConversion.convertStringToNullableDate(options.data);
            }
          },
          "guideUploaded": {
            update: function(options) {
              return WarriorsGuild2.DateConversion.convertStringToNullableDate(options.data);
            }
          },
          "warriorCompletedTs": {
            update: function(options) {
              return WarriorsGuild2.DateConversion.convertStringToNullableDate(options.data);
            }
          },
          "guardianReviewedTs": {
            update: function(options) {
              return WarriorsGuild2.DateConversion.convertStringToNullableDate(options.data);
            }
          },
          "guardianApprovedTs": {
            update: function(options) {
              return WarriorsGuild2.DateConversion.convertStringToNullableDate(options.data);
            }
          },
          "requirements": {
            create: function(options) {
              return ko.mapping.fromJS(options.data, {}, new WarriorsGuild2.ObservableRankRequirement());
            }
          }
        };
      })();
      this.crossService = new WarriorsGuild2.CrossService();
      this.showFavoriteData = params.showFavoriteData;
      this.profileId = params.userId;
      this.rank = params.rankDetail;
      this.ringService = new WarriorsGuild2.RingService();
      this.profileService = new WarriorsGuild2.ProfileService();
      this.profileService.retrieveProfileData(this.profileId, this.loadProfileData);
      this.getCompletedRings();
      this.getCompletedCrosses();
    }
  }
  WarriorsGuild2.WarriorHeaderViewModel = WarriorHeaderViewModel;
})(WarriorsGuild || (WarriorsGuild = {}));
ko.components.register("warior-header", {
  viewModel: WarriorsGuild.WarriorHeaderViewModel,
  template: `<div class="row">
                    <div class="col-md-offset-3 col-md-5 col-lg-4">
                        <div class="photo-and-rank">
                            <div class="user-photo">
                                <!-- ko if: $component.hasAvatar() -->
                                <img data-bind="attr: { src: $component.avatarPath() }" style="margin-top: -50px; width: 160px; height: 160px; border-radius: 50%">
                                <!-- /ko -->
                                <!-- ko if: !$component.hasAvatar() -->
                                <span data-bind="text: $component.username"></span>
                                <!-- /ko -->
                            </div>
                            <!-- ko with: rank() -->
                            <div class="current-rank">
                                <h4 data-bind="text: name() || 'Unranked'">Rank</h4>
                                <div class="imgDiv">
                                    <img data-bind="attr: { src: imgSrcAttr(), title: description() }" alt="goal-image" src="/images/logo/Warriors-Guild-icon-sm.png" />
                                </div>
                                <h4 data-bind="text: $component.UserFullName">Warrior Name</h4>
                            </div>
                            <div class="sub-ranks">
                                <div>
                                    <img title="Apprentice" alt="Apprentice" data-bind="attr: { src: percentComplete() >= 33 ? '/images/apprentice01.png' : '/images/gray01.png', alt: 'Apprentice' + (percentComplete() == 100 ? '' : ' - Not Achieved') }" src="/images/gray01.png" />
                                    <img title="Journeyman" alt="Journeyman" data-bind="attr: { src: percentComplete() >= 66 ? '/images/journeyman01.png' : '/images/gray01.png', alt: 'Journeyman' + (percentComplete() == 100 ? '' : ' - Not Achieved') }" src="/images/gray01.png" />
                                    <img title="Master" alt="Master" data-bind="attr: { src: percentComplete() === 100 ? '/images/master01.png' : '/images/gray01.png', alt: 'Master' + (percentComplete() == 100 ? '' : ' - Not Achieved') }" src="/images/gray01.png" />
                                </div>
                            </div>
                            <!-- /ko -->
                        </div>
                    </div>
                    
                </div>`
});
//# sourceMappingURL=warrior.header.component.js.map
