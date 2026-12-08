var WarriorsGuild;
((WarriorsGuild2) => {
  class ProfileService {
    constructor() {
      this.profileUrl = "/api/profile";
      this.retrieveProfileData = (userId, success) => {
        WarriorsGuild2.serviceBase.get({
          url: `${this.profileUrl}/${userId}`,
          success
        });
      };
      this.setWarriorProfile = (warriorId) => {
        WarriorsGuild2.serviceBase.post({
          url: "/api/Profile/SetActiveWarrior",
          data: `"${warriorId}"`
        });
      };
      this.togglePreviewMode = (success, error) => {
        WarriorsGuild2.serviceBase.post({
          url: "/api/Profile/TogglePreviewMode",
          success,
          error
        });
      };
    }
  }
  WarriorsGuild2.ProfileService = ProfileService;
})(WarriorsGuild || (WarriorsGuild = {}));
(function __wgMerge__(g, ns) {
  g.WarriorsGuild = g.WarriorsGuild || {};
  for (var k in ns) g.WarriorsGuild[k] = ns[k];
})(typeof globalThis !== "undefined" ? globalThis : window, WarriorsGuild);
//# sourceMappingURL=profile.service.js.map
