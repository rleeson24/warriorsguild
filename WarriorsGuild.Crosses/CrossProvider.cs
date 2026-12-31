using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Crosses.Crosses.Status;
using WarriorsGuild.Crosses.Mappers;
using WarriorsGuild.Crosses.Models;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Crosses;
using WarriorsGuild.Data.Models.Crosses.Status;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Email;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Models;
using WarriorsGuild.Storage;
using WarriorsGuild.Storage.Models;

namespace WarriorsGuild.Crosses
{
    public interface ICrossProvider
    {
        Task<CrossViewModel> GetAsync( Guid id, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<IEnumerable<Cross>> ListAsync( Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<IEnumerable<CrossQuestionViewModel>> GetQuestionsAsync( Guid crossId, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<CrossViewModel> GetPublicAsync( CancellationToken cancellationToken );
        Task<IEnumerable<Cross>> GetCompletedAsync( Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<Cross> AddAsync( CreateCrossModel input, CancellationToken cancellationToken );
        Task UpdateAsync( Guid crossId, Cross cross, CancellationToken cancellationToken );
        Task SaveAnswersAsync( Guid crossId, Guid userId, IEnumerable<CrossAnswerViewModel> answer, CancellationToken cancellationToken );
        Task<Cross> DeleteAsync( Guid crossId, CancellationToken cancellationToken );
        Task<IEnumerable<Cross>> UpdateOrderAsync( IEnumerable<GoalIndexEntry> request, CancellationToken cancellationToken );
        Task<FileDetail> GetImageAsync( Guid crossId, CancellationToken cancellationToken );
        Task UploadImageAsync( Guid crossId, string fileExtension, string localFileName, string mediaType, CancellationToken cancellationToken );
        Task<CrossApproval> CompleteAsync( Guid crossId, Guid userId, CrossAnswerViewModel[] answers, CancellationToken cancellationToken );
        Task<CrossApproval> CompleteDayAsync( Guid crossId, Guid userId, CrossAnswerViewModel[] answers, Guid dayId, CancellationToken cancellationToken );
        Task<IEnumerable<PendingApprovalDetail>> GetPendingApprovalsAsync( Guid id, CancellationToken cancellationToken );
        Task<bool> ReturnAsync( Guid crossId, Guid userId, string userReason, CancellationToken cancellationToken );
        Task<CrossApproval> GetApprovalByIdAsync( int approvalRecordId, CancellationToken cancellationToken );
        Task ConfirmCompleteAsync( int crossId, Guid userId, CancellationToken cancellationToken );
        Task<IEnumerable<UnassignedCrossViewModel>> GetUnassignedPendingOrApproved( Guid userIdForStatuses, CancellationToken cancellationToken );
        Task UploadGuideAsync( Guid crossId, string fileExtension, byte[] file, string mediaType, CancellationToken cancellationToken );
        Task<FileDetail> GetGuideAsync( Guid crossId, CancellationToken cancellationToken );
        Task<IEnumerable<Guid>> GetWarriorIdsWithPendingApprovalsAsync( IEnumerable<Guid> warriorIds, CancellationToken cancellationToken );
        Task PinAsync( Guid crossId, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task UnpinAsync( Guid crossId, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task SaveAnswersAsync( Guid crossId, Guid dayId, Guid guid, CrossAnswerViewModel[] answers, CancellationToken cancellationToken );
        Task<IEnumerable<CrossDayViewModel>> SaveDaysAsync( Guid crossId, IEnumerable<CrossDayViewModel> days, CancellationToken cancellationToken );
        Task<IEnumerable<CrossDayViewModel>> GetDaysAsync( Guid crossId, Guid userId, CancellationToken cancellationToken );
        Task<IEnumerable<CrossQuestionViewModel>> GetTemplateQuestions( string templateName, CancellationToken cancellationToken );
        Task<bool> ReturnDay( Guid crossId, Guid dayId, Guid guid, string userReason, CancellationToken cancellationToken );
        Task<IEnumerable<PendingApprovalDetail>> GetPendingApprovalsByCrossAsync( Guid crossId, Guid userId, CancellationToken cancellationToken );
        Task<IEnumerable<PinnedCross>> GetPinnedCrosses( Guid userIdForStatuses, CancellationToken cancellationToken );
        Task NotifyGuardiansForFiresideChat( Guid crossId, Guid userId, CancellationToken cancellationToken );
        Task<IEnumerable<UnassignedCrossViewModel>> GetUnassigned( CancellationToken cancellationToken );
    }

    public class CrossProvider : ICrossProvider
    {
        private readonly Guid DayQuestionsCrossId = new Guid( "df1e6a25-b570-4664-831b-2d31e1b03832" );
        private readonly Guid CrossQuestionsCrossId = new Guid( "5893b2f4-6ca5-4eed-9ad1-8d1b512574a3" );

        private readonly IEmailProvider emailProvider;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private IBlobProvider FileProvider { get; }

        private ICrossRepository Repo { get; }
        private IAccountRepository AccountRepo { get; }
        private IQueryableExecutor Queries { get; }
        private IUnitOfWork Uow { get; }
        private IDateTimeProvider DateTimeProvider { get; }
        public ICrossMapper CrossMapper { get; }
        private ILogger<CrossProvider> Logger { get; }

        public CrossProvider( ICrossRepository repo, IAccountRepository accountRepo, IQueryableExecutor queries, IUnitOfWork uow, ICrossMapper crossMapper, IBlobProvider fileProvider, IEmailProvider emailProvider, IHttpContextAccessor httpContextAccessor, IDateTimeProvider dateTimeProvider, ILogger<CrossProvider> logger )
        {
            Repo = repo;
            AccountRepo = accountRepo;
            Queries = queries;
            Uow = uow;
            CrossMapper = crossMapper;
            FileProvider = fileProvider;
            this.emailProvider = emailProvider;
            _httpContextAccessor = httpContextAccessor;
            DateTimeProvider = dateTimeProvider;
            Logger = logger;
        }

        private IQueryable<Cross> UserCrosses()
        {
            return Repo.Crosses.Where( c => c.Id != DayQuestionsCrossId && c.Id != CrossQuestionsCrossId ).OrderBy( c => c.Index );
        }

        public async Task<IEnumerable<Cross>> ListAsync( Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var crosses = await Queries.ToArrayAsync( UserCrosses(), cancellationToken );
            if ( userIdForStatuses == Guid.Empty )
            {
                return crosses;
            }

            var pinnedIds = await Queries.ToArrayAsync( Repo.PinnedCrosses.Where( p => p.UserId == userIdForStatuses ).Select( p => p.CrossId ), cancellationToken );
            var completedIds = await Queries.ToArrayAsync( Repo.CrossApprovals.Where( a => a.UserId == userIdForStatuses && a.ApprovedAt.HasValue && !a.DayId.HasValue ).Select( a => a.CrossId ), cancellationToken );
            foreach ( var cross in crosses )
            {
                cross.IsPinned = pinnedIds.Contains( cross.Id );
                cross.IsCompleted = completedIds.Contains( cross.Id );
            }

            return crosses;
        }

        public async Task<CrossViewModel> GetPublicAsync( CancellationToken cancellationToken )
        {
            return CrossMapper.MapToViewModel( await Queries.FirstOrDefaultAsync( UserCrosses(), cancellationToken ) );
        }

        public async Task<IEnumerable<UnassignedCrossViewModel>> GetUnassigned( CancellationToken cancellationToken )
        {
            var crosses = await Queries.ToArrayAsync( UserCrosses().GroupJoin( Repo.RankCrosses, c => c.Id, rc => rc.CrossId, ( c, rc ) => new
            {
                Cross = c,
                R = rc
            } ).SelectMany( c => c.R.DefaultIfEmpty(), ( x, y ) => new { x.Cross, IsUsed = y != null } ).Where( c => !c.IsUsed ).Select( c => c.Cross ), cancellationToken );
            return crosses.Select( ra => new UnassignedCrossViewModel()
            {
                Name = ra.Name,
                CrossId = ra.Id,
                ImageUploaded = ra.ImageUploaded,
                ImageExtension = ra.ImageExtension
            } ).ToArray();
        }

        public async Task<IEnumerable<UnassignedCrossViewModel>> GetUnassignedPendingOrApproved( Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var rings = await Queries.ToArrayAsync( Repo.CrossApprovalsWithCross.Where( ra => ra.UserId == userIdForStatuses && !ra.DayId.HasValue && ra.ApprovedAt.HasValue ), cancellationToken );
            return rings.Select( ra => new UnassignedCrossViewModel()
            {
                Name = ra.Cross.Name,
                CrossId = ra.CrossId,
                ImageUploaded = ra.Cross.ImageUploaded,
                ImageExtension = ra.Cross.ImageExtension
            } ).ToArray();
        }

        public async Task<IEnumerable<Cross>> GetCompletedAsync( Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            return await Queries.ToArrayAsync( Repo.CrossApprovalsWithCross
                                                                    .Where( c => c.UserId == userIdForStatuses && c.ApprovedAt.HasValue && !c.DayId.HasValue )
                                                                    .Select( c => c.Cross ), cancellationToken );
        }

        public async Task<CrossViewModel> GetAsync( Guid crossId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var result = from c in Repo.Crosses.Where( c => c.Id == crossId )
                         join status in Repo.CrossApprovals.Where( s => s.DayId == null && s.UserId == userIdForStatuses && !s.ReturnedTs.HasValue && !s.RecalledByWarriorTs.HasValue ) on c.Id equals status.CrossId into status1
                         from s in status1.DefaultIfEmpty()
                         select new { Cross = c, Status = s };
            var cross = await Queries.SingleOrDefaultAsync( result, cancellationToken );
            return new CrossViewModel
            {
                Id = cross.Cross.Id,
                Description = cross.Cross.Description,
                Name = cross.Cross.Name,
                ExplainText = cross.Cross.ExplainText,
                ImageUploaded = cross.Cross.ImageUploaded,
                ImageExtension = cross.Cross.ImageExtension,
                GuideUploaded = cross.Cross.GuideUploaded,
                GuideExtension = cross.Cross.GuideFileExtension,
                Index = cross.Cross.Index,
                CompletedAt = cross.Status != null ? cross.Status.CompletedAt : (DateTime?)null,
                ApprovedAt = cross.Status != null ? cross.Status.ApprovedAt : null
            };
        }

        public async Task<IEnumerable<CrossQuestionViewModel>> GetQuestionsAsync( Guid crossId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            IQueryable<CrossQuestionViewModel> questions;
            if ( userIdForStatuses != Guid.Empty )
            {
                questions = from q in Repo.CrossQuestions.Where( q => q.CrossId == CrossQuestionsCrossId )
                            join a in Repo.CrossAnswers.Where( a => a.UserId == userIdForStatuses && a.CrossId == crossId ) on q.Id equals a.CrossQuestionId into a1
                            from a2 in a1.DefaultIfEmpty()
                            select new CrossQuestionViewModel { Id = q.Id, Text = q.Text, Answer = a2 != null ? a2.Answer : string.Empty, Index = q.Index };
            }
            else
            {
                questions = from q in Repo.CrossQuestions.Where( q => q.CrossId == CrossQuestionsCrossId )
                            select new CrossQuestionViewModel { Id = q.Id, Text = q.Text, Index = q.Index };
            }

            return await Queries.ToArrayAsync( questions.OrderBy( rr => rr.Index ), cancellationToken );
        }

        public async Task UpdateAsync( Guid crossId, Cross cross, CancellationToken cancellationToken )
        {
            var existingCross = await Repo.FindCrossAsync( crossId, cancellationToken );
            existingCross.Name = cross.Name;
            existingCross.Description = cross.Description;
            existingCross.ExplainText = cross.ExplainText;
            Repo.Update( existingCross );
            await Uow.SaveChangesAsync( cancellationToken );
        }

        public async Task SaveAnswersAsync( Guid crossId, Guid userId, IEnumerable<CrossAnswerViewModel> answers, CancellationToken cancellationToken )
        {
            var answerList = answers.Select( a => new CrossAnswer() { CrossId = crossId, CrossQuestionId = a.CrossQuestionId, Answer = a.Answer, UserId = userId } ).ToList();
            var userIds = answerList.Select( a => a.UserId ).Distinct().ToList();
            var existingAnswers = await Queries.ToListAsync( Repo.CrossAnswers.Where( q => q.CrossId == crossId && userIds.Contains( q.UserId ) ), cancellationToken );
            foreach ( var existingChild in existingAnswers )
            {
                if ( !answerList.Any( c => c.CrossQuestionId == existingChild.CrossQuestionId && c.UserId == existingChild.UserId ) )
                {
                    Repo.Remove( existingChild );
                }
            }

            foreach ( var childModel in answerList )
            {
                var existingChild = existingAnswers
                    .Where( c => c.CrossQuestionId == childModel.CrossQuestionId && c.UserId == childModel.UserId )
                    .SingleOrDefault();

                if ( existingChild != null )
                {
                    existingChild.Answer = childModel.Answer;
                    Repo.Update( existingChild );
                }
                else
                {
                    Repo.Add( childModel );
                }
            }

            await Uow.SaveChangesAsync( cancellationToken );
        }

        public async Task SaveAnswersAsync( Guid crossId, Guid dayId, Guid userId, CrossAnswerViewModel[] answers, CancellationToken cancellationToken )
        {
            var existingAnswers = await Queries.ToListAsync( Repo.CrossDayAnswers.Where( q => q.CrossId == crossId && q.DayId == dayId && q.UserId == userId ), cancellationToken );
            foreach ( var existingChild in existingAnswers )
            {
                Repo.Remove( existingChild );
            }

            foreach ( var childModel in answers )
            {
                Repo.Add( new CrossDayAnswer() { CrossId = crossId, DayId = dayId, QuestionId = childModel.CrossQuestionId, Answer = childModel.Answer, UserId = userId } );
            }

            await SaveDayStatusIfNotExists( crossId, dayId, userId, cancellationToken );
            await Uow.SaveChangesAsync( cancellationToken );
        }

        public async Task<Cross> AddAsync( CreateCrossModel input, CancellationToken cancellationToken )
        {
            var crossCount = await Queries.CountAsync( UserCrosses(), cancellationToken );
            var cross = new Cross()
            {
                Id = Guid.NewGuid(),
                Description = input.Description,
                Name = input.Name,
                Index = crossCount
            };
            cross.Questions = new List<CrossQuestion>();
            Repo.Add( cross );
            await Uow.SaveChangesAsync( cancellationToken );
            return cross;
        }

        public async Task<Cross> DeleteAsync( Guid crossId, CancellationToken cancellationToken )
        {
            var cross = await Repo.FindCrossAsync( crossId, cancellationToken );
            if ( cross == null )
            {
                return null;
            }

            Repo.Remove( cross );
            await Uow.SaveChangesAsync( cancellationToken );
            return cross;
        }

        public async Task<IEnumerable<Cross>> UpdateOrderAsync( IEnumerable<GoalIndexEntry> request, CancellationToken cancellationToken )
        {
            foreach ( var cross in request )
            {
                var crossToShift = await Repo.FindCrossAsync( cross.Id, cancellationToken );
                crossToShift.Index = cross.Index;
                Repo.Update( crossToShift );
            }
            await Uow.SaveChangesAsync( cancellationToken );
            return await Queries.ToArrayAsync( Repo.Crosses, cancellationToken );
        }

        public async Task UploadImageAsync( Guid crossId, string fileExtension, string f, string mediaType, CancellationToken cancellationToken )
        {
            var cross = await Repo.FindCrossAsync( crossId, cancellationToken );
            cross.ImageUploaded = DateTimeProvider.GetCurrentDateTime();
            cross.ImageExtension = fileExtension;
            Repo.Update( cross );
            await Uow.SaveChangesAsync( cancellationToken );
        }

        public async Task<FileDetail> GetImageAsync( Guid crossId, CancellationToken cancellationToken )
        {
            var fileResult = await FileProvider.DownloadFile( WarriorsGuildFileType.CrossImage, crossId.ToString(), cancellationToken );
            return new FileDetail( fileResult.FilePathToServe, null, fileResult.ContentType );
        }

        public async Task UploadGuideAsync( Guid crossId, string fileExtension, byte[] file, string mediaType, CancellationToken cancellationToken )
        {
            await FileProvider.UploadFileAsync( WarriorsGuildFileType.Guide, file, crossId.ToString(), mediaType, cancellationToken );
            var cross = await Repo.FindCrossAsync( crossId, cancellationToken );
            cross.GuideUploaded = DateTimeProvider.GetCurrentDateTime();
            cross.GuideFileExtension = fileExtension;
            Repo.Update( cross );
            await Uow.SaveChangesAsync( cancellationToken );
        }

        public async Task<FileDetail> GetGuideAsync( Guid crossId, CancellationToken cancellationToken )
        {
            var fileResult = await FileProvider.DownloadFile( WarriorsGuildFileType.Guide, crossId.ToString(), cancellationToken );
            var cross = await Queries.SingleOrDefaultAsync( Repo.Crosses.Where( r => r.Id == crossId && r.GuideUploaded.HasValue ), cancellationToken );
            return new FileDetail( fileResult.FilePathToServe, cross?.Name + cross?.GuideFileExtension, fileResult.ContentType );
        }

        public async Task<CrossApproval> CompleteDayAsync( Guid crossId, Guid userId, CrossAnswerViewModel[] answers, Guid dayId, CancellationToken cancellationToken )
        {
            CrossApproval result = null;
            var approvalRecords = await Queries.ToArrayAsync( Repo.CrossApprovals.Where( c => c.CrossId == crossId && c.UserId == userId && !c.RecalledByWarriorTs.HasValue && !c.ReturnedTs.HasValue ), cancellationToken );
            var status = approvalRecords.SingleOrDefault( s => s.DayId == dayId );
            if ( status == null )
            {
                await SaveAnswersAsync( crossId, dayId, userId, answers, cancellationToken );
                await SaveDayStatusIfNotExists( crossId, dayId, userId, cancellationToken );
                await Uow.SaveChangesAsync( cancellationToken );
                var day = await Queries.SingleOrDefaultAsync( Repo.CrossDays.Where( d => d.DayId == dayId ), cancellationToken );
                if ( day.IsCheckpoint )
                {
                    result = new CrossApproval() { CrossId = crossId, DayId = dayId, UserId = userId, CompletedAt = DateTimeProvider.GetCurrentDateTime() };
                    Repo.Add( result );
                    await Uow.SaveChangesAsync( cancellationToken );
                    await NotifyGuardiansForFiresideChat( crossId, userId, cancellationToken );
                }
            }
            return result;
        }

        public async Task<CrossApproval> CompleteAsync( Guid crossId, Guid userId, CrossAnswerViewModel[] answers, CancellationToken cancellationToken )
        {
            CrossApproval result = null;
            await SaveAnswersAsync( crossId, userId, answers, cancellationToken );
            var approvalRecords = await Queries.ToArrayAsync( Repo.CrossApprovals.Where( c => c.CrossId == crossId && c.UserId == userId && !c.RecalledByWarriorTs.HasValue && !c.ReturnedTs.HasValue ), cancellationToken );
            if ( approvalRecords.Any() && approvalRecords.All( a => a.ApprovedAt.HasValue ) )
            {
                result = new CrossApproval() { CrossId = crossId, UserId = userId, PercentComplete = 100, CompletedAt = DateTimeProvider.GetCurrentDateTime() };
                Repo.Add( result );
                await Uow.SaveChangesAsync( cancellationToken );
                await NotifyGuardiansForFiresideChat( crossId, userId, cancellationToken );
            }
            return result;
        }

        public async Task<bool> ReturnAsync( Guid crossId, Guid userId, string userReason, CancellationToken cancellationToken )
        {
            var status = await Queries.FirstOrDefaultAsync( Repo.CrossApprovals.Where( c => c.CrossId == crossId && c.DayId == null && c.UserId == userId && c.ApprovedAt.HasValue && !c.ReturnedTs.HasValue && !c.RecalledByWarriorTs.HasValue ).OrderByDescending( c => c.ApprovedAt ), cancellationToken );
            if ( status == null )
            {
                return false;
            }

            status.ReturnedTs = DateTimeProvider.GetCurrentDateTime();
            status.ReturnedReason = userReason;
            Repo.Update( status );
            await Uow.SaveChangesAsync( cancellationToken );
            return true;
        }

        public Task<CrossApproval> GetApprovalByIdAsync( int approvalRecordId, CancellationToken cancellationToken )
        {
            return Queries.FirstOrDefaultAsync( Repo.CrossApprovals.Where( c => c.Id == approvalRecordId ), cancellationToken );
        }

        public async Task ConfirmCompleteAsync( int crossId, Guid userId, CancellationToken cancellationToken )
        {
            var status = await Queries.FirstOrDefaultAsync( Repo.CrossApprovals.Where( c => c.Id == crossId && c.UserId == userId && !c.ReturnedTs.HasValue && !c.RecalledByWarriorTs.HasValue ), cancellationToken );
            if ( status != null )
            {
                status.ApprovedAt = DateTimeProvider.GetCurrentDateTime();
                Repo.Update( status );
                await Uow.SaveChangesAsync( cancellationToken );
            }
        }

        public async Task<IEnumerable<PendingApprovalDetail>> GetPendingApprovalsAsync( Guid id, CancellationToken cancellationToken )
        {
            var response = new List<PendingApprovalDetail>();
            var approvalRecords = await Queries.ToArrayAsync( Repo.CrossApprovalsWithCross.Where( ra => ra.UserId == id && !ra.ReturnedTs.HasValue && !ra.RecalledByWarriorTs.HasValue && !ra.ApprovedAt.HasValue ), cancellationToken );
            foreach ( var ar in approvalRecords )
            {
                response.Add( new PendingApprovalDetail()
                {
                    ApprovalRecordId = ar.Id,
                    CrossId = ar.CrossId,
                    DayId = ar.DayId,
                    CrossName = ar.Cross.Name,
                    CrossImageUploaded = ar.Cross.ImageUploaded,
                    ImageExtension = ar.Cross.ImageExtension,
                    WarriorCompleted = ar.CompletedAt,
                    GuardianConfirmed = ar.ApprovedAt
                } );
            }
            return response;
        }

        public async Task<IEnumerable<Guid>> GetWarriorIdsWithPendingApprovalsAsync( IEnumerable<Guid> warriorIds, CancellationToken cancellationToken )
        {
            var ids = warriorIds.ToArray();
            if ( ids.Length == 0 )
            {
                return Array.Empty<Guid>();
            }

            return await Queries.ToArrayAsync( Repo.CrossApprovals
                .Where( ra => ids.Contains( ra.UserId ) && !ra.ReturnedTs.HasValue && !ra.RecalledByWarriorTs.HasValue && !ra.ApprovedAt.HasValue )
                .Select( ra => ra.UserId )
                .Distinct(), cancellationToken );
        }

        public async Task<IEnumerable<PendingApprovalDetail>> GetPendingApprovalsByCrossAsync( Guid crossId, Guid userId, CancellationToken cancellationToken )
        {
            var response = new List<PendingApprovalDetail>();
            var approvalRecords = await Queries.ToArrayAsync( Repo.CrossApprovalsWithCross.Where( ra => ra.CrossId == crossId && ra.UserId == userId && !ra.ReturnedTs.HasValue && !ra.RecalledByWarriorTs.HasValue && !ra.ApprovedAt.HasValue ), cancellationToken );
            foreach ( var ar in approvalRecords )
            {
                response.Add( new PendingApprovalDetail()
                {
                    ApprovalRecordId = ar.Id,
                    CrossId = ar.CrossId,
                    DayId = ar.DayId,
                    CrossName = ar.Cross.Name,
                    CrossImageUploaded = ar.Cross.ImageUploaded,
                    ImageExtension = ar.Cross.ImageExtension,
                    WarriorCompleted = ar.CompletedAt,
                    GuardianConfirmed = ar.ApprovedAt,
                    PercentComplete = ar.PercentComplete
                } );
            }
            return response;
        }

        public async Task<IEnumerable<PinnedCross>> GetPinnedCrosses( Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var result = new List<PinnedCross>();
            var pinnedCrosses = await Queries.ToArrayAsync( (from p in Repo.PinnedCrossesWithCross
                                                             join day in Repo.CrossDays on p.CrossId equals day.CrossId into days
                                                             from day in days.DefaultIfEmpty()
                                                             join dayApproval in Repo.CrossDayStatuses.Where( a => a.UserId == userIdForStatuses ) on day.DayId equals dayApproval.DayId into dayApprovals
                                                             from dayApproval in dayApprovals.DefaultIfEmpty()
                                                             join crossApproval in Repo.CrossApprovals.Where( a => a.UserId == userIdForStatuses && !a.DayId.HasValue && !a.RecalledByWarriorTs.HasValue && !a.ReturnedTs.HasValue ) on p.CrossId equals crossApproval.CrossId into approvals
                                                             from crossApproval in approvals.DefaultIfEmpty()
                                                             where p.UserId == userIdForStatuses
                                                             select new { p.Id, Cross = p, Day = day, DayApproval = dayApproval, Approval = crossApproval }
                    ), cancellationToken );
            var crosses = pinnedCrosses.Select( p => p.Cross ).Distinct().GroupJoin( pinnedCrosses.Select( p => p.Day ), o => o.CrossId, i => i.CrossId, ( c, days ) => new { PinnedCross = c, Days = days } );
            foreach ( var c in crosses.ToArray() )
            {
                var pinnedCrossList = pinnedCrosses.Where( pc => pc.Cross.CrossId == c.PinnedCross.Cross.Id );
                var approval = pinnedCrossList.FirstOrDefault( pr => pr.Approval != null );
                var approvalCount = pinnedCrossList.Where( pc => pc.DayApproval != null ).Select( pc => pc.DayApproval ).Count() + (approval == null ? 0 : 1);
                c.PinnedCross.PercentComplete = approvalCount * 100 / (c.Days.Count() + 1);
                if ( c.PinnedCross.PercentComplete < 100 || approval == null )
                {
                    result.Add( c.PinnedCross );
                }
            }
            return result;
        }

        public async Task PinAsync( Guid id, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var cross = await Repo.FindCrossAsync( id, cancellationToken );
            if ( !await Queries.AnyAsync( Repo.PinnedCrosses.Where( e => e.UserId == userIdForStatuses && e.CrossId == cross.Id ), cancellationToken ) )
            {
                Repo.Add( new PinnedCross() { Cross = cross, CrossId = cross.Id, UserId = userIdForStatuses } );
                await Uow.SaveChangesAsync( cancellationToken );
            }
        }

        public async Task UnpinAsync( Guid crossId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var pinnedCross = await Repo.FindPinnedCrossAsync( userIdForStatuses, crossId, cancellationToken );
            if ( pinnedCross != null )
            {
                Repo.Remove( pinnedCross );
                await Uow.SaveChangesAsync( cancellationToken );
            }
        }

        public async Task<IEnumerable<CrossDayViewModel>> SaveDaysAsync( Guid crossId, IEnumerable<CrossDayViewModel> dayVMs, CancellationToken cancellationToken )
        {
            var days = dayVMs.Select( c => new CrossDay()
            {
                CrossId = crossId,
                DayId = c.Id ?? Guid.NewGuid(),
                Passage = c.Passage,
                Weight = c.Weight,
                IsCheckpoint = c.IsCheckpoint,
                Index = c.Index
            } ).ToArray();

            var existingDays = await Queries.ToListAsync( Repo.CrossDays.Where( d => d.CrossId == crossId ), cancellationToken );
            foreach ( var existingChild in existingDays )
            {
                if ( !days.Any( c => c.DayId == existingChild.DayId ) )
                {
                    Repo.Remove( existingChild );
                }
            }

            foreach ( var childModel in days )
            {
                var existingChild = existingDays
                    .Where( c => c.DayId == childModel.DayId )
                    .SingleOrDefault();

                if ( existingChild != null )
                {
                    existingChild.Passage = childModel.Passage;
                    existingChild.Weight = childModel.Weight;
                    existingChild.IsCheckpoint = childModel.IsCheckpoint;
                    existingChild.Index = childModel.Index;
                    Repo.Update( existingChild );
                }
                else
                {
                    Repo.Add( childModel );
                }
            }

            await Uow.SaveChangesAsync( cancellationToken );
            return days.Select( c => new CrossDayViewModel()
            {
                Id = c.DayId,
                Passage = c.Passage,
                Weight = c.Weight,
                IsCheckpoint = c.IsCheckpoint,
                Index = c.Index
            } ).ToArray();
        }

        public async Task<IEnumerable<CrossDayViewModel>> GetDaysAsync( Guid crossId, Guid userId, CancellationToken cancellationToken )
        {
            var query = from day in Repo.CrossDays
                        where day.CrossId == crossId
                        join ans in Repo.CrossDayAnswers.Where( a => a.UserId == userId ) on day.DayId equals ans.DayId into answers
                        from ans in answers.DefaultIfEmpty()
                        join appr in Repo.CrossDayStatuses.Where( a => a.UserId == userId ) on day.DayId equals appr.DayId into approvals
                        from appr in approvals.DefaultIfEmpty()
                        select new { Day = day, Answer = ans, Approval = appr };
            var queryResult = await Queries.ToArrayAsync( query, cancellationToken );
            var groupByResult = queryResult.GroupBy( r => r.Day, r => r.Answer, ( day, answers ) => new
            {
                Day = day,
                Answers = answers.Where( a => a != null )
            } );
            var approvalDictionary = queryResult.Select( r => new { r.Day, r.Approval } ).Distinct().ToDictionary( r => r.Day, r => r.Approval );
            var qs = await Queries.ToArrayAsync( Repo.CrossQuestions.Where( q => q.CrossId == DayQuestionsCrossId ).OrderBy( q => q.Index ), cancellationToken );
            return groupByResult.Select( c =>
            {
                var approval = approvalDictionary[ c.Day ];
                var dayVM = new CrossDayViewModel()
                {
                    Id = c.Day.DayId,
                    Index = c.Day.Index,
                    Passage = c.Day.Passage,
                    Weight = c.Day.Weight,
                    IsCheckpoint = c.Day.IsCheckpoint,
                    CompletedAt = approval?.CompletedAt
                };
                var questionVms = new List<CrossQuestionViewModel>();
                foreach ( var q in qs )
                {
                    var answer = c.Answers.SingleOrDefault( a => a.QuestionId == q.Id );
                    questionVms.Add( new CrossQuestionViewModel() { Id = q.Id, Index = q.Index, Text = q.Text, Answer = answer?.Answer ?? string.Empty } );
                }
                dayVM.Questions = questionVms;
                return dayVM;
            } ).OrderBy( d => d.Index ).ToArray();
        }

        public async Task<IEnumerable<CrossQuestionViewModel>> GetTemplateQuestions( string templateName, CancellationToken cancellationToken )
        {
            var id = templateName.ToLower() == "dayquestions" ? DayQuestionsCrossId : CrossQuestionsCrossId;
            var questions = await Queries.ToArrayAsync( Repo.CrossQuestions.Where( q => q.CrossId == id ).OrderBy( q => q.Index ), cancellationToken );
            return questions.Select( q => new CrossQuestionViewModel { Id = q.Id, Text = q.Text, Index = q.Index } );
        }

        public async Task<bool> ReturnDay( Guid crossId, Guid dayId, Guid userId, string userReason, CancellationToken cancellationToken )
        {
            var status = await Queries.FirstOrDefaultAsync( Repo.CrossApprovals.Where( c => c.CrossId == crossId && c.DayId == dayId && c.UserId == userId && c.ApprovedAt.HasValue && !c.ReturnedTs.HasValue && !c.RecalledByWarriorTs.HasValue ).OrderByDescending( c => c.ApprovedAt ), cancellationToken );
            if ( status == null )
            {
                return false;
            }

            status.ReturnedTs = DateTimeProvider.GetCurrentDateTime();
            status.ReturnedReason = userReason;
            Repo.Update( status );
            await Uow.SaveChangesAsync( cancellationToken );
            return true;
        }

        public async Task NotifyGuardiansForFiresideChat( Guid crossId, Guid userId, CancellationToken cancellationToken )
        {
            try
            {
                var cross = await Repo.FindCrossAsync( crossId, cancellationToken );
                var totalCompleted = await GetTotalCompletedPercent( crossId, userId, cancellationToken );

                var guardians = await AccountRepo.GetGuardianEmailsForWarriorAsync( userId, cancellationToken );
                var user = await AccountRepo.GetUserByIdAsync( userId, cancellationToken );
                var requesting = totalCompleted == 100 ? "Round Table" : "Promotion";
                var httpReq = _httpContextAccessor.HttpContext.Request;
                var htmlBody = $@"<h1>{user.FirstName} {user.LastName.Substring( 0, 1 )} is ready for a fireside chat!</h1><br /><br /><p>He has completed <span style='font-weight: bold'>{totalCompleted}%</span> of <span style='font-weight: bold'>{cross.Name}</span> Cross and is awaiting your confirmation.</p>
                                <a style='color:#af111c' href='{string.Format( "{0}://{1}", httpReq.Scheme, httpReq.Host )}'>Click Here</a> to review.";
                await emailProvider.SendAsync( $"{user.FirstName} {user.LastName.Substring( 0, 1 )} requesting Cross review", htmlBody, guardians, EmailView.Generic, cancellationToken );
            }
            catch ( Exception ex )
            {
                Logger.LogError( ex, "An error occurred sending request for confirmation", crossId, userId );
            }
        }

        private async Task SaveDayStatusIfNotExists( Guid crossId, Guid dayId, Guid userId, CancellationToken cancellationToken )
        {
            var dayStatus = await Queries.SingleOrDefaultAsync( Repo.CrossDayStatuses.Where( s => s.DayId == dayId && s.UserId == userId ), cancellationToken );
            if ( dayStatus == null )
            {
                Repo.Add( new CrossDayStatus() { UserId = userId, DayId = dayId, CompletedAt = DateTimeProvider.GetCurrentDateTime() } );
            }
        }

        private async Task<int> GetTotalCompletedPercent( Guid crossId, Guid userId, CancellationToken cancellationToken )
        {
            var pinnedCrossList = await Queries.ToArrayAsync( (from p in Repo.PinnedCrossesWithCross.Where( c => c.CrossId == crossId )
                                                               join day in Repo.CrossDays on p.CrossId equals day.CrossId into days
                                                               from day in days.DefaultIfEmpty()
                                                               join dayApproval in Repo.CrossDayStatuses.Where( a => a.UserId == userId ) on day.DayId equals dayApproval.DayId into dayApprovals
                                                               from dayApproval in dayApprovals.DefaultIfEmpty()
                                                               join crossApproval in Repo.CrossApprovals.Where( a => a.UserId == userId && !a.DayId.HasValue && !a.RecalledByWarriorTs.HasValue && !a.ReturnedTs.HasValue ) on p.CrossId equals crossApproval.CrossId into approvals
                                                               from crossApproval in approvals.DefaultIfEmpty()
                                                               where p.UserId == userId
                                                               select new { p.Id, Cross = p, Day = day, DayApproval = dayApproval, Approval = crossApproval }
                    ), cancellationToken );
            var approval = pinnedCrossList.FirstOrDefault( pr => pr.Approval != null );
            var approvalCount = pinnedCrossList.Where( pc => pc.DayApproval != null ).Select( pc => pc.DayApproval ).Count() + (approval == null ? 0 : 1);
            return approvalCount * 100 / (pinnedCrossList.Count() + 1);
        }
    }
}
