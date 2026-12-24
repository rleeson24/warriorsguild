using WarriorsGuild.Crosses.Models;
using WarriorsGuild.Data.Models.Crosses;
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Ranks.ViewModels;

namespace WarriorsGuild.Models
{
    public class ProfileProgressViewModel
    {
        public MyRankViewModel Rank { get; set; } = new MyRankViewModel();
        public IEnumerable<RankRequirementViewModel> Requirements { get; set; } = Array.Empty<RankRequirementViewModel>();
        public IEnumerable<PinnedRing> PinnedRings { get; set; } = Array.Empty<PinnedRing>();
        public IEnumerable<PinnedCross> PinnedCrosses { get; set; } = Array.Empty<PinnedCross>();
        public IEnumerable<Ring> CompletedRings { get; set; } = Array.Empty<Ring>();
        public IEnumerable<CrossViewModel> CompletedCrosses { get; set; } = Array.Empty<CrossViewModel>();
    }
}
