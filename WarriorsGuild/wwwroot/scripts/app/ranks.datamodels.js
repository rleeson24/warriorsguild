var WarriorsGuild;
((WarriorsGuild2) => {
  class Rank {
  }
  WarriorsGuild2.Rank = Rank;
  class RankStatus {
  }
  WarriorsGuild2.RankStatus = RankStatus;
  class MyRankViewModel {
  }
  WarriorsGuild2.MyRankViewModel = MyRankViewModel;
  class ObservableRank {
    constructor() {
      this.id = ko.observable(null);
      this.name = ko.observable(null);
      this.description = ko.observable(null);
      this.imageUploaded = ko.observable(null);
      this.imageExtension = ko.observable("");
      this.approvalRecordId = ko.observable(null);
      this.guardianApprovedTs = ko.observable(null);
      this.completedTs = ko.observable(null);
      this.highestPercentSubmittedForApproval = ko.observable(0);
      this.subRank = ko.observable(null);
      this.guideUploaded = ko.observable(null);
      this.percentComplete = ko.observable(0);
      this.returnReason = ko.observable(null);
      this.requirements = ko.observableArray([]);
      this.warriorCompleted = ko.pureComputed(() => {
        return this.highestPercentSubmittedForApproval() === this.completedPercent();
      }, this);
      this.guardianApproved = ko.pureComputed(() => {
        return this.guardianApprovedTs() !== null;
      }, this);
      this.pendingApproval = ko.pureComputed(() => {
        return this.approvalRecordId() !== null && !this.guardianApproved();
      }, this);
      this.requestPromotionEnabled = ko.pureComputed(() => {
        return this.highestPercentSubmittedForApproval() < 100 && this.completedPercent() === 100 || this.completedPercent() - 33 >= (this.highestPercentSubmittedForApproval() >= 66 ? 66 : this.highestPercentSubmittedForApproval() >= 33 ? 33 : 0);
      }, this);
      this.hasImage = ko.pureComputed(() => {
        return this.imageUploaded() != null;
      }, this);
      this.hasGuide = ko.pureComputed(() => {
        return this.guideUploaded() !== null;
      }, this);
      this.completedPercent = ko.pureComputed(() => {
        var total = 0;
        for (let req of this.requirements()) {
          if (req.warriorCompleted()) {
            total += req.weight();
          } else if (req.requireCross) {
            total += req.totalPercentComplete();
          }
        }
        return total;
      }, this);
      this.imgSrcAttr = ko.pureComputed(() => {
        return this.hasImage() ? "/images/ranks/" + this.id() + this.imageExtension() + "?" + this.imageUploaded().getTime() : "/images/logo/Warriors-Guild-icon-sm-wide.png";
      }, this);
      this.getDetailLink = ko.pureComputed(() => {
        return `/ranks#detail?id=${this.id()}`;
      });
      var self = this;
      this.requestPromotionEnabled.subscribe((newValue) => {
        if (newValue && !self.pendingApproval() && !this.warriorCompleted() && self.returnReason() == null) {
          $("#requestPromotionPopup").modal("show");
        }
      });
      this.pendingApproval.subscribe((newValue) => {
        if (newValue) {
          $("#requestPromotionPopup").modal("hide");
        }
      });
    }
    addRequirement(data) {
      data.requirements.push(new ObservableRankRequirement());
    }
  }
  WarriorsGuild2.ObservableRank = ObservableRank;
  class RankRequirement extends WarriorsGuild2.BaseRequirement {
    constructor() {
      super(...arguments);
      this.visible = true;
    }
  }
  WarriorsGuild2.RankRequirement = RankRequirement;
  class ObservableRankRequirement {
    constructor() {
      this.id = "";
      this.rankId = "";
      this.weight = ko.observable(0);
      this.actionToComplete = ko.observable("");
      this.warriorCompletedTs = ko.observable(null);
      this.guardianReviewedTs = ko.observable(null);
      this.requireAttachment = ko.observable(false);
      this.requireRing = ko.observable(false);
      this.requireCross = ko.observable(false);
      this.requiredCrossCount = ko.observable(null);
      this.savedCrosses = ko.observableArray([]);
      this.requiredRingType = ko.observable(null);
      this.requiredRingCount = ko.observable(null);
      this.savedRings = ko.observableArray([]);
      this.optional = ko.observable(false);
      this.initiatedByGuardian = ko.observable(false);
      this.showAtPercent = ko.observable(0);
      this.visible = ko.observable(true);
      this.crossesToComplete = ko.observableArray([]);
      this.totalPercentComplete = ko.observable(0);
      this.selectedCrosses = ko.observableArray([]);
      this.selectedRings = ko.observableArray([]);
      this.attachments = ko.observableArray([]);
      this.seeHowLink = ko.observable(null);
      this.seeHowLinkInvalid = ko.pureComputed(() => {
        return this.seeHowLink() !== null && this.seeHowLink().length !== 0 && !WarriorsGuild2.isValidUrl(this.seeHowLink());
      }, this);
      this.actionToCompleteLinked = ko.pureComputed(() => {
        var _a;
        return (_a = this.actionToComplete()) == null ? void 0 : _a.replace(/\n/g, "<br />").replace(/\[link ([a-zA-Z ]+)\]/g, `<a href='${this.seeHowLink()}' target='_blank'>$1</a>`);
      });
      this.formatDateTime = (date) => {
        var ts = date;
        var result = "";
        if (ts != null) {
          if (ts() !== null) {
            var hours = "0" + ts().getHours();
            hours = hours.substr(hours.length - 2, 2);
            var minutes = "0" + ts().getMinutes();
            minutes = minutes.substr(minutes.length - 2, 2);
            result = ts().toLocaleDateString() + " " + hours + ":" + minutes;
          }
        }
        return result;
      };
      this.formattedWarriorCompletedTs = ko.computed(() => {
        return this.formatDateTime(this.warriorCompletedTs);
      }, this);
      this.formattedGuardianReviewedTs = ko.computed(() => {
        return this.formatDateTime(this.guardianReviewedTs);
      }, this);
      this.warriorCompleted = ko.computed(() => {
        return this.warriorCompletedTs ? this.warriorCompletedTs() !== null : false;
      }, this);
      this.guardianReviewed = ko.computed(() => {
        return this.guardianReviewedTs ? this.guardianReviewedTs() !== null : false;
      }, this);
      this.completionSummaryText = ko.computed(() => {
        let result = "";
        if (this.warriorCompleted()) {
          result += "Completed at " + this.formattedWarriorCompletedTs();
          if (this.guardianReviewed())
            result += ";  Confirmed at " + this.formattedGuardianReviewedTs();
        }
        return result;
      }, this);
      this.shouldBeDisabled = ko.computed(() => {
        return this.guardianReviewed();
      }, this);
      this.addAttachment = (attIds) => {
        $.each(attIds, (index, att) => {
          this.attachments.push({ id: ko.observable(att) });
        });
      };
      const self = this;
      if (this.requireAttachment()) {
        this.warriorCompletedTs.subscribe((d) => {
          if (d !== null) {
            return false;
          }
        });
      }
      this.requireCross.subscribe((d) => {
        if (d) {
          this.requiredCrossCount(1);
        } else {
          this.requiredCrossCount(0);
        }
      });
      this.requiredCrossCount.subscribe((d) => {
        var existing = self.crossesToComplete().slice(0, d);
        self.crossesToComplete(existing);
        var itemsToConcat = d - existing.length;
        for (let i = 0; i < itemsToConcat; i++) {
          self.crossesToComplete.push(new MinimumCrossDetail());
        }
      });
    }
  }
  WarriorsGuild2.ObservableRankRequirement = ObservableRankRequirement;
  class PendingRankApproval {
    constructor() {
      this.approvalRecordId = "";
      this.rankId = "";
      this.rankName = "";
      this.percentComplete = 0;
      this.rankImageUploaded = null;
      this.unconfirmedRequirements = new RankRequirement[0]();
      this.returnedTs = null;
    }
  }
  WarriorsGuild2.PendingRankApproval = PendingRankApproval;
  class MinimumGoalDetail {
    constructor() {
      this.name = "";
      this.imageExtension = "";
      this.hasImage = false;
      this.imgSrcAttr = "";
      this.percentCompleted = 0;
    }
  }
  WarriorsGuild2.MinimumGoalDetail = MinimumGoalDetail;
  class MinimumRingDetail extends MinimumGoalDetail {
    constructor() {
      super(...arguments);
      this.ringId = "";
      this.type = "";
    }
  }
  WarriorsGuild2.MinimumRingDetail = MinimumRingDetail;
  class MinimumCrossDetail extends MinimumGoalDetail {
    constructor() {
      super();
      this.crossId = ko.observable("");
    }
  }
  WarriorsGuild2.MinimumCrossDetail = MinimumCrossDetail;
})(WarriorsGuild || (WarriorsGuild = {}));
(function __wgMerge__(g, ns) {
  g.WarriorsGuild = g.WarriorsGuild || {};
  for (var k in ns) g.WarriorsGuild[k] = ns[k];
})(typeof globalThis !== "undefined" ? globalThis : window, WarriorsGuild);
//# sourceMappingURL=ranks.datamodels.js.map
