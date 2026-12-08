var WarriorsGuild;
((WarriorsGuild2) => {
  class WgStripe {
    constructor() {
      this.prepareStripeControls = function(publishableKey) {
        if ((typeof isGuardian === "undefined" || !isGuardian) && (typeof isAdmin === "undefined" || !isAdmin)) return;
        var self = this;
        this.stripe = Stripe(publishableKey);
        var stripe = this.stripe;
        var style = {
          base: {
            // Add your base input styles here. For example:
            fontSize: "16px",
            color: "#32325d"
          }
        };
        var elementStyles = {
          base: {
            color: "#32325D",
            fontWeight: 500,
            fontFamily: "Inter UI, Open Sans, Segoe UI, sans-serif",
            fontSize: "16px",
            fontSmoothing: "antialiased",
            "::placeholder": {
              color: "#CFD7DF"
            }
          },
          invalid: {
            color: "#E25950"
          }
        };
        var elementClasses = {};
        var elements = stripe.elements({
          fonts: [
            {
              cssSrc: "https://fonts.googleapis.com/css?family=Quicksand"
            }
          ],
          // Stripe's examples are localized to specific languages, but if
          // you wish to have Elements automatically detect your user's locale,
          // use `locale: 'auto'` instead.
          locale: "auto"
          //window.__exampleLocale,
        });
        var card = elements.create("card", {
          style: elementStyles,
          classes: elementClasses
        });
        card.mount("#card-element");
        card.addEventListener("change", function(event) {
          var displayError = document.getElementById("card-errors");
          if (event.error) {
            displayError.textContent = event.error.message;
          } else {
            displayError.textContent = "";
          }
        });
        var errorElement = document.getElementById("card-errors");
        var paymentForm = document.querySelector(self.config.formId + " .example");
        var form = document.querySelector(self.config.formId + " form");
        form.addEventListener("submit", function(event) {
          event.preventDefault();
          paymentForm.classList.add("submitting");
          disableInputs();
          stripe.createToken(card).then(function(result) {
            if (result.error) {
              errorElement.textContent = result.error.message;
              paymentForm.classList.remove("submitting");
            } else {
              self.config.tokenHandler(result.token.id);
            }
          });
        });
        function disableInputs() {
          Array.prototype.forEach.call(
            form.querySelectorAll(
              "input[type='text'], input[type='email'], input[type='tel']"
            ),
            function(input) {
              input.setAttribute("disabled", "true");
            }
          );
        }
      };
      this.beginSubmit = () => {
      };
      this.endSubmitSuccess = () => {
        var self = this;
        var paymentForm = document.querySelector(self.config.formId + " .example");
        paymentForm.classList.remove("submitting");
        paymentForm.classList.add("submitted");
        self.enableInputs();
      };
      this.endSubmitFailure = (errorMsg) => {
        var self = this;
        var paymentForm = document.querySelector(self.config.formId + " .example");
        paymentForm.classList.remove("submitting");
        var errorElement = document.getElementById("card-errors");
        errorElement.textContent = errorMsg;
        self.enableInputs();
      };
      this.enableInputs = () => {
        var self = this;
        var form = document.querySelector(self.config.formId + " form");
        Array.prototype.forEach.call(
          form.querySelectorAll(
            "input[type='text'], input[type='email'], input[type='tel']"
          ),
          function(input) {
            input.removeAttribute("disabled");
          }
        );
      };
      this.config = new WgStripeConfig();
    }
  }
  WarriorsGuild2.WgStripe = WgStripe;
  class WgStripeStatuses {
  }
  WgStripeStatuses.STATUS_OPTION_INCOMPLETE = "Incomplete";
  WgStripeStatuses.STATUS_OPTION_CREATED = "Created";
  WgStripeStatuses.STATUS_OPTION_ACTIVE = "Active";
  WgStripeStatuses.STATUS_OPTION_INACTIVE = "Inactive";
  WgStripeStatuses.STATUS_OPTION_DELETED = "Deleted";
  WarriorsGuild2.WgStripeStatuses = WgStripeStatuses;
  class WgStripeConfig {
    constructor() {
      this.formId = "#payment-form";
    }
  }
  WarriorsGuild2.WgStripeConfig = WgStripeConfig;
})(WarriorsGuild || (WarriorsGuild = {}));
//# sourceMappingURL=wg.stripe.js.map
