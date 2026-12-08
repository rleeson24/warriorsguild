var WarriorsGuild;
((WarriorsGuild2) => {
  class DateConversion {
    static convertStringToNullableDate(dateString) {
      if (!dateString) return null;
      var d = new Date(dateString);
      var date = Date.UTC(
        d.getFullYear(),
        d.getMonth(),
        d.getDate(),
        d.getHours(),
        d.getMinutes(),
        d.getSeconds()
      );
      return new Date(date);
    }
  }
  WarriorsGuild2.DateConversion = DateConversion;
})(WarriorsGuild || (WarriorsGuild = {}));
(function __wgMerge__(g, ns) {
  g.WarriorsGuild = g.WarriorsGuild || {};
  for (var k in ns) g.WarriorsGuild[k] = ns[k];
})(typeof globalThis !== "undefined" ? globalThis : window, WarriorsGuild);
//# sourceMappingURL=dateConversion.js.map
