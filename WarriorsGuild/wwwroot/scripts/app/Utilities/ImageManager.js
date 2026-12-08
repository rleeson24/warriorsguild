var WarriorsGuild;
((WarriorsGuild2) => {
  let Utilities;
  ((Utilities2) => {
    class ImageManager {
      static fileUploadSuccess(response, parentId, imgSrcUrl, $form) {
        if ($form.data("fileClass") === "image") {
          var jImg = $form.closest(".image-upload").find("img");
          var fileNameWithExtension = imgSrcUrl.split("?")[0];
          var currentFileExtension = fileNameWithExtension.split(".").pop();
          var newFileExtension = $form[0][0].files[0].name.split(".").pop();
          var d = /* @__PURE__ */ new Date();
          jImg.attr("src", fileNameWithExtension.replace(currentFileExtension, newFileExtension) + "?" + d.getTime());
        }
        BootstrapAlert.success({
          title: "Upload Success!",
          message: "Your file was successfully uploaded"
        });
      }
      static fileUploadError(uploadFormId, xhr, status, error) {
        BootstrapAlert.warning({
          title: "Upload Failed!",
          message: !xhr.responseJSON ? "uh oh!" : xhr.responseJSON.message
        });
      }
      static getFileNameFromPath(filePath) {
        return filePath.match(/[^\/\\]+$/)[0];
      }
      static getFileExtension(filename, fileClass) {
        var allowedFileTypes = "";
        switch (fileClass) {
          case "image":
            allowedFileTypes = "jpg|jpeg|gif|png|bmp";
            break;
          case "pdf":
            allowedFileTypes = "pdf";
            break;
          case "any":
            allowedFileTypes = "jpg|jpeg|tif|tiff|gif|png|pdf|bmp";
            break;
        }
        var matchArray = filename.match(new RegExp(".(" + allowedFileTypes + ")$", "i"));
        return matchArray ? matchArray[0].toLowerCase() : null;
      }
      static bindFileChangeEvent(uploadFormId) {
        $("#" + uploadFormId + ' input[type="file"]').off("change", WarriorsGuild2.Utilities.ImageManager.onFileChange);
        $("#" + uploadFormId + ' input[type="file"]').on("change", WarriorsGuild2.Utilities.ImageManager.onFileChange);
      }
      static onFileChange(e) {
        if (e.type === e.originalEvent.type) {
          var filePath = $(e.currentTarget).val();
          var theForm = $(this).closest("form");
          var fileClass = theForm.data("fileClass");
          if (filePath !== "") {
            var filename = WarriorsGuild2.Utilities.ImageManager.getFileNameFromPath(filePath);
            var fileExt = WarriorsGuild2.Utilities.ImageManager.getFileExtension(filename, fileClass);
            if (fileExt !== null) {
              WarriorsGuild2.Utilities.ImageManager.SubmitForm(theForm);
            } else {
              switch (fileClass) {
                case "image":
                  alert("Valid file types are: .jpg, .jpeg, .png, .bmp");
                  break;
                case "pdf":
                  alert("File must be a .pdf");
                  break;
                case "any":
                  alert("Valid file types are: .pdf, .jpg, .jpeg, .tif, .tiff, .png, .bmp");
                  break;
              }
              return false;
            }
          }
        }
      }
      static SubmitForm(form) {
        form.submit();
      }
    }
    ImageManager.registerAjaxForm = (parentId, uploadFormId, imageUploadUrl, imgSrcUrl, fileClass, maxSize, app, successCallback) => {
      $("#" + uploadFormId).ajaxForm({
        //dataType: 'json',
        url: imageUploadUrl,
        headers: {
          "Authorization": "Bearer " + app.dataModel.getAccessToken()
        },
        beforeSubmit: function(formData, form, options) {
          options.extraData = {};
          var allFilesWithinParameters = true;
          var totalUploadSize = 0;
          formData.forEach((fileData) => {
            let fd = fileData;
            if (fd.type === "file") {
              var file = fd.value;
              if (fileClass === "image") {
                if (fileClass == "image" && !file.type.match("image.*")) {
                  BootstrapAlert.alert({
                    title: "Upload Failed!",
                    message: "You cannot upload this file because it\u2019s not an image."
                  });
                  allFilesWithinParameters = false;
                  return;
                }
              }
              totalUploadSize += file.size;
              if (maxSize !== null && totalUploadSize >= maxSize) {
                BootstrapAlert.alert({
                  title: "Upload Failed!",
                  message: "You cannot upload this file(s) because the size exceeds the maximum limit of " + maxSize / 1e3 + " KB."
                });
                allFilesWithinParameters = false;
                return;
              }
            }
          });
          return allFilesWithinParameters;
        },
        beforeSend: function(xhr, s) {
          xhr.headers = {
            Authorization: "Bearer " + app.dataModel.getAccessToken()
          };
        },
        success: function(responseText, statusText, xhr, $form) {
          WarriorsGuild2.Utilities.ImageManager.fileUploadSuccess(responseText, parentId, imgSrcUrl, $form);
          successCallback(xhr.responseJSON);
        },
        error: function(xhr, status, error) {
          WarriorsGuild2.Utilities.ImageManager.fileUploadError(uploadFormId, xhr, status, error);
        }
      });
      switch (fileClass) {
        //image, pdf, any
        case "image":
          $("#" + uploadFormId + " input[type='file']").attr("accept", ".jpg,.png");
          break;
        case "pdf":
          $("#" + uploadFormId + " input[type='file']").attr("accept", ".pdf");
          break;
        case "any":
          $("#" + uploadFormId + " input[type='file']").attr("accept", "*");
          break;
      }
      $("#" + uploadFormId).data("fileClass", fileClass);
      WarriorsGuild2.Utilities.ImageManager.bindFileChangeEvent(uploadFormId);
    };
    Utilities2.ImageManager = ImageManager;
  })(Utilities = WarriorsGuild2.Utilities || (WarriorsGuild2.Utilities = {}));
})(WarriorsGuild || (WarriorsGuild = {}));
$("div.triggerAttachment").on("click", () => {
  $(void 0).children('input[type="file"]').trigger("click");
});
(function __wgMerge__(g) {
  g.WarriorsGuild = g.WarriorsGuild || {};
  g.WarriorsGuild.Utilities = g.WarriorsGuild.Utilities || {};
  g.WarriorsGuild.Utilities.ImageManager = WarriorsGuild.Utilities.ImageManager;
})(typeof globalThis !== "undefined" ? globalThis : window);
//# sourceMappingURL=ImageManager.js.map
