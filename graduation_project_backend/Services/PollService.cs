using System.Linq.Expressions;
using graduation_project_backend.Data;
using graduation_project_backend.DTOs.Content;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Models.Notification;
using graduation_project_backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Services;

public sealed class PollService : IPollService
{
    private readonly ApplicationDbContext _dbContext;

    private static readonly Expression<Func<Poll, bool>> VisiblePollFilter =
        poll => poll.Post.DeletedAtUtc == null
            && poll.Post.ModeratedAtUtc == null
            && (poll.Post.CommunityId == null
                || (poll.Post.Community!.IsActive
                    && (poll.Post.BranchId == null || poll.Post.Branch!.IsActive)));

    public PollService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<PollResponse?> GetPollByIdAsync(
        Guid pollId,
        Guid? currentUserId = null,
        CancellationToken cancellationToken = default)
    {
        return QueryPollAsync(poll => poll.Id == pollId, currentUserId, cancellationToken);
    }

    public Task<PollResponse?> GetPollByPostIdAsync(
        Guid postId,
        Guid? currentUserId = null,
        CancellationToken cancellationToken = default)
    {
        return QueryPollAsync(poll => poll.PostId == postId, currentUserId, cancellationToken);
    }

    public async Task<PollVoteResult> VoteAsync(
        Guid userId,
        Guid pollId,
        Guid optionId,
        CancellationToken cancellationToken = default)
    {
        if (optionId == Guid.Empty)
        {
            return new PollVoteResult(PollVoteStatus.OptionNotFound, null);
        }

        var pollTarget = await _dbContext.Polls
            .AsNoTracking()
            .Where(VisiblePollFilter)
            .Where(poll => poll.Id == pollId)
            .Select(poll => new
            {
                poll.Id,
                poll.PostId,
                PostAuthorId = poll.Post.AuthorId,
                PostSection = poll.Post.Section,
                PostText = poll.Post.Text
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (pollTarget is null)
        {
            return new PollVoteResult(PollVoteStatus.PollNotFound, null);
        }

        var optionExists = await _dbContext.PollOptions
            .AsNoTracking()
            .AnyAsync(option => option.Id == optionId && option.PollId == pollId, cancellationToken);

        if (!optionExists)
        {
            return new PollVoteResult(PollVoteStatus.OptionNotFound, null);
        }

        var alreadyVoted = await _dbContext.PollVotes
            .AsNoTracking()
            .AnyAsync(vote => vote.PollId == pollId && vote.UserId == userId, cancellationToken);

        if (alreadyVoted)
        {
            return new PollVoteResult(PollVoteStatus.AlreadyVoted, null);
        }

        var vote = new PollVote
        {
            Id = Guid.NewGuid(),
            PollId = pollId,
            PollOptionId = optionId,
            UserId = userId,
            CreatedAtUtc = DateTime.UtcNow
        };

        _dbContext.PollVotes.Add(vote);

        var stagedNotification = await NotificationStagingHelper.TryStagePostNotificationAsync(
            _dbContext,
            pollTarget.PostAuthorId,
            userId,
            NotificationType.PollVote,
            pollTarget.PostSection,
            pollTarget.PostId,
            commentId: null,
            pollTarget.PostText,
            cancellationToken);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            _dbContext.Entry(vote).State = EntityState.Detached;
            if (stagedNotification is not null)
            {
                _dbContext.Entry(stagedNotification).State = EntityState.Detached;
            }

            var duplicateVote = await _dbContext.PollVotes
                .AsNoTracking()
                .AnyAsync(existing => existing.PollId == pollId && existing.UserId == userId, cancellationToken);

            if (duplicateVote)
            {
                return new PollVoteResult(PollVoteStatus.AlreadyVoted, null);
            }

            if (stagedNotification is not null
                && await NotificationStagingHelper.HasDuplicateNotificationAsync(
                    _dbContext,
                    pollTarget.PostAuthorId,
                    userId,
                    NotificationType.PollVote,
                    pollTarget.PostId,
                    commentId: null,
                    cancellationToken))
            {
                var retryVote = new PollVote
                {
                    Id = Guid.NewGuid(),
                    PollId = pollId,
                    PollOptionId = optionId,
                    UserId = userId,
                    CreatedAtUtc = DateTime.UtcNow
                };

                _dbContext.PollVotes.Add(retryVote);

                try
                {
                    await _dbContext.SaveChangesAsync(cancellationToken);
                }
                catch (DbUpdateException)
                {
                    _dbContext.Entry(retryVote).State = EntityState.Detached;

                    var raceDuplicate = await _dbContext.PollVotes
                        .AsNoTracking()
                        .AnyAsync(existing => existing.PollId == pollId && existing.UserId == userId, cancellationToken);

                    if (raceDuplicate)
                    {
                        return new PollVoteResult(PollVoteStatus.AlreadyVoted, null);
                    }

                    throw;
                }
            }
            else
            {
                throw;
            }
        }

        var updatedPoll = await GetPollByIdAsync(pollId, userId, cancellationToken);
        return new PollVoteResult(PollVoteStatus.Succeeded, updatedPoll);
    }

    public async Task<PollRetractVoteStatus> RetractVoteAsync(
        Guid userId,
        Guid pollId,
        CancellationToken cancellationToken = default)
    {
        var pollVisible = await _dbContext.Polls
            .AsNoTracking()
            .Where(VisiblePollFilter)
            .AnyAsync(poll => poll.Id == pollId, cancellationToken);

        if (!pollVisible)
        {
            return PollRetractVoteStatus.PollNotFound;
        }

        var vote = await _dbContext.PollVotes
            .FirstOrDefaultAsync(item => item.PollId == pollId && item.UserId == userId, cancellationToken);

        if (vote is null)
        {
            return PollRetractVoteStatus.VoteNotFound;
        }

        _dbContext.PollVotes.Remove(vote);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return PollRetractVoteStatus.Succeeded;
        }
        catch (DbUpdateConcurrencyException)
        {
            _dbContext.Entry(vote).State = EntityState.Detached;
            return PollRetractVoteStatus.VoteNotFound;
        }
    }

