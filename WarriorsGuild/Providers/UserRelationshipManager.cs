using WarriorsGuild.Areas.Payments;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Payments;
using WarriorsGuild.DataAccess;

namespace WarriorsGuild.Providers
{
    public interface IUserRelationshipManager
    {
        Task AddUserAsChildToGivenUser( ApplicationUser user, string myUserId, UserRole role, CancellationToken cancellationToken );
    }
    public class UserRelationshipManager : IUserRelationshipManager
    {
        private readonly IAccountRepository _accountRepository;
        private readonly IQueryableExecutor _queries;
        private readonly IUnitOfWork _uow;

        public readonly ISubscriptionManager SubscriptionManager;

        public UserRelationshipManager( IAccountRepository accountRepository, IQueryableExecutor queries, IUnitOfWork uow, ISubscriptionManager subscriptionManager )
        {
            _accountRepository = accountRepository;
            _queries = queries;
            _uow = uow;
            SubscriptionManager = subscriptionManager;
        }

        public async Task AddUserAsChildToGivenUser( ApplicationUser user, string myUserId, UserRole role, CancellationToken cancellationToken )
        {
            var u2 = await _queries.FirstAsync( _accountRepository.UsersWithChildren.Where( u => u.Id == myUserId ), cancellationToken );
            u2.ChildUsers.Add( user );
            _accountRepository.MarkUnchanged( user );

            await _uow.SaveChangesAsync( cancellationToken );

            var mySub = await SubscriptionManager.GetMySubscriptionAsync( myUserId, cancellationToken );
            if ( mySub != null )
            {
                await SubscriptionManager.AddUserToSubscription( user.Id, mySub.BillingAgreement.Id, role, cancellationToken );
            }
        }
    }
}
