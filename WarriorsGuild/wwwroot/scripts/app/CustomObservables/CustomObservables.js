/*!currencyObservable*/
var WarriorsGuild;
((WarriorsGuild2) => {
  class KnockoutCustomObservables {
    constructor() {
      this.currencyComputed = function() {
        return /* @__PURE__ */ function($) {
          var cleanInput = (value) => {
            if (value !== void 0 && value !== null) {
              value = value.toString();
              value = value.replace("$", "");
              let floatValue = parseFloat(value);
              return floatValue;
            }
            return 0;
          }, format = (value) => {
            try {
              var parts = value.toFixed(2).split(".");
              parts[0] = parts[0].replace(/\B(?=(\d{3})+(?!\d))/g, ",");
              return "$" + parts.join(".");
            } catch (ex) {
              return "";
            }
          };
          return function(initialValue) {
            let raw = typeof initialValue === "function" ? ko.pureComputed(initialValue, arguments[1]) : ko.observable(cleanInput(initialValue));
            let publicFn = ko.computed({
              read: () => {
                return raw();
              },
              write: (value) => {
                let input = cleanInput(value);
                raw(input);
              }
            }, this);
            publicFn["formatted"] = ko.computed({
              read: () => {
                return format(raw());
              }
              //, write: function ( value ) { raw( cleanInput( value ) ); }
            });
            publicFn["type"] = "currencyObservable";
            return publicFn;
          };
        }(jQuery);
      }();
      this.numericComputed = function() {
        return /* @__PURE__ */ function($) {
          return function(initialValue) {
            var _actual = ko.observable(initialValue);
            var result = ko.computed({
              read: function() {
                return _actual();
              },
              write: function(newValue) {
                var parsedValue = parseFloat(newValue);
                _actual(isNaN(parsedValue) ? newValue : parsedValue);
              }
            });
            return result;
          };
        }(jQuery);
      }();
      this.phoneComputed = function() {
        return /* @__PURE__ */ function($) {
          var cleanInput = function(value) {
            return value ? value.replace(/[\(\)\-\_ ]/g, "") : "";
          }, format = function(value) {
            if (value === void 0) {
              value = "";
            }
            if (value.length > 0) {
              if (value.length > 6) {
                return "(" + value.substr(0, 3) + ") " + value.substr(3, 3) + "-" + value.substr(6);
              } else if (value.length > 3) {
                return "(" + value.substr(0, 3) + ") " + value.substr(3);
              } else {
                return "(" + (value + "   ").substr(0, 3) + ")";
              }
            }
            return "";
          };
          return function(initialValue) {
            var raw = typeof initialValue === "function" ? ko.pureComputed(initialValue) : ko.observable(initialValue);
            var publicFn = ko.computed({
              read: function() {
                return raw();
              },
              write: function(value) {
                raw(cleanInput(value));
              }
            });
            publicFn["formatted"] = ko.computed({
              read: function() {
                return format(raw());
              },
              write: function(value) {
                raw(cleanInput(value));
              }
            });
            publicFn["type"] = "phoneObservable";
            return publicFn;
          };
        }(jQuery);
      }();
    }
  }
  WarriorsGuild2.KnockoutCustomObservables = KnockoutCustomObservables;
})(WarriorsGuild || (WarriorsGuild = {}));
window["koCustom"] = new WarriorsGuild.KnockoutCustomObservables();
//# sourceMappingURL=CustomObservables.js.map
