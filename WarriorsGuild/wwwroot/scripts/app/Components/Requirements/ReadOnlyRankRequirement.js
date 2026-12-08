var WarriorsGuild;
((WarriorsGuild2) => {
  class ReadOnlyRankRequirementViewModel {
    constructor(params) {
      // 'params' is an object whose key/value pairs are the parameters
      // passed from the component binding or custom element.
      this.actionToCompleteHtml = ko.computed(() => {
        return `${this.requirement.actionToCompleteLinked()}${this.requirement.optional() ? " (Optional)" : ""}`;
      });
      this.isOutOfReach = ko.computed(() => {
        return userIsWarrior && !this.requirement.warriorCompleted() && (this.rank.requestPromotionEnabled() || this.rank.pendingApproval());
      });
      this.guardianReviewed = ko.computed(() => this.requirement.guardianReviewed());
      this.warriorCompleted = ko.computed(() => this.requirement.warriorCompleted());
      this.completionSummaryText = ko.computed(() => this.requirement.completionSummaryText());
      this.requireRing = ko.computed(() => this.requirement.requireRing());
      this.savedRings = ko.computed(() => this.requirement.savedRings());
      this.requireCross = ko.computed(() => this.requirement.requireCross());
      this.requireAttachment = ko.computed(() => this.requirement.requireAttachment());
      this.downloadProofOfCompletionFile = (data) => {
        WarriorsGuild2.serviceBase.get({
          url: `/api/rankstatus/ProofOfCompletion/OneUseFileKey/${data.id}`,
          contentType: "application/json; charset=utf-8",
          success: function(oneTimeAccessToken) {
            window.open(`/api/rankstatus/ProofOfCompletion}/${oneTimeAccessToken}`);
          },
          error: function(err) {
            BootstrapAlert.alert({
              title: "Action Failed!",
              message: "Could not download the attachment" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        });
      };
      this.rank = params.rank;
      this.requirement = params.requirement;
      this.crossDay = params.crossDay;
      this.question = params.question;
      this.hasActiveSubscription = params.hasActiveSubscription;
      this.userIsWarrior = params.userIsWarrior;
      this.showEntryField = true;
    }
  }
  WarriorsGuild2.ReadOnlyRankRequirementViewModel = ReadOnlyRankRequirementViewModel;
})(WarriorsGuild || (WarriorsGuild = {}));
ko.components.register("read-only-rank-req", {
  viewModel: WarriorsGuild.ReadOnlyRankRequirementViewModel,
  template: `<div class="col-xs-12 text-left col-requirement">
                    <div class="check">
                        <div class="squaredThree" data-bind="css: { completed: guardianReviewed() }">
                            <div data-bind="attr: { id: 'rq' + $index(), checked: warriorCompleted() }"></div>
                            <label data-bind="attr: { for: 'rq' + $index(), title: completionSummaryText() }"></label>
                        </div>
                    </div>
                    <span class="actionToComplete" data-bind="html: actionToCompleteHtml(), css: { outOfReach: isOutOfReach() }"></span>
                    <div style="width:100%; height: 100%; opacity:.5"></div>
                </div>
                <div class="col-xs-12 col-sm-12 col-md-offset-2 col-md-8" data-bind="visible: requireRing() && warriorCompleted()">
                    <div class="rankAdditionalRingRequirements">
                        <label>Rings:</label>
                        <!-- ko foreach: savedRings() -->
                            <img style="height:40px" data-bind="attr: { src: imgSrcAttr, alt: name, title: name }" />
                        <!-- /ko -->
                    </div>
                </div>
                <div class="col-xs-12 col-sm-12 col-md-offset-2 col-md-8" data-bind="visible: requireCross() && warriorCompleted()">
                    <div class="row text-center" data-bind="foreach: crossesToComplete">
                        <img style="height:40px" data-bind="attr: { src: imgSrcAttr, alt: name, title: name }" />
                        <div data-bind="with: $parents[2].dataModel.DaysToComplete()[$index()]">
                            <cross-day params="{cross: $parentContext.$data,crossDay: $data,hasActiveSubscription: @HasActiveSubscription,userIsWarrior: @UserIsWarriorString }" />
                        </div>
                    </div>
                </div>
                <div class="col-xs-12 col-sm-12 col-md-offset-2 col-md-8" data-bind="visible: requireAttachment() && warriorCompleted()">
                    <div class="rankAdditionalRingRequirements">
                        <label>Attachments:</label>
                        <!-- ko foreach: attachments -->
                            <a data-bind="click: downloadProofOfCompletionFile" style="cursor: pointer" class="btn btn-sm btn-info">
                                <span data-bind="text:$index() + 1"></span>
                            </a>
                        <!-- /ko -->
                    </div>
                </div>`
});
//# sourceMappingURL=ReadOnlyRankRequirement.js.map
