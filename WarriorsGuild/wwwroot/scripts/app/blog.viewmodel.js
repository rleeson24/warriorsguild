var WarriorsGuild;
((WarriorsGuild2) => {
  class BlogViewModel {
    constructor(app, dataModel) {
      var self = this;
      this.dataModel = {
        BlogEntries: ko.observableArray([]),
        BlogEntry: ko.observable(),
        RetrievingPlans: ko.observable(false)
      };
      self.retrievePlansFailure = ko.observable(false);
      this.dataModel.BlogEntries = ko.observableArray([]);
      Sammy(function() {
        this.get("/Blog/:blogId", function() {
          this.app.runRoute("get", "/blog/" + this.params["blogId"]);
        });
        this.get("/blog/:blogId", function() {
          self.dataModel.BlogEntries.removeAll();
        });
        this.get("#blog", function() {
          self.dataModel.BlogEntry(null);
        });
        this.get("/Blog", function() {
          this.app.runRoute("get", "/blog");
        });
        this.get("/blog", function() {
          this.app.runRoute("get", "#blog");
        });
      });
    }
  }
  WarriorsGuild2.BlogViewModel = BlogViewModel;
})(WarriorsGuild || (WarriorsGuild = {}));
WarriorsGuild.app.addViewModel({
  name: "Blog",
  bindingMemberName: "blog",
  factory: WarriorsGuild.BlogViewModel,
  allowUnauthorized: true
});
//# sourceMappingURL=blog.viewmodel.js.map
