var WarriorsGuild;
((WarriorsGuild2) => {
  class RankService {
    constructor() {
      this.rankUrl = "/api/ranks";
      this.rankStatusUrl = "/api/rankstatus";
      this.getRanks = (success, error) => {
        WarriorsGuild2.serviceBase.get({
          url: this.rankUrl,
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.getPublicRank = (success, error) => {
        WarriorsGuild2.serviceBase.get({
          url: rankUrls.publicRankUrl,
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.getRankDetail = (rankId, success, error) => {
        WarriorsGuild2.serviceBase.get({
          url: this.rankUrl + "/" + rankId,
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.retrieveRankRequirements = (rankId, success, error) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.rankUrl}/${rankId}/requirements`,
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.getPendingApprovals = (rankId, success, error) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.rankStatusUrl}/approvalsForRank/${rankId}`,
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.markRequirementComplete = (rankId, rankRequirementId, success, error) => {
        WarriorsGuild2.serviceBase.post({
          url: `${this.rankStatusUrl}/RecordCompletion`,
          data: ko.toJSON({ RankRequirementId: rankRequirementId, RankId: rankId }),
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.markRequirementCompleteByGuardian = (rankId, rankRequirementId, success, error) => {
        WarriorsGuild2.serviceBase.post({
          url: `${this.rankStatusUrl}/RecordCompletionAsGuardian`,
          data: ko.toJSON({ RankRequirementId: rankRequirementId, RankId: rankId }),
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.create = (model, success, error) => {
        WarriorsGuild2.serviceBase.post({
          url: this.rankUrl,
          data: ko.toJSON(model),
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.update = (model, success, error) => {
        WarriorsGuild2.serviceBase.put({
          url: `${this.rankUrl}/${model.Id}`,
          data: ko.toJSON(model),
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.saveNewRankOrder = (rankOrder, success, error) => {
        WarriorsGuild2.serviceBase.post({
          async: false,
          timeout: 5e3,
          url: `${rankUrls.ranksUrl}/Order`,
          data: ko.toJSON(rankOrder),
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.returnToWarrior = (approvalRecordId, reasonForReturn, success, error) => {
        WarriorsGuild2.serviceBase.post({
          url: `${this.rankStatusUrl}/${approvalRecordId}/return?reason=${reasonForReturn}`,
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
      this.confirmRankCompletion = (approvalRecordId, success, error) => {
        WarriorsGuild2.serviceBase.post({
          url: `${this.rankStatusUrl}/${approvalRecordId}/ApproveProgress`,
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
    }
  }
  WarriorsGuild2.RankService = RankService;
})(WarriorsGuild || (WarriorsGuild = {}));
(function __wgMerge__(g, ns) {
  g.WarriorsGuild = g.WarriorsGuild || {};
  for (var k in ns) g.WarriorsGuild[k] = ns[k];
})(typeof globalThis !== "undefined" ? globalThis : window, WarriorsGuild);
//# sourceMappingURL=rank.service.js.map
