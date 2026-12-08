var WarriorsGuild;
((WarriorsGuild2) => {
  class CustomCheckbox {
    constructor(params) {
      this.text = params.text;
      this.id = params.id;
      this.checked = params.checked;
      this.data = params.data;
    }
  }
  WarriorsGuild2.CustomCheckbox = CustomCheckbox;
})(WarriorsGuild || (WarriorsGuild = {}));
ko.components.register("custom-checkbox", {
  viewModel: WarriorsGuild.CustomCheckbox,
  template: `<div class="check">
	<div class="squaredThree">
		<input type="checkbox" data-bind="attr: { id: id },
							checked: checked" />
		<label data-bind="attr: { for: id }"></label>
	</div>
</div>
<label data-bind="attr: { for: id }, text: text"></label>
<!-- ko template: { nodes: $componentTemplateNodes, data: data } --><!-- /ko -->
`
});
(function __wgMerge__(g, ns) {
  g.WarriorsGuild = g.WarriorsGuild || {};
  for (var k in ns) g.WarriorsGuild[k] = ns[k];
})(typeof globalThis !== "undefined" ? globalThis : window, WarriorsGuild);
//# sourceMappingURL=customCheckbox.component.js.map
