var WarriorsGuild;
((WarriorsGuild2) => {
  class SubscriptionsViewModel {
    constructor(app) {
      this.getMySubscription = () => {
        var self = this;
        $.ajax({
          method: "get",
          url: self.dataModel.SubscriptionsUrl + "/mine",
          contentType: "application/json; charset=utf-8",
          headers: {
            "Authorization": "Bearer " + self.app.dataModel.getAccessToken()
          },
          success: function(data) {
            var model = self.createReadOnlySubscription(data);
            self.dataModel.CurrentSubscription(model);
          },
          error: function(err) {
            if (err.status != 404) {
              BootstrapAlert.alert({
                title: "Retrieve Failed!",
                message: "An error occurred retrieving your subscription" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
              });
            } else {
              BootstrapAlert.info({
                title: "No Active Subscription!",
                message: "You have no active subscription.  Subscribe below."
              });
            }
          }
        });
      };
      //subscribe = ( planId: String ): void => {
      //	var self = this;
      //	$.ajax( {
      //		method: 'post',
      //		url: self.dataModel.SubscriptionsUrl + '/Subscribe?planId=' + planId,
      //		contentType: "application/json; charset=utf-8",
      //		headers: {
      //			'Authorization': 'Bearer ' + self.app.dataModel.getAccessToken()
      //		},
      //		success: function ( data: string ) {
      //			window.location.assign( data );
      //			//self.dataModel.RetrievingPlans( false );
      //		},
      //		error: function ( err: JQueryXHR ) {
      //			self.actionFailureMessage( 'Subscribe attempt failed' );
      //			if ( err.responseJSON != null ) {
      //				self.actionFailureMessage( self.actionFailureMessage() + WarriorsGuild.ParseResponseErrorWithLeadingPeriod(err) );
      //			}
      //			self.showSaveFailure( true );
      //			self.dataModel.RetrievingPlans( false );
      //		},
      //	} );
      //};
      this.unsubscribe = () => {
        var self = this;
        $.ajax({
          method: "post",
          url: self.dataModel.SubscriptionsUrl + "/Unsubscribe",
          contentType: "application/json; charset=utf-8",
          headers: {
            "Authorization": "Bearer " + self.app.dataModel.getAccessToken()
          },
          success: function(data) {
            self.dataModel.CurrentSubscription(null);
          },
          error: function(err) {
            BootstrapAlert.alert({
              title: "Cancel Subscription Failed!",
              message: "Subscription cancellation failed" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
            });
            self.dataModel.RetrievingPlans(false);
          }
        });
      };
      this.createReadOnlySubscription = (data) => {
        let model = new WarriorsGuild2.Payments.ReadOnlySubscription();
        model.nextPaymentDue = new Date(data.nextPaymentDue);
        model.dateCreated = new Date(data.dateCreated);
        model.lastPaid = new Date(data.lastPaid);
        model.additionalGuardians = data.additionalGuardians;
        model.setupFee = koCustom.currencyComputed(data.setupFee);
        model.charge = koCustom.currencyComputed(data.charge);
        model.additionalCostPerGuardian = koCustom.currencyComputed(data.additionalCostPerGuardian);
        model.totalAdditionalGuardianCost = koCustom.currencyComputed(data.additionalCostPerGuardian * data.additionalGuardians);
        model.additionalCostPerWarrior = koCustom.currencyComputed(data.additionalCostPerWarrior);
        model.totalAdditionalWarriorCost = koCustom.currencyComputed(data.additionalCostPerWarrior * data.additionalWarriors);
        model.totalPeriodicCharge = koCustom.currencyComputed(this.sumCurrency(data.charge, data.additionalGuardians * data.additionalCostPerGuardian, data.additionalWarriors * data.additionalCostPerWarrior));
        model.additionalWarriors = data.additionalWarriors;
        model.paymentMethod = data.paymentMethod;
        model.stripeSubscriptionId = data.stripeSubscriptionId;
        model.priceOptionId = data.priceOptionId;
        model.description = data.description;
        model.frequency = data.frequency;
        model.currency = data.currency;
        model.trialPeriodLength = data.trialPeriodLength;
        model.numberOfGuardians = data.numberOfGuardians;
        model.numberOfWarriors = data.numberOfWarriors;
        model.perks = data.perks;
        model.guardianUsers = $.grep(data.users, function(item) {
          return item.isGuardian;
        });
        model.warriorUsers = $.grep(data.users, function(item) {
          return item.isWarrior;
        });
        return model;
      };
      this.sumCurrency = (...numbers) => {
        var result = 0;
        for (var i = 0; i < numbers.length; i++) {
          result += numbers[i] * 100;
        }
        return result / 100;
      };
      this.prepareStripeControls = function(publishableKey) {
        var self = this;
        self.stripeControl = new WarriorsGuild2.WgStripe();
        self.stripeControl.prepareStripeControls(publishableKey);
        self.stripeControl.config.tokenHandler = self.stripeTokenHandler;
      };
      this.stripeTokenHandler = (token) => {
        let self = this;
        $.post({
          url: "/api/Subscription/",
          contentType: "application/json; charset=utf-8",
          data: JSON.stringify({
            BasePlanId: self.dataModel.SelectedPriceOption().id,
            NumberOfAdditionalWarriors: self.dataModel.SelectedPriceOption().additionalWarriorPlan.quantity(),
            NumberOfAdditionalGuardians: self.dataModel.SelectedPriceOption().additionalGuardianPlan.quantity(),
            StripePaymentToken: token
          }),
          headers: {
            "Authorization": "Bearer " + self.app.dataModel.getAccessToken()
          }
        }).then(
          function(data) {
            var model = self.createReadOnlySubscription(data);
            self.dataModel.CurrentSubscription(model);
            BootstrapAlert.success({
              title: "Subscription Complete!",
              message: "Your subscription was successfully created.  Enjoy your Warriors Guild experience!"
            });
            self.stripeControl.endSubmitSuccess();
          },
          function(err, status) {
            if (err.status === 404) {
              BootstrapAlert.alert({
                title: "Create Subscription Failed!",
                message: "Your subscription was not successfully created and no charge was placed on your account.  If you continue to have this problem, please notify us using the Contact page." + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
              });
            } else {
              BootstrapAlert.alert({
                title: "Create Subscription Failed!",
                message: "Your subscription was not successfully created and no charge was placed on your account.  Please try again" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
              });
            }
            self.stripeControl.endSubmitFailure(err.responseJSON != null ? "  " + err.responseJSON.message : null);
          }
        );
      };
      this.app = app;
      var self = this;
      this.dataModel = {
        SubscriptionsUrl: paymentUrls.subscriptionsUrl,
        PriceOptionsUrl: paymentUrls.priceOptionsUrl,
        PriceOptions: ko.observableArray(),
        RetrievingPlans: ko.observable(false),
        SelectedPriceOption: ko.observable(null),
        CurrentSubscription: ko.observable()
      };
      self.prepareStripeControls(stripePublishableKey);
      app.prepareAjax();
      Sammy(function() {
        this.get("#paymentOptions", function(routeParams) {
          self.dataModel.RetrievingPlans(true);
          self.getMySubscription();
          $.ajax({
            method: "get",
            url: self.dataModel.PriceOptionsUrl,
            contentType: "application/json; charset=utf-8",
            headers: {
              "Authorization": "Bearer " + app.dataModel.getAccessToken()
            },
            success: function(data) {
              self.dataModel.PriceOptions.removeAll();
              var subscribedPriceOptionId = "";
              $.each(data, function(i, d) {
                d["PeriodicPaymentDollar"] = Math.floor(d.charge);
                d["PeriodicPaymentCents"] = Math.floor((d.charge - Math.floor(d.charge)) * 100);
                d.additionalGuardianPlan["quantity"] = ko.observable(0);
                d.additionalGuardianPlan["formattedCharge"] = koCustom.currencyComputed(d.additionalGuardianPlan.charge);
                d.additionalGuardianPlan["totalCharge"] = koCustom.currencyComputed(function() {
                  return this.charge * 100 * this.quantity() / 100;
                }, d.additionalGuardianPlan);
                d.additionalWarriorPlan["quantity"] = ko.observable(0);
                d.additionalWarriorPlan["formattedCharge"] = koCustom.currencyComputed(d.additionalWarriorPlan.charge);
                d.additionalWarriorPlan["totalCharge"] = koCustom.currencyComputed(function() {
                  return this.charge * 100 * this.quantity() / 100;
                }, d.additionalWarriorPlan);
                d["formattedCharge"] = koCustom.currencyComputed(d.charge);
                d["formattedSetupFee"] = koCustom.currencyComputed(d.setupFee);
                d["subTotal"] = koCustom.currencyComputed(
                  function() {
                    return self.sumCurrency(this.charge, this.additionalGuardianPlan.totalCharge(), this.additionalWarriorPlan.totalCharge());
                  },
                  d
                );
                d["totalCharge"] = koCustom.currencyComputed(
                  function() {
                    return self.sumCurrency(this.setupFee, this.subTotal());
                  },
                  d
                );
                self.dataModel.PriceOptions.push(d);
                if (d.id === routeParams.params.pageLoadPriceOptionId) {
                  self.dataModel.SelectedPriceOption(d);
                }
              });
              self.dataModel.RetrievingPlans(false);
            },
            error: function(err) {
              BootstrapAlert.alert({
                title: "Retrieve Failed!",
                message: "The Payment Plans could not be retrieved" + WarriorsGuild2.ParseResponseErrorWithLeadingPeriod(err)
              });
              self.dataModel.RetrievingPlans(false);
            }
          });
        });
        this.get("/Subscription", function() {
          this.app.runRoute("get", "#paymentOptions");
        });
        this.get("/subscription", function() {
          this.app.runRoute("get", "#paymentOptions");
        });
        this.get("/Subscription/:pageLoadPriceOptionId", function() {
          let pageLoadPriceOptionId = this.params["pageLoadPriceOptionId"];
          this.app.runRoute("get", "#paymentOptions", { "pageLoadPriceOptionId": pageLoadPriceOptionId });
        });
      });
    }
  }
  WarriorsGuild2.SubscriptionsViewModel = SubscriptionsViewModel;
})(WarriorsGuild || (WarriorsGuild = {}));
class PriceOptionsDataModel {
}
WarriorsGuild.app.addViewModel({
  name: "Subscriptions",
  bindingMemberName: "subscriptions",
  factory: WarriorsGuild.SubscriptionsViewModel
});
//# sourceMappingURL=subscriptions.viewmodel.js.map
