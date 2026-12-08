$(function() {
  var wgApp = (typeof globalThis !== "undefined" ? globalThis : window).WarriorsGuild.app;
  wgApp.initialize();
  ko.bindingHandlers.imageUploader = {
    init: function(element, valueAccessor, allBindings, viewModel, bindingContext) {
      var values = valueAccessor();
      var modelId = "fileUploadForm" + values.key;
      element.id = modelId;
      let parentId = null;
      if (typeof viewModel.id === "function") {
        parentId = viewModel.id();
      } else {
        parentId = viewModel.id;
      }
      let imgSrcAttr = null;
      if (values.fileClass === "image") {
        if (viewModel.imgSrcAttr) {
          imgSrcAttr = viewModel.imgSrcAttr();
        } else if (viewModel.AvatarSrc) {
          imgSrcAttr = viewModel.AvatarSrc();
        }
      }
      WarriorsGuild.Utilities.ImageManager.registerAjaxForm(parentId, modelId, values.postUrl, imgSrcAttr, values.fileClass, values.maxSize, wgApp, values.successCallBack);
    },
    update: function(element, valueAccessor, allBindings, viewModel, bindingContext) {
      var values = valueAccessor();
      var modelId = "fileUploadForm" + values.key;
      element.id = modelId;
      let parentId = null;
      if (typeof viewModel.id === "function") {
        parentId = viewModel.id();
      } else {
        parentId = viewModel.id;
      }
      let imgSrcAttr = null;
      if (values.fileClass === "image") {
        if (viewModel.imgSrcAttr) {
          imgSrcAttr = viewModel.imgSrcAttr();
        } else if (viewModel.AvatarSrc) {
          imgSrcAttr = viewModel.AvatarSrc();
        }
      }
      WarriorsGuild.Utilities.ImageManager.registerAjaxForm(parentId, modelId, values.postUrl, imgSrcAttr, values.fileClass, values.maxSize, wgApp, values.successCallBack);
    }
  };
  $(".nav").find('li a[href="' + window.location.pathname + '"]').parents("li").addClass("active");
  $(".nav li").not(".dropdown").click(function() {
    $(".navbar-collapse").toggle();
  });
  ko.validation.init({ grouping: { observable: false } });
  ko.applyBindings(wgApp, document.body);
});
//# sourceMappingURL=_run.js.map
