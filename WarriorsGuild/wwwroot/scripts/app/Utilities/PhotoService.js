var WarriorsGuild;
((WarriorsGuild2) => {
  class PhotosService {
    //public savePhoto: Function;
    constructor($http, $q) {
      var thisController = this;
      var accessToken = null;
      this.getPhotos = function(profileId) {
        var deferred = $q.defer();
        return $http.get("/api/Photos/GetPhotos/" + profileId, {
          headers: {
            "Authorization": "Bearer " + WarriorsGuild2.app.dataModel.getAccessToken()
          }
        }).success(function(response) {
          deferred.resolve(response);
        }).error(function(err, status) {
          deferred.reject(err);
        });
      };
      this.deletePhoto = function(id) {
        var deferred = $q.defer();
        return $http.delete("/api/Photos/Delete/" + id, {
          headers: {
            "Authorization": "Bearer " + WarriorsGuild2.app.dataModel.getAccessToken()
          }
        }).success(function(response) {
          deferred.resolve(response);
        }).error(function(err, status) {
          deferred.reject(err);
        });
      };
      return this;
    }
  }
  WarriorsGuild2.PhotosService = PhotosService;
})(WarriorsGuild || (WarriorsGuild = {}));
//# sourceMappingURL=PhotoService.js.map
