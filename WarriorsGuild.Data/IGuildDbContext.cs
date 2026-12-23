using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Crosses;
using WarriorsGuild.Data.Models.Crosses.Status;
using WarriorsGuild.Data.Models.Payments;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.Data.Models.Ranks.Status;
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Data.Models.Rings.Status;
using WarriorsGuild.DataAccess.Models;

namespace WarriorsGuild.DataAccess
{
    public interface IGuildDbContext
    {
        DbSet<AddOnPriceOption> AddOnPriceOptions { get; set; }
        DbSet<RankRequirement> RankRequirements { get; set; }
        DbSet<RankRequirementCross> RankCrosses { get; set; }
        DbSet<Rank> Ranks { get; set; }
        DbSet<RankStatus> RankStatuses { get; set; }
        DbSet<RankApproval> RankApprovals { get; set; }
        DbSet<RankStatusCompletedCross> RankStatusCrosses { get; set; }
        DbSet<RankStatusCompletedRing> RankStatusRings { get; set; }
        DbSet<BillingAgreement> BillingAgreements { get; set; }
        DbSet<MailingListEntry> MailingList { get; set; }
        DbSet<PriceOptionPerk> PriceOptionPerks { get; set; }
        DbSet<PriceOption> PriceOptions { get; set; }
        DbSet<RingRequirement> RingRequirements { get; set; }
        DbSet<Ring> Rings { get; set; }
        DbSet<RingStatus> RingStatuses { get; set; }
        DbSet<RingApproval> RingApprovals { get; set; }
        DbSet<StripeWebhookMessage> StripeWebhookMessages { get; set; }
        DbSet<PinnedCross> PinnedCrosses { get; set; }
        DbSet<PinnedRing> PinnedRings { get; set; }
        DbSet<UserSubscription> UserSubscriptions { get; set; }
        DbSet<SubscriptionBillingAgreement> SubscriptionBillingAgreements { get; set; }
        DbSet<Cross> Crosses { get; set; }
        DbSet<CrossDay> CrossDays { get; set; }
        DbSet<CrossQuestion> CrossQuestions { get; set; }
        DbSet<CrossApproval> CrossApprovals { get; set; }
        DbSet<CrossAnswer> CrossAnswers { get; set; }
        DbSet<CrossDayAnswer> CrossDayAnswers { get; set; }
        DbSet<CrossDayStatus> CrossDayStatuses { get; set; }
        DbSet<ProofOfCompletionAttachment> ProofOfCompletionAttachments { get; set; }
        DbSet<SingleUseFileDownloadKey> SingleUseFileDownloadKey { get; set; }
        DbSet<InvitedEmailAddress> InvitedEmailAddresses { get; set; }
        DbSet<ApplicationUser> Users { get; set; }
        DbSet<IdentityRole> Roles { get; set; }
        DbSet<SignedCovenant> SignedCovenants { get; set; }

        void SetDeleted( object entity );
        EntityEntry Entry( object entity );
        EntityEntry<TEntity> Entry<TEntity>( TEntity entity ) where TEntity : class;
        DbSet<TEntity> Set<TEntity>() where TEntity : class;
        int SaveChanges();
        Task<int> SaveChangesAsync();
        Task<int> SaveChangesAsync( CancellationToken cancellationToken );
    }
}
