var WarriorsGuild;
((WarriorsGuild2) => {
  class CrossViewModel {
    constructor(params) {
      this.cross = ko.observable(new WarriorsGuild2.ObservableCross());
      this.days = ko.observableArray([]);
      this.PendingApproval = ko.observable();
      this.totalPercentComplete = ko.pureComputed(() => {
        return this.numberOfCompletedDays() * this.percentWeightPerDay();
      });
      this.numberOfDays = ko.pureComputed(() => {
        return this.days().length;
      });
      this.numberOfCompletedDays = ko.pureComputed(() => {
        return this.days().filter((d) => !!d.completedAt()).length;
      });
      this.percentWeightPerDay = ko.pureComputed(() => {
        let result = 0;
        if (this.days() !== null) {
          result = (100 - crossSummaryQuestionsWeight) / this.numberOfDays();
        }
        return result;
      });
      this.lastDayCompleted = ko.pureComputed(() => {
        if (this.days() === null) {
          return null;
        }
        let lastCompleted = null;
        for (let d in this.days()) {
          let curr = this.days()[d];
          if (curr.warriorCompleted()) {
            lastCompleted = curr;
          } else {
            break;
          }
        }
        return lastCompleted;
      });
      this.nextDayToComplete = ko.pureComputed(() => {
        if (this.days() === null) {
          return null;
        }
        let firstIncomplete = null;
        for (let d in this.days()) {
          let curr = this.days()[d];
          if (!curr.warriorCompleted()) {
            firstIncomplete = curr;
            break;
          }
        }
        return firstIncomplete;
      });
      this.MAX_DAYS_TO_SHOW = 3;
      this.daysToShow = ko.pureComputed(() => {
        var currentDayIndex = this.days().indexOf(this.currentDay());
        var daysToShow = currentDayIndex > -1 ? 1 : 0;
        var previousDays = this.days().slice(0, currentDayIndex);
        for (var i = previousDays.length - 1; i >= 0; i--) {
          var item = previousDays[i];
          if (!item.isCheckpoint()) daysToShow++;
          else {
            break;
          }
          if (!this.showAllDaysSinceCheckpoint && daysToShow === this.MAX_DAYS_TO_SHOW) {
            break;
          }
        }
        var startPosition = Math.max(currentDayIndex - (daysToShow - 1), 0);
        return this.days().slice(startPosition, startPosition + daysToShow);
      });
      this.currentDay = ko.computed(() => {
        let result = null;
        if (this.PendingApproval()) {
          result = this.lastDayCompleted();
        } else {
          result = this.nextDayToComplete();
        }
        return result;
      });
      this.allDaysComplete = () => {
        return !this.days().some((d) => d.completedAt() === null);
      };
      this.summaryQuestionsEnabled = () => {
        return this.summaryQuestionsVisible() && (this.userIsWarrior || !this.userIsWarrior && this.cross().warriorCompleted());
      };
      this.summaryQuestionsVisible = () => {
        return (!this.PendingApproval() || this.PendingApproval().dayId === null) && this.allDaysComplete();
      };
      this.showSummaryQuestionsEntryField = () => {
        return this.userIsWarrior && this.summaryQuestionsVisible() && !this.PendingApproval();
      };
      this.getCrossDetail = (id) => {
        let self = this;
        this.crossService.getCrossDetail(
          id,
          function(data) {
            ko.mapping.fromJS(data, WarriorsGuild2.KnockoutMapperConfigurations.koCrossMapperConfiguration, self.cross());
            self.retrieveCrossQuestions();
            self.getCrossDays();
            self.GetPendingApprovals();
          }
        );
      };
      this.retrieveCrossQuestions = () => {
        let self = this;
        this.crossService.retrieveCrossQuestions(
          self.cross().id(),
          (data) => {
            self.cross().questions.removeAll();
            ko.mapping.fromJS(data, {
              create: function(options) {
                return self.CreateObservableQuestion(options.data);
              }
            }, self.cross().questions);
          }
        );
      };
      this.getCrossDays = () => {
        var self = this;
        self.days.removeAll();
        this.crossService.getCrossDays(
          this.cross().id(),
          (data) => {
            $.each(data, (i, day) => {
              var oDay = new WarriorsGuild2.ObservableCrossDay();
              oDay.passage(day.passage);
              oDay.weight(day.weight);
              oDay.isCheckpoint(day.isCheckpoint);
              oDay.id = day.id;
              oDay.index(day.index);
              $.each(day.questions, (j, q) => {
                var oq = new WarriorsGuild2.ObservableCrossQuestion();
                oq.id = q.id;
                oq.text = q.text;
                oq.answer(q.answer);
                oDay.questions.push(oq);
              });
              oDay.approvedAt(WarriorsGuild2.DateConversion.convertStringToNullableDate(day.approvedAt));
              oDay.completedAt(WarriorsGuild2.DateConversion.convertStringToNullableDate(day.completedAt));
              self.days.push(oDay);
            });
            self.notifyParentOfPercentCompleteUpdated();
          }
        );
      };
      this.answersSavedCallback = (data) => {
        var self = this;
        self.PendingApproval(data);
        self.notifyParentOfPercentCompleteUpdated();
      };
      this.notifyParentOfPercentCompleteUpdated = () => {
        debounce(() => {
          let self = this;
          if (self.completionPercentUpdatedHandler) {
            if (!!self.PendingApproval() && self.PendingApproval().percentComplete > 0) {
              self.completionPercentUpdatedHandler(self.PendingApproval().percentComplete);
            } else {
              self.completionPercentUpdatedHandler(this.totalPercentComplete());
            }
          }
        }, 300)();
      };
      this.GetPendingApprovals = () => {
        var self = this;
        this.crossService.getPendingApprovals(
          this.cross().id(),
          (data) => {
            if (data.length > 0) {
              self.PendingApproval(data[0]);
              self.notifyParentOfPercentCompleteUpdated();
            }
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Retrieve Failure!",
              message: "A problem has been occurred attempting to retrieve the pending cross approvals" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.saveAnswers = () => {
        var self = this;
        var answersToSave = [];
        $.each(this.cross().questions(), function(index, value) {
          var objToSave = { CrossQuestionId: value.id, Answer: value.answer() };
          if (value.id !== "") objToSave["Id"] = value.id;
          answersToSave.push(objToSave);
        });
        this.crossService.saveSummaryAnswers(
          this.cross().id(),
          answersToSave,
          (data) => {
            BootstrapAlert.success({
              title: "Save Success!",
              message: "Your answers have been saved"
            });
            self.completionPercentUpdatedHandler(this.percentWeightPerDay() * this.numberOfCompletedDays());
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "Your answers could not be saved" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.completeCross = () => {
        var self = this;
        if (this.cross().warriorCompleted())
          return;
        var answersToSave = [];
        $.each(this.cross().questions(), function(index, value) {
          var objToSave = { CrossId: self.cross().id(), CrossQuestionId: value.id, Answer: value.answer() };
          if (value.id !== "") objToSave["Id"] = value.id;
          answersToSave.push(objToSave);
        });
        this.crossService.completeCross(
          this.cross().id(),
          answersToSave,
          (result) => {
            self.cross().completedAt(/* @__PURE__ */ new Date());
            self.PendingApproval(result);
            BootstrapAlert.success({
              title: "Save Success!",
              message: "This cross has been completed"
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "The cross could not be completed" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.confirmCrossComplete = () => {
        var self = this;
        this.crossService.confirmCrossComplete(
          self.PendingApproval().approvalRecordId,
          () => {
            self.PendingApproval(null);
            self.cross().approvedAt(/* @__PURE__ */ new Date());
            BootstrapAlert.success({
              title: "Save Success!",
              message: "This cross has been confirmed"
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "The cross could not be confirmed" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.confirmCrossCheckpointComplete = () => {
        var self = this;
        this.crossService.confirmCrossCheckpointComplete(
          self.PendingApproval().approvalRecordId,
          () => {
            self.PendingApproval(null);
            BootstrapAlert.success({
              title: "Save Success!",
              message: "This cross has been confirmed"
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "The cross could not be confirmed" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.returnCross = () => {
        var self = this;
        if (!this.cross().warriorCompleted())
          return;
        this.crossService.returnCross(
          this.cross().id(),
          () => {
            self.cross().completedAt(null);
            self.PendingApproval(null);
            BootstrapAlert.success({
              title: "Save Success!",
              message: "This cross has been returned"
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "The cross could not be returned" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.CreateObservableQuestion = (data) => {
        let self = this;
        var result = new WarriorsGuild2.ObservableCrossQuestion();
        result.id = data.id;
        result.crossId = self.cross().id();
        var formattedText = data.text.replace("{BookName}", self.cross().name());
        if (userIsWarrior || previewMode) {
          formattedText = formattedText.replace("{explain}", self.cross().explainText());
        }
        result.text = formattedText;
        result.answer(data.answer);
        return result;
      };
      this.crossId = params.crossId;
      this.crossService = new WarriorsGuild2.CrossService();
      this.getCrossDetail(this.crossId());
      this.hasActiveSubscription = params.hasActiveSubscription;
      this.userIsWarrior = params.userIsWarrior;
      this.userIsGuardian = params.userIsGuardian;
      this.totalCrossWeight = params.totalCrossWeight;
      this.completionPercentUpdatedHandler = params.completionPercentUpdatedHandler;
      this.showAllDaysSinceCheckpoint = params.showAllDaysSinceCheckpoint;
      this.crossId.subscribe((newValue) => {
        this.getCrossDetail(newValue);
      });
    }
  }
  WarriorsGuild2.CrossViewModel = CrossViewModel;
})(WarriorsGuild || (WarriorsGuild = {}));
ko.components.register("cross", {
  viewModel: WarriorsGuild.CrossViewModel,
  template: `
				<div data-bind="foreach: daysToShow()" class="panel-group">
					<cross-day params="{
											cross: ko.unwrap($component.cross()),
											crossDay: $data,
											currentDay: $component.currentDay(),
											lastDayCompleted: $component.lastDayCompleted(),
											nextDayToComplete: $component.nextDayToComplete(),
											hasActiveSubscription: $component.hasActiveSubscription,
											userIsWarrior: $component.userIsWarrior,
											pendingApproval: $component.PendingApproval,
											answersSavedCallback: $component.answersSavedCallback
										}" />
				</div>
				<div class="row" data-bind="if: !!PendingApproval()?.dayId">
					<h4 data-bind="if: userIsWarrior">You are progressing well! Time for a fireside chat with your guardian.</h4>
					<div class="col-xs-12" data-bind="if: userIsGuardian">
						<button class="btn btn-sm btn-primary" data-bind="click: confirmCrossCheckpointComplete">Fireside Chat Complete</button>
					</div>
				</div>
				<!-- ko if: summaryQuestionsVisible() -->
					<cross-summary-questions params="{
														hasActiveSubscription: $component.hasActiveSubscription,
														userIsWarrior: $component.userIsWarrior,
														userIsGuardian: $component.userIsGuardian,
														cross: $component.cross,
														questions: $component.cross().questions,
														pendingApproval: $component.PendingApproval,
														answersSavedCallback: $component.answersSavedCallback,
														questionsEnabled: $component.summaryQuestionsEnabled,
														showSummaryQuestionsEntryField: $component.showSummaryQuestionsEntryField
														}"></cross-summary-questions>
				<!-- /ko -->
			`
});
//# sourceMappingURL=cross.component.js.map
