var WarriorsGuild;
((WarriorsGuild2) => {
  class SettingsService {
    constructor() {
      this.crossStatusUrl = "/api/crossstatus";
      this.crossUrl = "/api/crosses";
      this.getCrossDetail = (crossId, success) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.crossUrl}/${crossId}`,
          contentType: "application/json; charset=utf-8",
          success
        });
      };
      this.retrieveCrossQuestions = (crossId, success) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.crossUrl}/${crossId}/questions`,
          contentType: "application/json; charset=utf-8",
          success
        });
      };
      this.getCrossDays = (crossId, success) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.crossUrl}/${crossId}/days`,
          contentType: "application/json; charset=utf-8",
          success
        });
      };
      this.saveAnswers = (crossId, answers, success, error) => {
        WarriorsGuild2.serviceBase.put({
          url: `${this.crossUrl}/${crossId}/answers`,
          data: ko.toJSON(answers),
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.completeCross = (crossId, answers, success, error) => {
        WarriorsGuild2.serviceBase.post({
          url: `${this.crossStatusUrl}/${crossId}/complete`,
          data: ko.toJSON(answers),
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.confirmCrossComplete = (approvalRecordId, success, error) => {
        WarriorsGuild2.serviceBase.post({
          url: `${this.crossStatusUrl}/${approvalRecordId}/confirmComplete`,
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.confirmCrossCheckpointComplete = (approvalRecordId, success, error) => {
        WarriorsGuild2.serviceBase.post({
          url: `${this.crossStatusUrl}/${approvalRecordId}/confirmComplete`,
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.returnCross = (crossId, success, error) => {
        WarriorsGuild2.serviceBase.post({
          url: `${this.crossStatusUrl}/${crossId}/return?reason=test`,
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.getPendingApprovals = (crossId, success, error) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.crossStatusUrl}/pendingapprovalsbycross/${crossId}`,
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.getUnassignedCrosses = (success, error) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.crossUrl}/unassigned`,
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.getCompletedCrosses = (warriorId, success, error) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.crossUrl}/byuser/${warriorId}/completed`,
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
    }
  }
  WarriorsGuild2.SettingsService = SettingsService;
})(WarriorsGuild || (WarriorsGuild = {}));
//# sourceMappingURL=settings.service.js.map
