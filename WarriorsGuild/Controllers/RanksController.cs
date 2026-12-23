
using Microsoft.AspNetCore.Mvc;

namespace WarriorsGuild.Controllers
{
    public class RanksController : Controller
    {
        public ActionResult Index()
        {
            var urls = new Models.RanksUrls();
            urls.ImageUploadBaseUrl = "api/ranks/UploadImage";
            urls.UploadGuideUrl = "api/ranks/UploadGuide";
            urls.DownloadGuideUrl = "api/ranks/Guide";
            urls.ImageBaseUrl = "/images/ranks";
            urls.ProofOfCompletionUrl = "/api/rankstatus/proofofcompletion";
            return View( urls );
        }
    }
}
