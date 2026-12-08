var WarriorsGuild;
((WarriorsGuild2) => {
  class CrossService {
    constructor() {
      this.crossStatusUrl = "/api/crossstatus";
      this.crossUrl = "/api/crosses";
      this.getCrossList = (success) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.crossUrl}`,
          success
        });
      };
      this.getPublicCross = (success) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.crossUrl}/public`,
          success
        });
      };
      this.getCrossDetail = (crossId, success) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.crossUrl}/${crossId}`,
          success
        });
      };
      this.retrieveCrossQuestions = (crossId, success) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.crossUrl}/${crossId}/questions`,
          success
        });
      };
      this.retrieveTemplateQuestions = (success) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.crossUrl}/questionsByTemplate/dayquestions`,
          success
        });
      };
      this.getCrossDays = (crossId, success) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.crossUrl}/${crossId}/days`,
          success
        });
      };
      this.createCross = (crossDetail, success, error) => {
        WarriorsGuild2.serviceBase.post({
          url: this.crossUrl,
          data: ko.toJSON(crossDetail),
          success,
          error
        });
      };
      this.updateCross = (crossDetail, success, error) => {
        WarriorsGuild2.serviceBase.put({
          url: `${this.crossUrl}/${crossDetail.Id}`,
          data: ko.toJSON(crossDetail),
          success,
          error
        });
      };
      this.savePassageAnswers = (crossId, dayId, answers, success, error) => {
        WarriorsGuild2.serviceBase.put({
          url: `${this.crossUrl}/${crossId}/day/${dayId}/answers`,
          data: ko.toJSON(answers),
          success,
          error
        });
      };
      this.saveSummaryAnswers = (crossId, answers, success, error) => {
        WarriorsGuild2.serviceBase.put({
          url: `${this.crossUrl}/${crossId}/answers`,
          data: ko.toJSON(answers),
          success,
          error
        });
      };
      this.completeCrossDay = (crossId, dayId, answers, success, error) => {
        WarriorsGuild2.serviceBase.post({
          url: `${this.crossStatusUrl}/${crossId}/day/${dayId}/complete`,
          data: ko.toJSON(answers),
          success,
          error
        });
      };
      this.completeCross = (crossId, answers, success, error) => {
        WarriorsGuild2.serviceBase.post({
          url: `${this.crossStatusUrl}/${crossId}/complete`,
          data: ko.toJSON(answers),
          success,
          error
        });
      };
      this.confirmCrossComplete = (approvalRecordId, success, error) => {
        WarriorsGuild2.serviceBase.post({
          url: `${this.crossStatusUrl}/${approvalRecordId}/confirmComplete`,
          success,
          error
        });
      };
      this.confirmCrossCheckpointComplete = (approvalRecordId, success, error) => {
        WarriorsGuild2.serviceBase.post({
          url: `${this.crossStatusUrl}/${approvalRecordId}/confirmComplete`,
          success,
          error
        });
      };
      this.returnCross = (crossId, success, error) => {
        WarriorsGuild2.serviceBase.post({
          url: `${this.crossStatusUrl}/${crossId}/return?reason=test`,
          success,
          error
        });
      };
      this.getPendingApprovals = (crossId, success, error) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.crossStatusUrl}/pendingapprovalsbycross/${crossId}`,
          success,
          error
        });
      };
      this.getUnassignedCrosses = (success, error) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.crossUrl}/unassigned`,
          success,
          error
        });
      };
      this.getCompletedCrossesForUser = (warriorId, success, error) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.crossUrl}/byuser/${warriorId}/completed`,
          success,
          error
        });
      };
      this.getCompletedCrosses = (success, error) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.crossUrl}/completed`,
          success,
          error
        });
      };
      this.getPinnedCrosses = (success, error) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.crossUrl}/pinned`,
          success,
          error
        });
      };
      this.updateCrossOrder = (crossOrder, success, error) => {
        WarriorsGuild2.serviceBase.post({
          async: false,
          timeout: 5e3,
          url: `${this.crossUrl}/Order`,
          data: ko.toJSON(crossOrder),
          error,
          success
        });
      };
    }
    updatePassages(crossId, daysToSave, success, error) {
      WarriorsGuild2.serviceBase.put({
        method: "put",
        url: `${this.crossUrl}/${crossId}/days`,
        data: ko.toJSON(daysToSave),
        success,
        error
      });
    }
    confirmCrossDayComplete(approvalRecordId, success, error) {
      WarriorsGuild2.serviceBase.post({
        url: `${this.crossStatusUrl}/${approvalRecordId}`,
        success,
        error
      });
    }
    pinCross(crossId, success, error) {
      WarriorsGuild2.serviceBase.post({
        url: `${this.crossUrl}/pin/${crossId}`,
        success,
        error
      });
    }
    unpinCross(crossId, success, error) {
      WarriorsGuild2.serviceBase.post({
        url: `${this.crossUrl}/unpin/${crossId}`,
        success,
        error
      });
    }
  }
  WarriorsGuild2.CrossService = CrossService;
})(WarriorsGuild || (WarriorsGuild = {}));
//# sourceMappingURL=cross.service.js.map