    private async Task<PollResponse?> QueryPollAsync(
        Expression<Func<Poll, bool>> predicate,
        Guid? currentUserId,
        CancellationToken cancellationToken)
    {
        var row = await _dbContext.Polls
            .AsNoTracking()
            .Where(VisiblePollFilter)
            .Where(predicate)
            .Select(poll => new
            {
                poll.Id,
                poll.PostId,
                PostText = poll.Post.Text,
                MyVoteOptionId = currentUserId.HasValue
                    ? poll.Votes
                        .Where(vote => vote.UserId == currentUserId.Value)
                        .Select(vote => (Guid?)vote.PollOptionId)
                        .FirstOrDefault()
                    : null,
                Options = poll.Options
                    .OrderBy(option => option.SortOrder)
                    .Select(option => new
                    {
                        option.Id,
                        option.Text,
                        option.SortOrder,
                        VoteCount = option.Votes.Count()
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        var totalVotes = row.Options.Sum(option => option.VoteCount);
        var options = row.Options
            .Select(option => new PollOptionResultResponse
            {
                OptionId = option.Id,
                Text = option.Text,
                SortOrder = option.SortOrder,
                VoteCount = option.VoteCount,
                Percentage = totalVotes <= 0
                    ? 0m
                    : Math.Round((decimal)option.VoteCount * 100m / totalVotes, 2)
            })
            .ToList();

        return new PollResponse
        {
            PollId = row.Id,
            PostId = row.PostId,
            PostText = row.PostText,
            TotalVotes = totalVotes,
            MyVoteOptionId = row.MyVoteOptionId,
            HasVoted = row.MyVoteOptionId.HasValue,
            Options = options
        };
    }
}
