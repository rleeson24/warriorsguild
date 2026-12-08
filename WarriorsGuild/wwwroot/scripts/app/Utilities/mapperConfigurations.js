var WarriorsGuild;
((WarriorsGuild2) => {
  class KnockoutMapperConfigurations {
  }
  KnockoutMapperConfigurations.koCrossMapperConfiguration = /* @__PURE__ */ (() => {
    return {
      "completedAt": {
        update: function(options) {
          return WarriorsGuild2.DateConversion.convertStringToNullableDate(options.data);
        }
      },
      "approvedAt": {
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
      }
    };
  })();
  WarriorsGuild2.KnockoutMapperConfigurations = KnockoutMapperConfigurations;
})(WarriorsGuild || (WarriorsGuild = {}));
//# sourceMappingURL=mapperConfigurations.js.map
