var crossSummaryQuestionsWeight = 10;
var WarriorsGuild;
((WarriorsGuild2) => {
  class Cross {
  }
  WarriorsGuild2.Cross = Cross;
  class PinnedCross {
  }
  WarriorsGuild2.PinnedCross = PinnedCross;
  class ObservableCross {
    constructor() {
      this.id = ko.observable("");
      this.name = ko.observable("");
      this.description = ko.observable("");
      this.explainText = ko.observable("");
      this.imageUploaded = ko.observable(null);
      this.imageExtension = ko.observable("");
      this.questions = ko.observableArray([]);
      this.days = ko.observableArray([]);
      this.guideUploaded = ko.observable(null);
      this.isPinned = ko.observable(false);
      this.isCompleted = ko.observable(false);
      this.explainTextPreview = ko.pureComputed(() => {
        var _a;
        if (this.questions().length > 0) {
          for (let i = 0; i < this.questions().length; i++) {
            var qText = this.questions()[i].text;
            if (qText.indexOf("{explain}") > -1) {
              return qText.replace("{explain}", (_a = this.explainText()) != null ? _a : "[nothing entered]");
            }
          }
        } else {
          return "[nothing entered]";
        }
        return `oops`;
      }, this);
      this.hasImage = ko.pureComputed(() => {
        return this.imageUploaded() != null;
      }, this);
      this.addDay = () => {
        let oDay = new ObservableCrossDay();
        this.days.push(oDay);
      };
      this.imgSrcAttr = ko.pureComputed(() => {
        return this.hasImage() ? "/images/crosses/" + this.id() + this.imageExtension() + "?" + this.imageUploaded().getTime() : "/images/logo/Warriors-Guild-icon-sm-wide.png";
      }, this);
      this.getDetailLink = ko.pureComputed(() => {
        return `/crosses#detail?id=${this.id()}`;
      });
      this.completedAt = ko.observable(null);
      this.approvedAt = ko.observable(null);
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
        return this.formatDateTime(this.completedAt);
      });
      this.formattedGuardianReviewedTs = ko.computed(() => {
        return this.formatDateTime(this.approvedAt);
      });
      this.warriorCompleted = ko.computed(() => {
        return this.completedAt ? this.completedAt() !== null : false;
      });
      this.guardianReviewed = ko.computed(() => {
        return this.approvedAt ? this.approvedAt() !== null : false;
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
      this.hasGuide = ko.pureComputed(() => {
        return this.guideUploaded() !== null;
      }, this);
      this.guideUploaderSettings = ko.pureComputed(() => {
        return {
          key: "uploadRankDocumentation",
          id: this.id(),
          postUrl: crossUrls.uploadGuideUrl + "/" + this.id(),
          imgUrl: crossUrls.downloadGuideUrl + "/" + this.id(),
          fileClass: "pdf",
          successCallBack: () => {
            this.guideUploaded(/* @__PURE__ */ new Date());
          }
        };
      }, this);
      this.downloadGuideUrl = ko.pureComputed(() => {
        return crossUrls.downloadGuideUrl + "/" + this.id();
      }, this);
    }
    addQuestion(data) {
      data.questions.push(new ObservableCrossQuestion());
    }
    createObservableCrossQuestion(arg0) {
      let q = new ObservableCrossQuestion();
      q.text = arg0;
      return q;
    }
  }
  WarriorsGuild2.ObservableCross = ObservableCross;
  class CrossQuestion {
  }
  WarriorsGuild2.CrossQuestion = CrossQuestion;
  class ObservableCrossQuestion {
    constructor() {
      this.id = "";
      this.crossId = "";
      this.showEntryField = true;
      this.text = "";
      this.answer = ko.observable("");
    }
  }
  WarriorsGuild2.ObservableCrossQuestion = ObservableCrossQuestion;
  class CrossDay {
  }
  WarriorsGuild2.CrossDay = CrossDay;
  class ObservableCrossDay {
    constructor() {
      this.id = null;
      this.passage = ko.observable("");
      this.weight = ko.observable(0);
      this.index = ko.observable(0);
      this.isCheckpoint = ko.observable(false);
      this.questions = ko.observableArray([]);
      this.completedAt = ko.observable(null);
      this.approvedAt = ko.observable(null);
      this.warriorCompleted = ko.computed(() => {
        return this.completedAt ? this.completedAt() !== null : false;
      });
      this.guardianReviewed = ko.computed(() => {
        return this.approvedAt ? this.approvedAt() !== null : false;
      });
      this.editing = ko.observable(false);
    }
  }
  WarriorsGuild2.ObservableCrossDay = ObservableCrossDay;
  class PendingCrossApproval {
    constructor() {
      this.approvalRecordId = "";
      this.crossId = "";
      this.crossName = "";
      this.percentComplete = 0;
      this.crossImageUploaded = ko.observable(null);
      //unconfirmedRequirements: RankRequirement[] = new RankRequirement[0];
      this.imageExtension = "";
    }
  }
  WarriorsGuild2.PendingCrossApproval = PendingCrossApproval;
  class CrossQuestionAnswer {
  }
  WarriorsGuild2.CrossQuestionAnswer = CrossQuestionAnswer;
})(WarriorsGuild || (WarriorsGuild = {}));
(function __wgMerge__(g, ns) {
  g.WarriorsGuild = g.WarriorsGuild || {};
  for (var k in ns) g.WarriorsGuild[k] = ns[k];
})(typeof globalThis !== "undefined" ? globalThis : window, WarriorsGuild);
//# sourceMappingURL=crosses.datamodels.js.map
