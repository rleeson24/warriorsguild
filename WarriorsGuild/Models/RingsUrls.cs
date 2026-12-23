namespace WarriorsGuild.Models
{
    public class RingsUrls
    {
        public string? ImageUploadBaseUrl { get; set; }
        public string? UploadGuideUrl { get; set; }
        public string? DownloadGuideUrl { get; internal set; }
        public string? ImageBaseUrl { get; internal set; }
        public string? ProofOfCompletionUrl { get; internal set; }
    }
}
