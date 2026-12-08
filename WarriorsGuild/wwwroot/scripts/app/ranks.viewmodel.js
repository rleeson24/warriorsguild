var __defProp = Object.defineProperty;
var __getOwnPropSymbols = Object.getOwnPropertySymbols;
var __hasOwnProp = Object.prototype.hasOwnProperty;
var __propIsEnum = Object.prototype.propertyIsEnumerable;
var __defNormalProp = (obj, key, value) => key in obj ? __defProp(obj, key, { enumerable: true, configurable: true, writable: true, value }) : obj[key] = value;
var __spreadValues = (a, b) => {
  for (var prop in b || (b = {}))
    if (__hasOwnProp.call(b, prop))
      __defNormalProp(a, prop, b[prop]);
  if (__getOwnPropSymbols)
    for (var prop of __getOwnPropSymbols(b)) {
      if (__propIsEnum.call(b, prop))
        __defNormalProp(a, prop, b[prop]);
    }
  return a;
};
var WarriorsGuild;
((WarriorsGuild2) => {
  class RankViewModel {
    constructor(app) {
      this.ranksUrl = "/api/ranks";
      this.koRankMapperConfiguration = /* @__PURE__ */ (() => {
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
      this.retrieveRequirements = (rankId) => {
        var self = this;
        this.rankService.retrieveRankRequirements(
          rankId,
          (data) => {
            self.rankDetail.requirements.removeAll();
            ko.mapping.fromJS(data, {
              create: function(options) {
                const req = options.data;
                if (req.requireCross) {
                  for (const c of req.crossesToComplete) {
                    self.dataModel.crossesToComplete.push(c);
                  }
                }
                return self.CreateObservableRequirement(rankId, options.data);
              }
            }, self.rankDetail.requirements);
            if (isLoggedIn) {
            }
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Requirement Retrieval Failed!",
              message: "Could not retrieve requirements" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.retrieveUnassignedRings = () => {
        var self = this;
        self.dataModel.silverRingOptions.removeAll();
        self.dataModel.goldRingOptions.removeAll();
        self.dataModel.platinumRingOptions.removeAll();
        $.ajax({
          method: "get",
          url: rankUrls.ringStatusUrl + "/unassigned",
          contentType: "application/json; charset=utf-8",
          headers: {
            "Authorization": "Bearer " + self.app.dataModel.getAccessToken()
          },
          success: function(data) {
            $.each(data, (i, val) => {
              switch (val.type) {
                case "Silver":
                  self.dataModel.silverRingOptions.push(val);
                  break;
                case "Gold":
                  self.dataModel.goldRingOptions.push(val);
                  break;
                case "Platinum":
                  self.dataModel.platinumRingOptions.push(val);
                  break;
              }
            });
          },
          error: function(err) {
            BootstrapAlert.alert({
              title: "Unassigned Rings Retrieval Failed!",
              message: "Could not retrieve unassigned rings" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        });
      };
      this.retrieveUnassignedCrosses = () => {
        var self = this;
        self.dataModel.crossOptions.removeAll();
        $.ajax({
          method: "get",
          url: rankUrls.crossUrl + "/unassigned",
          contentType: "application/json; charset=utf-8",
          headers: {
            "Authorization": "Bearer " + self.app.dataModel.getAccessToken()
          },
          success: function(data) {
            $.each(data, (i, val) => {
              let g = new WarriorsGuild2.MinimumCrossDetail();
              g = __spreadValues(__spreadValues({}, g), val);
              self.dataModel.crossOptions.push(g);
            });
          },
          error: function(err) {
            BootstrapAlert.alert({
              title: "Unassigned Crosses Retrieval Failed!",
              message: "Could not retrieve unassigned crosses" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        });
      };
      this.retrieveApprovalStatus = (rankId) => {
        var self = this;
        this.rankService.getPendingApprovals(
          rankId,
          (data) => {
            data = data.sort((a, b) => b.warriorCompletedTs.localeCompare(a.warriorCompletedTs));
            let pendingApproval = data.filter((a) => a.returnedTs == null && a.guardianApprovedTs == null);
            if (pendingApproval.length) {
              self.rankDetail.highestPercentSubmittedForApproval(pendingApproval[0].percentComplete);
              self.rankDetail.approvalRecordId(pendingApproval[0].approvalRecordId);
              self.rankDetail.completedTs(self.nullableDate(pendingApproval[0].warriorCompletedTs));
              self.rankDetail.guardianApprovedTs(self.nullableDate(pendingApproval[0].guardianApprovedTs));
            } else {
              self.rankDetail.highestPercentSubmittedForApproval(0);
              self.rankDetail.approvalRecordId(null);
              self.rankDetail.completedTs(null);
              self.rankDetail.guardianApprovedTs(null);
            }
            let rejectedApproval = data[0];
            if (rejectedApproval == null ? void 0 : rejectedApproval.returnedTs) {
              self.rankDetail.returnReason(rejectedApproval.returnReason);
            }
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Rank Approval Retrieval Failed!",
              message: "Could not retrieve rank approvals" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.saveNewRankOrder = (data) => {
        var self = this;
        var rankOrder = [];
        $.each(self.dataModel.Ranks(), function(index, value) {
          var objToSave = { Id: value.id(), Index: index + 1 };
          rankOrder.push(objToSave);
        });
        this.rankService.saveNewRankOrder(
          rankOrder,
          () => {
            BootstrapAlert.success({
              title: "Save Success!",
              message: "Rank Order has been updated"
            });
          },
          (err) => {
            data.cancelDrop = true;
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "Rank order could not be updated" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.saveRank = () => {
        var self = this;
        this.rankService.create(
          { Name: this.dataModel.Name(), Description: this.dataModel.Description() },
          (data) => {
            var oRank = ko.mapping.fromJS(data, {}, new WarriorsGuild2.ObservableRank());
            self.dataModel.Ranks.push(oRank);
            BootstrapAlert.success({
              title: "Save Success!",
              message: "The Rank has been saved"
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "The Rank save process failed" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.updateRank = (data, saveUrl) => {
        var self = this;
        var requirementsToSave = [];
        $.each(data.requirements(), function(index, value) {
          var objToSave = {
            RankId: data.id(),
            ActionToComplete: value.actionToComplete(),
            Weight: value.weight(),
            ImageUploaded: data.imageUploaded(),
            Index: index,
            CrossesToComplete: value.crossesToComplete().map((c) => ({ id: c.crossId() }))
          };
          if (value.id !== "") objToSave["Id"] = value.id;
          requirementsToSave.push(objToSave);
        });
        this.rankService.update(
          { Id: data.id(), Name: data.name(), Description: data.description(), Requirements: requirementsToSave },
          () => {
            BootstrapAlert.success({
              title: "Save Success!",
              message: "The Rank has been saved"
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "The Rank could not be saved" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.updateRequirements = () => {
        var self = this;
        var requirementsToSave = [];
        var cancelUpdate = false;
        $.each(self.rankDetail.requirements(), function(index, value) {
          var objToSave = {
            RankId: self.rankDetail.id(),
            ActionToComplete: value.actionToComplete(),
            Weight: value.weight(),
            RequireAttachment: value.requireAttachment(),
            RequireRing: value.requireRing(),
            RequiredRingType: value.requireRing() ? value.requiredRingType() : null,
            RequiredRingCount: value.requireRing() ? value.requiredRingCount() : null,
            RequireCross: value.requireCross(),
            RequiredCrossCount: value.requireCross() ? value.requiredCrossCount() : null,
            Index: index,
            SeeHowLink: value.seeHowLink(),
            Optional: value.optional(),
            CrossesToComplete: value.crossesToComplete().map((c) => ({ id: c.crossId })),
            InitiatedByGuardian: value.initiatedByGuardian,
            ShowAtPercent: value.showAtPercent
          };
          if (value.id !== "") objToSave["Id"] = value.id;
          requirementsToSave.push(objToSave);
          if (value.seeHowLinkInvalid()) {
            cancelUpdate = true;
            BootstrapAlert.alert({
              title: "Invalid See How link",
              message: "Correct invalid See How link to save"
            });
            return;
          }
        });
        if (cancelUpdate) return;
        $.ajax({
          method: "put",
          url: this.ranksUrl + "/" + self.rankDetail.id() + "/requirements",
          data: ko.toJSON(requirementsToSave),
          contentType: "application/json; charset=utf-8",
          headers: {
            "Authorization": "Bearer " + self.app.dataModel.getAccessToken()
          },
          success: function(data) {
            BootstrapAlert.success({
              title: "Save Success!",
              message: "The Rank has been saved"
            });
          },
          error: function(err) {
            var responseMsg = ``;
            if (!err.responseText ? "" : `. ${err.responseText}` > "") {
              responseMsg += !err.responseText ? "" : `. ${err.responseText}`;
            }
            if (err.responseJSON) {
              if (err.responseJSON.message) {
                responseMsg += err.responseJSON.message;
              }
              for (const key in err.responseJSON) {
                responseMsg += `${key}: ${err.responseJSON[key]}`;
              }
            }
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "The Rank could not be saved" + (responseMsg > `` ? ". " + responseMsg : "")
            });
          }
        });
      };
      this.markAsComplete = (data, event) => {
        var self = this;
        if (!data.requireAttachment()) {
          var validationMessages = self.validateMarkAsCompleteRequest(data);
          if (validationMessages.length === 0) {
            $.ajax({
              method: "post",
              url: rankUrls.recordCompletion,
              data: ko.toJSON({ RankRequirementId: data.id, RankId: data.rankId }),
              //, Rings: selectedRings, Crosses: selectedCrosses }),
              contentType: "application/json; charset=utf-8",
              headers: {
                "Authorization": "Bearer " + self.app.dataModel.getAccessToken()
              },
              success: function(rank) {
                BootstrapAlert.success({
                  title: "Action Success!",
                  message: "The requirement has been marked as complete"
                });
                data.savedCrosses(data.selectedCrosses().map((c) => ko.utils.arrayFirst(self.dataModel.crossOptions(), (co) => co.crossId == c.crossId)));
                data.savedRings(data.selectedRings().map((val) => {
                  switch (data.requiredRingType()) {
                    case "Silver":
                      return ko.utils.arrayFirst(self.dataModel.silverRingOptions(), (ro) => ro.ringId == val.ringId);
                    case "Gold":
                      return ko.utils.arrayFirst(self.dataModel.goldRingOptions(), (ro) => ro.ringId == val.ringId);
                    case "Platinum":
                      return ko.utils.arrayFirst(self.dataModel.platinumRingOptions(), (ro) => ro.ringId == val.ringId);
                  }
                }));
                if (!data.warriorCompleted()) {
                  data.warriorCompletedTs(/* @__PURE__ */ new Date());
                } else {
                  data.guardianReviewedTs(/* @__PURE__ */ new Date());
                }
              },
              error: function(err) {
                BootstrapAlert.alert({
                  title: "Action Failed!",
                  message: "Could not mark the given requirement as complete" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
                });
              }
            });
          } else {
            BootstrapAlert.alert({
              title: "Action Failed!",
              message: "Request is not valid. " + validationMessages.join(". ") + "."
            });
          }
        }
      };
      this.validateMarkAsCompleteRequest = (data) => {
        var messages = new Array(0);
        if (data.requireRing()) {
          if (data.selectedRings().length === data.requiredRingCount()) {
            var selectedCrosses = new Array(0);
            $.each(data.selectedRings(), (i, val) => {
              if (val.ringId === null || val.ringId === void 0 || val.ringId.length !== 36) {
                messages.push("One or more ring(s) does not have a valid selection");
                return false;
              } else {
                if ($.grep(selectedCrosses, (el, i2) => {
                  return el === val.ringId;
                }).length === 0) {
                  selectedCrosses.push(val.ringId);
                } else {
                  messages.push("All selected rings must be unique");
                }
              }
            });
          } else {
            messages.push("The ring count does not meet the requirements");
          }
        }
        if (data.requireCross()) {
          if (data.selectedCrosses().length === data.requiredCrossCount()) {
            var selectedCrosses = new Array(0);
            $.each(data.selectedCrosses(), (i, val) => {
              if (val.crossId === null || val.crossId === void 0 || val.crossId.length !== 36) {
                messages.push("One or more cross(es) does not have a valid selection");
                return false;
              } else {
                if ($.grep(selectedCrosses, (el, i2) => {
                  return el === val.crossId;
                }).length === 0) {
                  selectedCrosses.push(val.crossId);
                } else {
                  messages.push("All selected crosses must be unique");
                }
              }
            });
          } else {
            messages.push("The cross count does not meet the requirements");
          }
        }
        return messages;
      };
      this.revertCompletion = (data, saveUrl) => {
        var self = this;
        $.ajax({
          method: "delete",
          url: rankUrls.rankStatusUrl,
          data: ko.toJSON({ RankRequirementId: data.id, RankId: data.rankId }),
          contentType: "application/json; charset=utf-8",
          headers: {
            "Authorization": "Bearer " + self.app.dataModel.getAccessToken()
          },
          success: function(rank) {
            BootstrapAlert.success({
              title: "Action Success!",
              message: "The requirement has been marked as incomplete"
            });
            self.retrieveUnassignedCrosses();
            self.retrieveUnassignedRings();
            data.savedCrosses.removeAll();
            data.savedRings.removeAll();
            data.attachments.removeAll();
            data.warriorCompletedTs(null);
          },
          error: function(err) {
            BootstrapAlert.alert({
              title: "Action Failed!",
              message: "Could not mark the given requirement as incomplete" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        });
      };
      this.completionPercentUpdatedHandler = (data, percentComplete) => {
        var requirementCompletion = data.weight() * percentComplete / 100;
        data.totalPercentComplete(requirementCompletion);
      };
      this.beginRequestForPromotion = () => {
        $("#requestPromotionPopup").modal("show");
      };
      this.submitForPromotion = (data) => {
        var self = this;
        $("#requestPromotionPopup").modal("hide");
        $.ajax({
          method: "post",
          url: rankUrls.rankStatusUrl + "/SubmitForApproval/" + data.id(),
          contentType: "application/json; charset=utf-8",
          headers: {
            "Authorization": "Bearer " + self.app.dataModel.getAccessToken()
          },
          success: function(rank) {
            BootstrapAlert.success({
              title: "Action Success!",
              message: "Rank submitted for promotion"
            });
            self.retrieveApprovalStatus(data.id());
          },
          error: function(err) {
            BootstrapAlert.alert({
              title: "Action Failed!",
              message: "Could not submit this Rank for promotion" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        });
      };
      this.recallRequestForPromotion = (data) => {
        var self = this;
        if (!data.warriorCompleted())
          return;
        $.ajax({
          method: "post",
          url: rankUrls.rankStatusUrl + "/" + data.approvalRecordId() + "/return",
          contentType: "application/json; charset=utf-8",
          headers: {
            "Authorization": "Bearer " + self.app.dataModel.getAccessToken()
          },
          success: function() {
            self.retrieveApprovalStatus(data.id());
            BootstrapAlert.success({
              title: "Save Success!",
              message: "This rank has been recalled"
            });
          },
          error: function(err) {
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "The rank could not be recalled" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        });
      };
      this.rankToReturn = null;
      this.beginReturn = (data) => {
        $("#returnReasonDialog").modal("show");
        this.rankToReturn = data;
      };
      this.cancelReturn = () => {
        this.dataModel.reasonForReturn("");
      };
      this.returnToWarrior = () => {
        let data = this.rankToReturn;
        var self = this;
        if (!data.warriorCompleted())
          return;
        this.rankService.returnToWarrior(
          data.approvalRecordId(),
          self.dataModel.reasonForReturn(),
          () => {
            self.retrieveApprovalStatus(data.id());
            BootstrapAlert.success({
              title: "Save Success!",
              message: "This rank has been returned"
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Save Failed!",
              message: "The rank could not be returned" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.confirmRankCompletion = () => {
        var self = this;
        this.rankService.confirmRankCompletion(
          self.rankDetail.approvalRecordId(),
          () => {
            self.retrieveApprovalStatus(self.rankDetail.id());
            BootstrapAlert.success({
              title: "Action Success!",
              message: "The Warriors rank progress has been confirmed"
            });
          },
          (err) => {
            BootstrapAlert.alert({
              title: "Action Failed!",
              message: "Could not confirm the rank completion" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        );
      };
      this.downloadProofOfCompletionFile = (data) => {
        var self = this;
        $.ajax({
          method: "get",
          url: rankUrls.proofOfCompletionUrl + "/OneUseFileKey/" + data.id(),
          contentType: "application/json; charset=utf-8",
          headers: {
            "Authorization": "Bearer " + self.app.dataModel.getAccessToken()
          },
          success: function(oneTimeAccessToken) {
            window.open(`${rankUrls.proofOfCompletionUrl}/${oneTimeAccessToken}`);
          },
          error: function(err) {
            BootstrapAlert.alert({
              title: "Action Failed!",
              message: "Could not download the attachment" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
          }
        });
      };
      this.CreateObservableRequirement = (rankId, data) => {
        var _a;
        var self = this;
        var result = new WarriorsGuild2.ObservableRankRequirement();
        result.id = data.id;
        result.rankId = rankId;
        result.weight(data.weight);
        result.actionToComplete(data.actionToComplete);
        result.markAsComplete = self.markAsComplete;
        result.revertCompletion = self.revertCompletion;
        result.warriorCompletedTs(data.warriorCompleted !== null ? new Date(data.warriorCompleted) : null);
        result.guardianReviewedTs(data.guardianCompleted !== null ? new Date(data.guardianCompleted) : null);
        result.requireAttachment(data.requireAttachment && isLoggedIn);
        result.requireCross(data.requireCross);
        result.requiredCrossCount(data.requiredCrossCount);
        result.requireRing(data.requireRing);
        result.requiredRingCount(data.requiredRingCount);
        result.requiredRingType(data.requiredRingType);
        result.seeHowLink(data.seeHowLink);
        result.optional(data.optional);
        result.visible((_a = data.visible) != null ? _a : true);
        result.initiatedByGuardian(data.initiatedByGuardian);
        result.showAtPercent(data.showAtPercent);
        if (data.requiredRingCount != null) {
          for (var i = 0; i < data.requiredRingCount; i++) {
            result.selectedRings.push(new WarriorsGuild2.MinimumRingDetail());
          }
        }
        if (data.requiredCrossCount != null) {
          for (var i = 0; i < data.requiredCrossCount; i++) {
            result.selectedCrosses.push(new WarriorsGuild2.MinimumCrossDetail());
          }
        }
        data.savedRings.forEach((r) => {
          result.savedRings.push(r);
        });
        if (data.crossesToComplete.length > 0) {
          result.crossesToComplete.removeAll();
          var totalComplete = 0;
          $.each(data.crossesToComplete, (i2, r) => {
            totalComplete += r.percentCompleted;
            result.crossesToComplete.push(r);
          });
          var requirementCompletion = data.weight * totalComplete / 100;
          result.totalPercentComplete(requirementCompletion);
        }
        $.each(data.savedCrosses, (i2, r) => {
          result.savedCrosses.push(r);
        });
        $.each(data.attachments, (i2, r) => {
          result.attachments.push(ko.mapping.fromJS(r));
        });
        return result;
      };
      this.closePopup = (popupId, warriorId) => {
        const popupElement = document.getElementById(popupId);
        popupElement.classList.add("hidden");
        document.getElementsByClassName("ui-widget-overlay")[0].classList.add("hidden");
      };
      this.app = app;
      var self = this;
      this.rankService = new WarriorsGuild2.RankService();
      this.dataModel = {
        Ranks: ko.observableArray(),
        Name: ko.observable(""),
        Description: ko.observable(""),
        selectedWarrior: app.dataModel.selectedWarrior,
        ringTypes,
        silverRingOptions: ko.observableArray(),
        goldRingOptions: ko.observableArray(),
        platinumRingOptions: ko.observableArray(),
        crossOptions: ko.observableArray(),
        reasonForReturn: ko.observable(""),
        crossesToComplete: ko.observableArray(),
        PendingCrossApprovals: ko.observableArray([]),
        CrossDays: ko.observableArray([])
      };
      this.DetailView = ko.observable(false);
      this.rankDetail = new WarriorsGuild2.ObservableRank();
      this.PreviewMode = ko.observable(previewMode);
      this.ReturnToListView = function() {
        self.DetailView(false);
      };
      app.prepareAjax(false);
      Sammy(function() {
        this.get("#ranks", function() {
          if (canViewAll) {
            self.rankService.getRanks(
              (data) => {
                self.dataModel.Ranks.removeAll();
                $.each(data, function(i, d) {
                  var oRank = ko.mapping.fromJS(d, self.koRankMapperConfiguration, new WarriorsGuild2.ObservableRank());
                  self.dataModel.Ranks.push(oRank);
                });
              },
              (err) => {
                BootstrapAlert.alert({
                  title: "Retrieve Failed!",
                  message: "Could not get Rank list" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
                });
              }
            );
            self.DetailView(false);
          } else {
            self.rankService.getPublicRank(
              (data) => {
                self.rankDetail.requirements.removeAll();
                ko.mapping.fromJS(data, self.koRankMapperConfiguration, self.rankDetail);
                if (data != null) {
                  self.DetailView(true);
                  self.retrieveRequirements(data.id);
                }
              },
              (err) => {
                BootstrapAlert.alert({
                  title: "Retrieve Failed!",
                  message: "Could not get Rank detail" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
                });
              }
            );
          }
        });
        this.post("", function() {
          return true;
        });
        this.get("/ranks", function() {
          this.app.runRoute("get", "#ranks");
        });
        this.get("/Ranks", function() {
          this.app.runRoute("get", "#ranks");
        });
        this.get("/Ranks#detail", function() {
          this.app.runRoute("get", "/ranks#detail", this.params);
        });
        this.get("/ranks#detail", function() {
          var currContext = this;
          if (self.dataModel.Ranks().length === 0) {
            self.rankService.getRankDetail(
              currContext.params.id,
              (data) => {
                self.rankDetail.requirements.removeAll();
                ko.mapping.fromJS(data, self.koRankMapperConfiguration, self.rankDetail);
                self.retrieveRequirements(currContext.params.id);
                self.retrieveApprovalStatus(currContext.params.id);
              },
              (err) => {
                BootstrapAlert.alert({
                  title: "Retrieve Failed!",
                  message: "Could not get Rank detail" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
                });
              }
            );
          } else {
            self.rankDetail.requirements.removeAll();
            $.each(self.dataModel.Ranks(), function(i, e) {
              if (e.id() === currContext.params.id) {
                var rankToEdit = ko.mapping.toJS(e);
                ko.mapping.fromJS(rankToEdit, self.koRankMapperConfiguration, self.rankDetail);
                self.retrieveRequirements(currContext.params.id);
                self.retrieveApprovalStatus(currContext.params.id);
                return false;
              }
            });
          }
          self.retrieveUnassignedCrosses();
          self.DetailView(true);
        });
      });
    }
    nullableDate(dateString) {
      return dateString === null ? null : new Date(dateString);
    }
  }
  WarriorsGuild2.RankViewModel = RankViewModel;
  class RanksDataModel {
  }
})(WarriorsGuild || (WarriorsGuild = {}));
WarriorsGuild.app.addViewModel({
  name: "Ranks",
  bindingMemberName: "ranks",
  factory: WarriorsGuild.RankViewModel,
  allowUnauthorized: true
});
(function __wgMerge__(g, ns) {
  g.WarriorsGuild = g.WarriorsGuild || {};
  for (var k in ns) g.WarriorsGuild[k] = ns[k];
})(typeof globalThis !== "undefined" ? globalThis : window, WarriorsGuild);
//# sourceMappingURL=ranks.viewmodel.js.map
