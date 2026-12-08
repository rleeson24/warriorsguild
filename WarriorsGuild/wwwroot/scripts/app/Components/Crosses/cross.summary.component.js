var WarriorsGuild;
((WarriorsGuild2) => {
  class CrossSummaryViewModel {
    constructor(params) {
      this.cross = ko.observable(new WarriorsGuild2.ObservableCross());
      this.days = ko.observableArray([]);
      this.daysCompleteMessage = ko.pureComputed(() => {
        return `${this.days().filter((d) => d.warriorCompleted()).length} of ${this.days().length} days completed`;
      });
      this.percentWeightPerCheckpoint = ko.pureComputed(() => {
        let result = 0;
        if (this.days() !== null) {
          result = this.days().filter((d) => d.isCheckpoint()).length;
        }
        return result;
      });
      this.allDaysComplete = () => {
        return !this.days().some((d) => d.completedAt() === null);
      };
      this.getCrossDetail = (id) => {
        let self = this;
        this.crossService.getCrossDetail(
          id,
          function(data) {
            ko.mapping.fromJS(data, WarriorsGuild2.KnockoutMapperConfigurations.koCrossMapperConfiguration, self.cross());
            self.getCrossDays();
          }
        );
      };
      this.getCrossDays = () => {
        var self = this;
        self.days.removeAll();
        this.crossService.getCrossDays(
          this.cross().id(),
          (data) => {
            $.each(data, (i, day) => {
              var oDay = new WarriorsGuild2.ObservableCrossDay();
              oDay.approvedAt(WarriorsGuild2.DateConversion.convertStringToNullableDate(day.approvedAt));
              oDay.completedAt(WarriorsGuild2.DateConversion.convertStringToNullableDate(day.completedAt));
              self.days.push(oDay);
            });
          }
        );
      };
      this.crossId = params.crossId;
      this.crossService = new WarriorsGuild2.CrossService();
      this.getCrossDetail(this.crossId());
      this.hasActiveSubscription = params.hasActiveSubscription;
      this.userIsWarrior = params.userIsWarrior;
      this.userIsGuardian = params.userIsGuardian;
      this.crossId.subscribe((newValue) => {
        this.getCrossDetail(newValue);
      });
      this.warriorCompleted = ko.pureComputed(() => {
        return this.cross().warriorCompleted();
      });
      this.name = ko.pureComputed(() => {
        return this.cross().name();
      });
      this.imgSrcAttr = ko.pureComputed(() => {
        return this.cross().imgSrcAttr();
      });
    }
  }
  WarriorsGuild2.CrossSummaryViewModel = CrossSummaryViewModel;
})(WarriorsGuild || (WarriorsGuild = {}));
ko.components.register("cross-summary", {
  viewModel: WarriorsGuild.CrossSummaryViewModel,
  template: `
                <h3><img style="height:40px" data-bind="attr: { src: imgSrcAttr, alt: name, title: name }" /><span data-bind="text: name"></span></h3>
                <h3 data-bind="if: allDaysComplete() && warriorCompleted()">Complete</h3>
                <div data-bind="if: !warriorCompleted()">
                    <h3 data-bind="text: daysCompleteMessage()"></h3>
                </div>
                <h3 data-bind="if: allDaysComplete() && !warriorCompleted()">Summary Pending</h3>
            `
});
//# sourceMappingURL=cross.summary.component.js.map
