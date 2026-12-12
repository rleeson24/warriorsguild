using WarriorsGuild.Data.Models.Rings.Status;

namespace WarriorsGuild.Rings.Models.Status
{
    public class RingSubmissionResult
    {
        public bool Success { get; set; }
        public string Error { get; set; }
        public RingApproval Approval { get; set; }
    }
}
