var WarriorsGuild;
((WarriorsGuild2) => {
  class RingService {
    constructor() {
      this.ringUrl = "/api/rings";
      this.ringStatusUrl = "/api/ringstatus";
      this.getCompletedRings = (warriorId, success, error) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.ringUrl}/byuser/${warriorId}/completed`,
          contentType: "application/json; charset=utf-8",
          success,
          error
        });
      };
    }
  }
  WarriorsGuild2.RingService = RingService;
})(WarriorsGuild || (WarriorsGuild = {}));
//# sourceMappingURL=ring.service.js.map
