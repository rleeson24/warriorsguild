using WarriorsGuild.Crosses.Models;
using WarriorsGuild.Data.Models.Crosses;
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Ranks.ViewModels;

namespace WarriorsGuild.Models.Guardian
{
    public class GuardianDashboardViewModel
    {
        public GuardianSummaryViewModel Guardian { get; set; } = new GuardianSummaryViewModel();
        public IEnumerable<Ring> CompletedPlatinumRings { get; set; } = Array.Empty<Ring>();
        public IEnumerable<PinnedRing> PinnedRings { get; set; } = Array.Empty<PinnedRing>();
        public IEnumerable<GuardianDashboardWarriorViewModel> Warriors { get; set; } = Array.Empty<GuardianDashboardWarriorViewModel>();
    }

    public class GuardianDashboardWarriorViewModel
    {
        public string Id { get; set; } = default!;
        public string Name { get; set; } = default!;
        public string Username { get; set; } = default!;
        public string AvatarSrc { get; set; } = string.Empty;
        public MyRankViewModel Rank { get; set; } = new MyRankViewModel();
        public IEnumerable<PinnedRing> PinnedRings { get; set; } = Array.Empty<PinnedRing>();
        public IEnumerable<PinnedCross> PinnedCrosses { get; set; } = Array.Empty<PinnedCross>();
        public IEnumerable<Ring> CompletedRings { get; set; } = Array.Empty<Ring>();
        public IEnumerable<CrossViewModel> CompletedCrosses { get; set; } = Array.Empty<CrossViewModel>();
        public WarriorsGuild.Ranks.ViewModels.PendingApprovalDetail? PendingRankApproval { get; set; }
        public IEnumerable<WarriorsGuild.Rings.Models.Status.PendingApprovalDetail> PendingRingApprovals { get; set; } = Array.Empty<WarriorsGuild.Rings.Models.Status.PendingApprovalDetail>();
        public IEnumerable<WarriorsGuild.Crosses.Crosses.Status.PendingApprovalDetail> PendingCrossApprovals { get; set; } = Array.Empty<WarriorsGuild.Crosses.Crosses.Status.PendingApprovalDetail>();
    }
}
