
using Microsoft.AspNetCore.Mvc;

namespace WarriorsGuild.Controllers
{
    public class RingsController : Controller
    {
        public ActionResult Index()
        {
            var urls = new Models.RingsUrls();
            urls.ImageUploadBaseUrl = "api/rings/UploadImage";
            urls.UploadGuideUrl = "api/rings/UploadGuide";
            urls.DownloadGuideUrl = "api/rings/guide";
            urls.ImageBaseUrl = "/images/rings";
            urls.ProofOfCompletionUrl = "/api/ringstatus/proofofcompletion";
            return View( urls );
        }
    }
}
