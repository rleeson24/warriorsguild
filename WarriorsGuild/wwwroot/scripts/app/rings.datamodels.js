var WarriorsGuild;
((WarriorsGuild2) => {
  class Ring {
  }
  WarriorsGuild2.Ring = Ring;
  class PinnedRing {
  }
  WarriorsGuild2.PinnedRing = PinnedRing;
  class RingStatus {
  }
  WarriorsGuild2.RingStatus = RingStatus;
  class ObservableRing {
    constructor() {
      this.id = ko.observable("");
      this.name = ko.observable("");
      this.description = ko.observable("");
      this.type = ko.observable("");
      this.imageUploaded = ko.observable(null);
      this.imageExtension = ko.observable("");
      this.requirements = ko.observableArray([]);
      this.approvalRecordId = ko.observable(null);
      this.guardianApprovedTs = ko.observable(null);
      this.isPinned = ko.observable(false);
      this.isCompleted = ko.observable(false);
      this.warriorCompletedTs = ko.observable(null);
      this.guardianReviewedTs = ko.observable(null);
      this.guideUploaded = ko.observable(null);
      this.warriorCompleted = ko.computed(() => {
        return this.warriorCompletedTs ? this.warriorCompletedTs() !== null : false;
      });
      this.guardianReviewed = ko.computed(() => {
        return this.guardianReviewedTs ? this.guardianReviewedTs() !== null : false;
      });
      this.hasImage = ko.pureComputed(() => {
        return this.imageUploaded() != null;
      }, this);
      this.pendingApproval = ko.pureComputed(() => {
        return this.approvalRecordId() !== null && !this.guardianReviewed();
      }, this);
      this.completedPercent = ko.pureComputed(() => {
        var total = 0;
        for (var i = 0; i < this.requirements().length; i++) {
          if (this.requirements()[i].warriorCompleted()) {
            total += this.requirements()[i].weight();
          }
        }
        return total;
      }, this);
      this.requestPromotionEnabled = ko.pureComputed(() => {
        return this.completedPercent() === 100 && !this.warriorCompleted();
      }, this);
      this.hasGuide = ko.pureComputed(() => {
        return this.guideUploaded() !== null;
      }, this);
      this.imgSrcAttr = ko.pureComputed(() => {
        return this.hasImage() ? "/images/rings/" + this.id() + this.imageExtension() + "?" + this.imageUploaded().getTime() : "/images/logo/Warriors-Guild-icon-sm-wide.png";
      }, this);
      this.getDetailLink = ko.pureComputed(() => {
        return `/rings#detail?id=${this.id()}`;
      });
      var self = this;
      this.requestPromotionEnabled.subscribe((newValue) => {
        if (newValue && !self.pendingApproval()) {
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
      data.requirements.push(new ObservableRingRequirement());
    }
  }
  WarriorsGuild2.ObservableRing = ObservableRing;
  class RingRequirement extends WarriorsGuild2.BaseRequirement {
  }
  WarriorsGuild2.RingRequirement = RingRequirement;
  class ObservableRingRequirement {
    constructor() {
      this.id = "";
      this.ringId = "";
      this.weight = ko.observable(0);
      this.actionToComplete = ko.observable("");
      this.warriorCompletedTs = ko.observable(null);
      this.guardianReviewedTs = ko.observable(null);
      this.requireAttachment = ko.observable(false);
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
      });
      this.formattedGuardianReviewedTs = ko.computed(() => {
        return this.formatDateTime(this.guardianReviewedTs);
      });
      this.warriorCompleted = ko.computed(() => {
        return this.warriorCompletedTs ? this.warriorCompletedTs() !== null : false;
      });
      this.guardianReviewed = ko.computed(() => {
        return this.guardianReviewedTs ? this.guardianReviewedTs() !== null : false;
      });
      this.completionSummaryText = ko.computed(() => {
        let result = "";
        if (this.warriorCompleted()) {
          result += "Completed at " + this.formattedWarriorCompletedTs();
          if (this.guardianReviewed())
            result += ";  Confirmed at " + this.formattedGuardianReviewedTs();
        }
        return result;
      }, this);
      this.addAttachment = (attIds) => {
        $.each(attIds, (index, att) => {
          this.attachments.push({ id: ko.observable(att) });
        });
      };
      if (this.requireAttachment()) {
        this.warriorCompletedTs.subscribe((d) => {
          if (d !== null) {
            return false;
          }
        });
      }
    }
  }
  WarriorsGuild2.ObservableRingRequirement = ObservableRingRequirement;
  class PendingRingApproval {
    constructor() {
      this.approvalRecordId = "";
      this.ringId = "";
      this.ringName = "";
      this.percentComplete = 0;
      this.ringImageUploaded = ko.observable(null);
    }
  }
  WarriorsGuild2.PendingRingApproval = PendingRingApproval;
})(WarriorsGuild || (WarriorsGuild = {}));
//# sourceMappingURL=rings.datamodels.js.map
