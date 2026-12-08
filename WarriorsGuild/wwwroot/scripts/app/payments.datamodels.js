var WarriorsGuild;
((WarriorsGuild2) => {
  let Payments;
  ((Payments2) => {
    class ManageablePriceOption {
      constructor() {
        this.id = "";
        this.name = "";
        this.description = "";
        this.charge = 0;
        this.setupFee = 0;
        this.numberOfGuardians = 0;
        this.numberOfWarriors = 0;
        this.additionalGuardianCharge = 0;
        this.additionalWarriorCharge = 0;
        this.stripeStatus = WarriorsGuild2.WgStripeStatuses.STATUS_OPTION_INCOMPLETE;
        this.hasTrialPeriod = false;
        this.perks = [];
      }
    }
    Payments2.ManageablePriceOption = ManageablePriceOption;
    class SubscribeablePriceOption {
      constructor() {
        this.id = "";
        this.description = "";
        this.charge = 0;
        this.setupFee = 0;
        this.numberOfGuardians = 0;
        this.numberOfWarriors = 0;
        this.hasTrialPeriod = false;
        this.perks = [];
      }
    }
    Payments2.SubscribeablePriceOption = SubscribeablePriceOption;
    class AddOnPriceOption {
      constructor() {
        this.description = "";
        this.frequency = 0;
        this.charge = 0;
        this.currency = "usd";
        this.trialPeriodLength = 0;
        this.numberOfGuardians = 0;
        this.numberOfWarriors = 0;
      }
    }
    Payments2.AddOnPriceOption = AddOnPriceOption;
    class Subscription {
      constructor() {
        //cancelled
        //status
        this.additionalGuardians = 0;
        this.additionalCostPerGuardian = 0;
        this.additionalWarriors = 0;
        this.additionalCostPerWarrior = 0;
        this.paymentMethod = 0;
        this.charge = 0;
        //show
        this.trialPeriodLength = 0;
        this.numberOfGuardians = 0;
        this.numberOfWarriors = 0;
        this.setupFee = 0;
        //hasTrialPeriod
        this.perks = [];
        this.users = [];
      }
    }
    Payments2.Subscription = Subscription;
    class ReadOnlySubscription {
      constructor() {
        //cancelled
        //status
        this.additionalGuardians = 0;
        this.additionalWarriors = 0;
        this.paymentMethod = 0;
        //show
        this.trialPeriodLength = 0;
        this.numberOfGuardians = 0;
        this.numberOfWarriors = 0;
        //hasTrialPeriod
        this.perks = [];
        this.guardianUsers = [];
        this.warriorUsers = [];
      }
    }
    Payments2.ReadOnlySubscription = ReadOnlySubscription;
    let Frequency;
    ((Frequency2) => {
      Frequency2[Frequency2["Monthly"] = 0] = "Monthly";
      Frequency2[Frequency2["Yearly"] = 1] = "Yearly";
    })(Frequency = Payments2.Frequency || (Payments2.Frequency = {}));
    class SubscriptionUser {
    }
    Payments2.SubscriptionUser = SubscriptionUser;
    class Perk {
    }
    Payments2.Perk = Perk;
  })(Payments = WarriorsGuild2.Payments || (WarriorsGuild2.Payments = {}));
})(WarriorsGuild || (WarriorsGuild = {}));
//# sourceMappingURL=payments.datamodels.js.map
