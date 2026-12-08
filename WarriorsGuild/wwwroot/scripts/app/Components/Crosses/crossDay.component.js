var WarriorsGuild;
((WarriorsGuild2) => {
  class CrossDayViewModel {
    constructor(params) {
      this.baseUrl = "/api/crossStatus";
      this.isCollapsed = ko.observable(false);
      this.timeToUnlock = ko.pureComputed(() => {
        var _a;
        return new Date(2e3, 1, 1);
        let d = (_a = this.lastDayCompleted()) == null ? void 0 : _a.completedAt();
        if (d) {
          var datePlus24 = new Date(d.getTime() + 24 * 60 * 60 * 1e3);
          return new Date(datePlus24.getFullYear(), datePlus24.getMonth(), datePlus24.getDate(), 6, 0, 0, 0);
        } else {
          return null;
        }
      });
      this.isAnswerTextAreaEnabled = ko.pureComputed(() => {
        return this.userIsWarrior && (this.crossDay === this.nextDayToComplete() || this.crossDay.editing()) && /* @__PURE__ */ new Date() > this.timeToUnlock() && (!this.pendingApproval() || this.crossDay.index() < this.nextDayToComplete().index());
      });
      this.visible = ko.pureComputed(() => {
        return !this.nextDayToComplete() || this.crossDay.index() < this.nextDayToComplete().index() || this.crossDay === this.nextDayToComplete() && this.pendingApproval() !== null;
      });
      this.showComplete = ko.pureComputed(() => {
        return this.userIsWarrior && this.crossDay.warriorCompleted() || this.crossDay.guardianReviewed();
      });
      this.saveDayAnswers = () => {
        var self = this;
        var answersToSave = [];
        $.each(this.crossDay.questions(), function(index, value) {
          var objToSave = { CrossQuestionId: value.id, Answer: value.answer() };
          if (value.id !== "") objToSave["Id"] = value.id;
          answersToSave.push(objToSave);
        });
        WarriorsGuild2.serviceBase.put({
          url: this.baseUrl + `/${self.cross().id()}/day/${this.crossDay.id}/answers`,
          data: ko.toJSON(answersToSave),
          contentType: "application/json; charset=utf-8",
          success: function(data) {
            BootstrapAlert.success({
              title: "Save Success!",
              message: "Your answers have been saved"
            });
          },
          error: function(err) {
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "Your answers could not be saved" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        });
      };
      this.completeDay = () => {
        var self = this;
        var answersToSave = [];
        $.each(this.crossDay.questions(), function(index, value) {
          var objToSave = { CrossQuestionId: value.id, Answer: value.answer() };
          if (value.id !== "") objToSave["Id"] = value.id;
          answersToSave.push(objToSave);
        });
        WarriorsGuild2.serviceBase.post({
          url: `${this.baseUrl}/${self.cross().id()}/day/${this.crossDay.id}/complete`,
          data: ko.toJSON(answersToSave),
          contentType: "application/json; charset=utf-8",
          success: function(result) {
            self.crossDay.completedAt(/* @__PURE__ */ new Date());
            if (self.crossDay.isCheckpoint()) {
              var pendingApproval = new WarriorsGuild2.PendingCrossApproval();
              pendingApproval.dayId = self.crossDay.id;
            }
            self.answersSavedCallback(pendingApproval);
            self.crossDay.editing(false);
            BootstrapAlert.success({
              title: "Save Success!",
              message: "The day has been completed"
            });
          },
          error: function(err) {
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "The day could not be completed" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        });
      };
      this.returnDay = (data) => {
        this.crossDay.editing(true);
      };
      this.toggleCollapsed = () => {
        this.isCollapsed(!this.isCollapsed());
      };
      this.cross = params.cross;
      this.crossDay = params.crossDay;
      this.currentDay = params.currentDay;
      this.lastDayCompleted = params.lastDayCompleted;
      this.nextDayToComplete = params.nextDayToComplete;
      this.hasActiveSubscription = params.hasActiveSubscription;
      this.userIsWarrior = params.userIsWarrior;
      this.pendingApproval = params.pendingApproval;
      this.answersSavedCallback = params.answersSavedCallback;
      this.isCollapsed(this.crossDay.warriorCompleted());
      this.showEntryField = ko.computed(() => {
        return this.crossDay && (!this.crossDay.warriorCompleted() || this.crossDay.editing()) && this.hasActiveSubscription;
      });
      this.enableEntryField = ko.computed(() => {
        return this.crossDay && this.crossDay.editing() && userIsWarrior;
      });
    }
  }
  WarriorsGuild2.CrossDayViewModel = CrossDayViewModel;
})(WarriorsGuild || (WarriorsGuild = {}));
ko.components.register("cross-day", {
  viewModel: WarriorsGuild.CrossDayViewModel,
  template: `
                <div class="panel panel-default" data-bind="if: crossDay && visible()">
                    <div class="panel-heading">
                        <h2 class="panel-title" data-toggle="collapse" data-bind="click: toggleCollapsed">Passage <span data-bind="text: crossDay.index() + 1"></span><span data-bind="visible: showComplete()"> (Complete)</span></h2>
                    </div>
                    <div class="panel-collapse" data-bind="css: { collapse: isCollapsed() }">
                        <div class="panel-body">
                            <!-- ko if: timeToUnlock() > new Date() -->
						        <!-- ko if: userIsWarrior -->
						            Available 6 AM tomorrow
						        <!-- /ko -->
						    <!-- /ko -->
                            <!-- ko if: timeToUnlock() < new Date() -->
                                <!-- ko if: userIsWarrior || crossDay.warriorCompleted() -->
                                    <h4>Pray for focus and wisdom</h4>
				                    <h4>Read <span data-bind="text: crossDay.passage()"></span></h4>
				                    <div class="row" data-bind="foreach: crossDay.questions">
					                    <cross-day-question-answer params="{cross: $component.cross,
                                                                            crossDay: $component.crossDay,
                                                                            question: $data,
                                                                            hasActiveSubscription: $component.hasActiveSubscription,
                                                                            userIsWarrior: $component.userIsWarrior,
                                                                            showEntryField: $component.showEntryField
                                                                            enableEntryField: $component.enableEntryField }" />
				                    </div>

				                    <div class="row" style="margin-top: 20px">
					                    <div class="col-xs-12">
						                    <button class="btn btn-sm btn-primary" data-bind="click: function(data) { crossDay.editing(false); }, visible: crossDay.editing()">Cancel Edit</button>
						                    <button class="btn btn-sm btn-primary btn-save-answers" data-bind="click: completeDay, visible: isAnswerTextAreaEnabled()">Save Answers</button>
						                    <button class="btn btn-sm btn-danger" data-bind="click: returnDay, visible: userIsWarrior && crossDay.warriorCompleted() && !crossDay.editing()">Edit Answers</button>
                                            <div data-bind="visible: userIsWarrior && crossDay.warriorCompleted() && timeToUnlock() > new Date() && crossDay === lastDayCompleted()">
								                <p>You have completed Day <span data-bind="text: $index() + 1"></span>.</p>
						                    </div>
					                    </div>
				                    </div>
						        <!-- /ko -->
                                <!-- ko if: !userIsWarrior && !crossDay.warriorCompleted() -->
								    <p>Awaiting Warrior Completion</p>                                
						        <!-- /ko -->
						    <!-- /ko -->
                        </div>
                    </div>
                </div>
`
});
//# sourceMappingURL=crossDay.component.js.map
