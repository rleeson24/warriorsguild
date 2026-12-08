var WarriorsGuild;
((WarriorsGuild2) => {
  class CrossesViewModel {
    constructor(app) {
      this.crossId = ko.observable();
      this.retrieveDays = (crossId) => {
        var self = this;
        this.crossService.getCrossDays(
          crossId,
          (data) => {
            self.crossDetail.days.removeAll();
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
              self.crossDetail.days.push(oDay);
            });
            self.GetPendingApprovals();
          }
        );
      };
      this.retrieveDayQuestions = () => {
        var self = this;
        this.crossService.retrieveTemplateQuestions((data) => {
          if (self.crossDetail.days().length > 0) {
            for (let i = 0; i < self.crossDetail.days().length; i++) {
              self.crossDetail.days()[i].questions.removeAll();
              ko.mapping.fromJS(data, {
                create: function(options) {
                  return self.CreateObservableQuestion(self.crossDetail, options.data);
                }
              }, self.crossDetail.days()[i].questions);
            }
          }
        });
      };
      this.retrieveCrossQuestions = () => {
        var self = this;
        this.crossService.retrieveCrossQuestions(self.crossDetail.id(), (data) => {
          self.crossDetail.questions.removeAll();
          ko.mapping.fromJS(data, {
            create: function(options) {
              return self.CreateObservableQuestion(self.crossDetail, options.data);
            }
          }, self.crossDetail.questions);
        });
      };
      this.GetPendingApprovals = () => {
        var self = this;
        this.crossService.getPendingApprovals(
          self.crossDetail.id(),
          (data) => {
            self.dataModel.PendingCrossApprovals(data);
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Retrieve Failure!",
              message: "A problem has been occurred attempting to retrieve the pending cross approvals" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.retrievePinnedCrosses = () => {
        var self = this;
        this.crossService.getPinnedCrosses(
          (data) => {
            $.each(data, (i, val) => {
              $.each(self.dataModel.Crosses(), (j, cross) => {
                if (cross.id() === val.crossId) {
                  cross.isPinned(true);
                  return false;
                }
              });
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Pins Retrieval Failed!",
              message: "Could not retrieve pins"
            });
          }
        );
      };
      this.retrieveCompletedCrosses = () => {
        var self = this;
        this.crossService.getCompletedCrosses(
          (data) => {
            $.each(data, (i, val) => {
              $.each(self.dataModel.Crosses(), (j, cross) => {
                if (cross.id() === val.id) {
                  cross.isCompleted(true);
                  return false;
                }
              });
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Completed Ring Retrieval Failed!",
              message: "Could not retrieve completed crosses"
            });
          }
        );
      };
      this.saveNewCrossOrder = (data) => {
        var self = this;
        var crossOrder = [];
        $.each(self.dataModel.Crosses(), function(index, value) {
          var objToSave = { Id: value.id(), Index: index + 1 };
          crossOrder.push(objToSave);
        });
        this.crossService.updateCrossOrder(
          crossOrder,
          (data2) => {
            BootstrapAlert.success({
              title: "Save Success!",
              message: "Cross Order has been updated"
            });
          },
          (err) => {
            data.cancelDrop = true;
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "Cross order could not be updated"
            });
          }
        );
      };
      this.saveCross = () => {
        var self = this;
        this.crossService.createCross(
          { Name: this.dataModel.Name(), Description: this.dataModel.Description() },
          (data) => {
            var oCross = ko.mapping.fromJS(data, WarriorsGuild2.KnockoutMapperConfigurations.koCrossMapperConfiguration, new WarriorsGuild2.ObservableCross());
            self.dataModel.Crosses.push(oCross);
            BootstrapAlert.success({
              title: "Save Success!",
              message: "The Cross has been saved"
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "The Cross save process failed"
            });
          }
        );
      };
      this.updateCross = (data) => {
        var self = this;
        this.crossService.updateCross(
          { Id: data.id(), Name: data.name(), Description: data.description(), ExplainText: data.explainText() },
          (data2) => {
            BootstrapAlert.success({
              title: "Save Success!",
              message: "The Cross has been saved"
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "The Cross could not be saved" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.saveCrossDaysAndQuestions = (data) => {
        this.updateCross(data);
        this.saveDays(data);
      };
      //updateCrossQuestions = (data: ObservableCross): void => {
      //	var self = this;
      //	// Make a call to the protected Web API by passing in a Bearer Authorization Header
      //	var questionsToSave = [];
      //	$.each(data.questions(), function (index, value) {
      //		var objToSave = { CrossId: data.id(), Text: value.text(), Index: index };
      //		if (value.id !== '') objToSave['Id'] = value.id;
      //		questionsToSave.push(objToSave);
      //	});
      //	$.ajax({
      //		method: 'put',
      //		url: self.dataModel.CrossesUrl + '/' + data.id() + '/questions',
      //		data: ko.toJSON(questionsToSave),
      //		contentType: "application/json; charset=utf-8",
      //		headers: {
      //			'Authorization': 'Bearer ' + self.app.dataModel.getAccessToken()
      //		},
      //		success: function (data: Cross) {
      //			BootstrapAlert.success({
      //				title: "Save Success!",
      //				message: "The Cross has been saved"
      //			});
      //		},
      //		error: function (err: JQueryXHR) {
      //			BootstrapAlert.alert({
      //				title: "Save Failed!",
      //				message: "The Cross could not be saved" + WarriorsGuild.ParseResponseErrorWithLeadingPeriod(err)
      //			});
      //		}
      //	});
      //}
      this.saveDays = (data) => {
        var self = this;
        var daysToSave = [];
        $.each(data.days(), function(index, value) {
          var objToSave = { Passage: value.passage(), Weight: value.weight(), isCheckpoint: value.isCheckpoint(), index, id: value.id };
          if (value.id !== "") objToSave["DayId"] = value.id;
          daysToSave.push(objToSave);
        });
        this.crossService.updatePassages(
          data.id(),
          daysToSave,
          (data2) => {
            BootstrapAlert.success({
              title: "Save Success!",
              message: "The days have been saved"
            });
            self.crossDetail.days.removeAll();
            $.each(data2, (i, day) => {
              var oDay = new WarriorsGuild2.ObservableCrossDay();
              oDay.passage(day.passage);
              oDay.weight(day.weight);
              oDay.isCheckpoint(day.isCheckpoint);
              oDay.id = day.id;
              self.crossDetail.days.push(oDay);
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "The days could not be saved" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.saveDayAnswers = (data) => {
        var self = this;
        var answersToSave = [];
        $.each(data.questions(), function(index, value) {
          var objToSave = { CrossQuestionId: value.id, Answer: value.answer() };
          if (value.id !== "") objToSave["Id"] = value.id;
          answersToSave.push(objToSave);
        });
        this.crossService.savePassageAnswers(
          self.crossDetail.id(),
          data.id,
          answersToSave,
          (data2) => {
            BootstrapAlert.success({
              title: "Save Success!",
              message: "Your answers have been saved"
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "Your answers could not be saved" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.saveAnswers = (data) => {
        var self = this;
        var answersToSave = [];
        $.each(data.questions(), function(index, value) {
          var objToSave = { CrossQuestionId: value.id, Answer: value.answer() };
          if (value.id !== "") objToSave["Id"] = value.id;
          answersToSave.push(objToSave);
        });
        this.crossService.saveSummaryAnswers(
          data.id(),
          answersToSave,
          (data2) => {
            BootstrapAlert.success({
              title: "Save Success!",
              message: "Your answers have been saved"
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "Your answers could not be saved" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.completeDay = (data) => {
        var self = this;
        var answersToSave = [];
        $.each(data.questions(), function(index, value) {
          var objToSave = { CrossQuestionId: value.id, Answer: value.answer() };
          if (value.id !== "") objToSave["Id"] = value.id;
          answersToSave.push(objToSave);
        });
        this.crossService.completeCrossDay(
          self.crossDetail.id(),
          data.id,
          answersToSave,
          () => {
            data.completedAt(/* @__PURE__ */ new Date());
            if (data.isCheckpoint()) {
              var pendingApproval = new WarriorsGuild2.PendingCrossApproval();
              pendingApproval.dayId = data.id;
              self.dataModel.PendingCrossApprovals.push(pendingApproval);
            }
            data.editing(false);
            BootstrapAlert.success({
              title: "Save Success!",
              message: "The day has been completed"
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "The day could not be completed" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.returnDay = (data) => {
        data.editing(true);
      };
      this.completeCross = (data) => {
        var self = this;
        if (data.warriorCompleted())
          return;
        var answersToSave = [];
        $.each(data.questions(), function(index, value) {
          var objToSave = { CrossId: data.id(), CrossQuestionId: value.id, Answer: value.answer() };
          if (value.id !== "") objToSave["Id"] = value.id;
          answersToSave.push(objToSave);
        });
        this.crossService.completeCross(
          data.id(),
          answersToSave,
          (result) => {
            data.completedAt(/* @__PURE__ */ new Date());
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
      this.returnCross = (data) => {
        var self = this;
        if (!data.warriorCompleted())
          return;
        this.crossService.returnCross(
          data.id(),
          () => {
            data.completedAt(null);
            self.dataModel.PendingCrossApprovals.removeAll();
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
      this.confirmCrossComplete = (data) => {
        var self = this;
        this.crossService.confirmCrossComplete(
          self.dataModel.PendingCrossApprovals()[0].approvalRecordId,
          () => {
            self.dataModel.PendingCrossApprovals.removeAll();
            self.crossDetail.approvedAt(/* @__PURE__ */ new Date());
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
      this.confirmCrossDayComplete = (data) => {
        var self = this;
        this.crossService.confirmCrossDayComplete(
          self.dataModel.PendingCrossApprovals()[0].approvalRecordId,
          () => {
            self.dataModel.PendingCrossApprovals.removeAll();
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
      this.pin = (data) => {
        var self = this;
        this.crossService.pinCross(
          data.id(),
          (ring) => {
            data.isPinned(true);
            BootstrapAlert.success({
              title: "Pin Success!",
              message: "The cross has been pinned"
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Pin Failed!",
              message: "Could not pin the cross"
            });
          }
        );
      };
      this.unpin = (data) => {
        var self = this;
        this.crossService.unpinCross(
          data.id(),
          (ring) => {
            data.isPinned(false);
            BootstrapAlert.success({
              title: "Unpin Success!",
              message: "The cross has been un-pinned"
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Unpin Failed!",
              message: "Could not un-pin the cross"
            });
          }
        );
      };
      this.CreateObservableQuestion = (cross, data) => {
        var self = this;
        var result = new WarriorsGuild2.ObservableCrossQuestion();
        result.id = data.id;
        result.crossId = cross.id();
        var formattedText = data.text.replace("{BookName}", cross.name());
        if (userIsWarrior || previewMode) {
          formattedText = formattedText.replace("{explain}", cross.explainText());
        }
        result.text = formattedText;
        result.answer(data.answer);
        return result;
      };
      this.isAnswerTextAreaEnabled = (userIsWarrior2, day) => {
        return userIsWarrior2 && (day === this.dataModel.nextDayToComplete() && /* @__PURE__ */ new Date() > this.dataModel.timeToUnlock() || day.editing() && day.warriorCompleted()) && (this.dataModel.PendingCrossApprovals().length === 0 || day.index() < this.dataModel.nextDayToComplete().index());
      };
      this.summaryQuestionsEnabled = (userIsWarrior2) => {
        return userIsWarrior2 && this.dataModel.PendingCrossApprovals().length === 0 && !this.crossDetail.days().some((d) => d.completedAt() === null);
      };
      this.summaryQuestionsVisible = (userIsWarrior2) => {
        return userIsWarrior2 && !this.crossDetail.days().some((d) => d.completedAt() === null) && this.dataModel.PendingCrossApprovals().length === 0 || !userIsWarrior2 && this.crossDetail.warriorCompleted();
      };
      this.app = app;
      this.user = app.getUser();
      this.crossService = new WarriorsGuild2.CrossService();
      var self = this;
      this.dataModel = {
        CrossesUrl: crossUrls.crossesUrl,
        crossDetailUrl: crossUrls.detailUrl,
        Crosses: ko.observableArray(),
        Name: ko.observable(""),
        Description: ko.observable(""),
        imageUploadUrl: crossUrls.imageUploadBaseUrl,
        imageBaseUrl: crossUrls.imageBaseUrl,
        selectedWarrior: app.dataModel.selectedWarrior,
        PendingCrossApprovals: ko.observableArray([]),
        lastDayCompleted: ko.pureComputed(() => {
          if (this.crossDetail === null || this.crossDetail.days() === null) {
            return null;
          }
          let lastCompleted = null;
          for (let d in this.crossDetail.days()) {
            let curr = this.crossDetail.days()[d];
            if (curr.warriorCompleted()) {
              lastCompleted = curr;
            } else {
              break;
            }
          }
          return lastCompleted;
        }),
        nextDayToComplete: ko.pureComputed(() => {
          if (this.crossDetail === null || this.crossDetail.days() === null) {
            return null;
          }
          let firstIncomplete = null;
          for (let d in this.crossDetail.days()) {
            let curr = this.crossDetail.days()[d];
            if (!curr.warriorCompleted()) {
              firstIncomplete = curr;
              break;
            }
          }
          return firstIncomplete;
        }),
        timeToUnlock: ko.pureComputed(() => {
          var _a;
          let d = (_a = this.dataModel.lastDayCompleted()) == null ? void 0 : _a.completedAt();
          if (d) {
            var datePlus24 = new Date(d.getTime() + 24 * 60 * 60 * 1e3);
            return new Date(datePlus24.getFullYear(), datePlus24.getMonth(), datePlus24.getDate(), 6, 0, 0, 0);
          } else {
            return null;
          }
        })
      };
      this.DetailView = ko.observable(false);
      this.crossDetail = new WarriorsGuild2.ObservableCross();
      this.PreviewMode = ko.observable(previewMode);
      this.ReturnToListView = function() {
        self.DetailView(false);
      };
      app.prepareAjax(false);
      Sammy(function() {
        this.get("#crosses", function() {
          if (canViewAll) {
            self.crossService.getCrossList((data) => {
              self.dataModel.Crosses.removeAll();
              $.each(data, function(i, d) {
                var oCross = ko.mapping.fromJS(d, WarriorsGuild2.KnockoutMapperConfigurations.koCrossMapperConfiguration, new WarriorsGuild2.ObservableCross());
                oCross.pin = self.pin;
                oCross.unpin = self.unpin;
                self.dataModel.Crosses.push(oCross);
              });
              self.retrievePinnedCrosses();
              self.retrieveCompletedCrosses();
            });
            self.DetailView(false);
          } else {
            self.crossService.getPublicCross((data) => {
              self.crossDetail.questions.removeAll();
              ko.mapping.fromJS(data, WarriorsGuild2.KnockoutMapperConfigurations.koCrossMapperConfiguration, self.crossDetail);
              if (data != null) {
                self.DetailView(true);
              }
            });
          }
        });
        this.post("", function() {
          return true;
        });
        this.get("/crosses", function() {
          this.app.runRoute("get", "#crosses");
        });
        this.get("/Crosses", function() {
          this.app.runRoute("get", "#crosses");
        });
        this.get("/Crosses#detail", function() {
          this.app.runRoute("get", "/crosses#detail", this.params);
        });
        this.get("/crosses#detail", function() {
          var currContext = this;
          self.crossId(currContext.params.id);
          if (self.dataModel.Crosses().length === 0) {
            self.crossService.getCrossDetail(currContext.params.id, (data) => {
              self.crossDetail.questions.removeAll();
              self.crossDetail.days.removeAll();
              ko.mapping.fromJS(data, WarriorsGuild2.KnockoutMapperConfigurations.koCrossMapperConfiguration, self.crossDetail);
              self.retrieveDays(currContext.params.id);
              self.retrieveCrossQuestions();
            });
          } else {
            self.crossDetail.questions.removeAll();
            $.each(self.dataModel.Crosses(), function(i, e) {
              if (e.id() === currContext.params.id) {
                var crossToEdit = ko.mapping.toJS(e);
                ko.mapping.fromJS(crossToEdit, WarriorsGuild2.KnockoutMapperConfigurations.koCrossMapperConfiguration, self.crossDetail);
                self.retrieveDays(currContext.params.id);
                self.retrieveCrossQuestions();
                return false;
              }
            });
          }
          self.DetailView(true);
        });
      });
    }
  }
  WarriorsGuild2.CrossesViewModel = CrossesViewModel;
})(WarriorsGuild || (WarriorsGuild = {}));
WarriorsGuild.app.addViewModel({
  name: "Crosses",
  bindingMemberName: "crosses",
  factory: WarriorsGuild.CrossesViewModel,
  allowUnauthorized: true
});
//# sourceMappingURL=crosses.viewmodel.js.map
