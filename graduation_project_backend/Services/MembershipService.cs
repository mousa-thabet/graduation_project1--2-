using graduation_project_backend.Data;
using graduation_project_backend.DTOs.Community;
using graduation_project_backend.DTOs.Content;
using graduation_project_backend.Models.Community;
using graduation_project_backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Services;

public sealed class MembershipService : IMembershipService
{
    private const int MaxPageSize = 50;

    private readonly ApplicationDbContext _dbContext;

    public MembershipService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CommunityJoinResult> JoinCommunityAsync(
        Guid userId,
        Guid communityId,
        CancellationToken cancellationToken = default)
    {
        var community = await _dbContext.Communities
            .AsNoTracking()
            .Where(item => item.Id == communityId && item.IsActive)
            .Select(item => new { item.Id, item.NameAr, item.NameEn })
            .FirstOrDefaultAsync(cancellationToken);

        if (community is null)
        {
            return new CommunityJoinResult(MembershipJoinStatus.TargetNotFound, null);
        }

        var alreadyMember = await _dbContext.CommunityMemberships
            .AsNoTracking()
            .AnyAsync(
                membership => membership.UserId == userId
                    && membership.CommunityId == communityId
                    && membership.LeftAtUtc == null,
                cancellationToken);

        if (alreadyMember)
        {
            return new CommunityJoinResult(MembershipJoinStatus.AlreadyMember, null);
        }

        var membership = new CommunityMembership
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CommunityId = community.Id,
            JoinedAtUtc = DateTime.UtcNow
        };

        _dbContext.CommunityMemberships.Add(membership);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            _dbContext.Entry(membership).State = EntityState.Detached;

            var duplicateExists = await _dbContext.CommunityMemberships
                .AsNoTracking()
                .AnyAsync(
                    existing => existing.UserId == userId
                        && existing.CommunityId == communityId
                        && existing.LeftAtUtc == null,
                    cancellationToken);

            if (duplicateExists)
            {
                return new CommunityJoinResult(MembershipJoinStatus.AlreadyMember, null);
            }

            throw;
        }

        return new CommunityJoinResult(
            MembershipJoinStatus.Succeeded,
            new CommunityMembershipResponse
            {
                MembershipId = membership.Id,
                CommunityId = community.Id,
                CommunityNameAr = community.NameAr,
                CommunityNameEn = community.NameEn,
                JoinedAtUtc = membership.JoinedAtUtc
            });
    }

    public async Task<MembershipLeaveStatus> LeaveCommunityAsync(
        Guid userId,
        Guid communityId,
        CancellationToken cancellationToken = default)
    {
        var membership = await _dbContext.CommunityMemberships
            .FirstOrDefaultAsync(
                item => item.UserId == userId
                    && item.CommunityId == communityId
                    && item.LeftAtUtc == null,
                cancellationToken);

        if (membership is null)
        {
            return MembershipLeaveStatus.NotMember;
        }

        var nowUtc = DateTime.UtcNow;
        membership.LeftAtUtc = nowUtc;

        var activeBranchMemberships = await _dbContext.BranchMemberships
            .Where(item => item.UserId == userId
                && item.LeftAtUtc == null
                && item.Branch.CommunityId == communityId)
            .ToListAsync(cancellationToken);

        foreach (var branchMembership in activeBranchMemberships)
        {
            branchMembership.LeftAtUtc = nowUtc;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MembershipLeaveStatus.Succeeded;
    }

    public async Task<PagedResponse<MembershipMemberResponse>?> GetCommunityMembersAsync(
        Guid communityId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var communityExists = await _dbContext.Communities
            .AsNoTracking()
            .AnyAsync(community => community.Id == communityId && community.IsActive, cancellationToken);

        if (!communityExists)
        {
            return null;
        }

        var (normalizedPage, normalizedPageSize) = NormalizePagination(page, pageSize);

        var query = _dbContext.CommunityMemberships
            .AsNoTracking()
            .Where(membership => membership.CommunityId == communityId
                && membership.LeftAtUtc == null
                && membership.User.IsActive
                && !membership.User.IsDeleted);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = totalCount == 0
            ? []
            : await query
                .OrderByDescending(membership => membership.JoinedAtUtc)
                .ThenByDescending(membership => membership.Id)
                .Skip((normalizedPage - 1) * normalizedPageSize)
                .Take(normalizedPageSize)
                .Select(membership => new MembershipMemberResponse
                {
                    MembershipId = membership.Id,
                    UserId = membership.UserId,
                    UserName = membership.User.UserName ?? string.Empty,
                    DisplayName = membership.User.DisplayName,
                    AvatarMediaId = membership.User.AvatarMediaId,
                    JoinedAtUtc = membership.JoinedAtUtc
                })
                .ToListAsync(cancellationToken);

        return CreatePagedResponse(items, normalizedPage, normalizedPageSize, totalCount);
    }

    public async Task<IReadOnlyList<MyCommunityMembershipResponse>> GetMyCommunityMembershipsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.CommunityMemberships
            .AsNoTracking()
            .Where(membership => membership.UserId == userId
                && membership.LeftAtUtc == null
                && membership.Community.IsActive)
            .OrderByDescending(membership => membership.JoinedAtUtc)
            .ThenByDescending(membership => membership.Id)
            .Select(membership => new MyCommunityMembershipResponse
            {
                MembershipId = membership.Id,
                CommunityId = membership.CommunityId,
                NameAr = membership.Community.NameAr,
                NameEn = membership.Community.NameEn,
                DescriptionAr = membership.Community.DescriptionAr,
                DescriptionEn = membership.Community.DescriptionEn,
                Color = membership.Community.Color,
                IsGeneral = membership.Community.IsGeneral,
                JoinedBranchCount = membership.Community.Branches
                    .Count(branch => branch.IsActive
                        && branch.Memberships.Any(bm => bm.UserId == userId && bm.LeftAtUtc == null)),
                JoinedAtUtc = membership.JoinedAtUtc
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<BranchJoinResult> JoinBranchAsync(
        Guid userId,
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        var branch = await _dbContext.Branches
            .AsNoTracking()
            .Where(item => item.Id == branchId && item.IsActive && item.Community.IsActive)
            .Select(item => new
            {
                item.Id,
                item.CommunityId,
                BranchNameAr = item.NameAr,
                BranchNameEn = item.NameEn,
                CommunityNameAr = item.Community.NameAr,
                CommunityNameEn = item.Community.NameEn
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (branch is null)
        {
            return new BranchJoinResult(MembershipJoinStatus.TargetNotFound, null);
        }

        var alreadyBranchMember = await _dbContext.BranchMemberships
            .AsNoTracking()
            .AnyAsync(
                membership => membership.UserId == userId
                    && membership.BranchId == branchId
                    && membership.LeftAtUtc == null,
                cancellationToken);

        if (alreadyBranchMember)
        {
            return new BranchJoinResult(MembershipJoinStatus.AlreadyMember, null);
        }

        var alreadyCommunityMember = await _dbContext.CommunityMemberships
            .AsNoTracking()
            .AnyAsync(
                membership => membership.UserId == userId
                    && membership.CommunityId == branch.CommunityId
                    && membership.LeftAtUtc == null,
                cancellationToken);

        var nowUtc = DateTime.UtcNow;
        var branchMembership = new BranchMembership
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            BranchId = branch.Id,
            JoinedAtUtc = nowUtc
        };

        CommunityMembership? communityMembership = null;
        if (!alreadyCommunityMember)
        {
            communityMembership = new CommunityMembership
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                CommunityId = branch.CommunityId,
                JoinedAtUtc = nowUtc
            };

            _dbContext.CommunityMemberships.Add(communityMembership);
        }

        _dbContext.BranchMemberships.Add(branchMembership);

        var autoJoinedCommunity = communityMembership is not null;

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            _dbContext.Entry(branchMembership).State = EntityState.Detached;
            if (communityMembership is not null)
            {
                _dbContext.Entry(communityMembership).State = EntityState.Detached;
            }

            if (await _dbContext.BranchMemberships.AsNoTracking().AnyAsync(
                existing => existing.UserId == userId
                    && existing.BranchId == branchId
                    && existing.LeftAtUtc == null,
                cancellationToken))
            {
                return new BranchJoinResult(MembershipJoinStatus.AlreadyMember, null);
            }

            var communityNowJoined = await _dbContext.CommunityMemberships
                .AsNoTracking()
                .AnyAsync(
                    existing => existing.UserId == userId
                        && existing.CommunityId == branch.CommunityId
                        && existing.LeftAtUtc == null,
                    cancellationToken);

            if (!communityNowJoined)
            {
                throw;
            }

            autoJoinedCommunity = false;
            branchMembership = new BranchMembership
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                BranchId = branch.Id,
                JoinedAtUtc = DateTime.UtcNow
            };
            _dbContext.BranchMemberships.Add(branchMembership);

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                _dbContext.Entry(branchMembership).State = EntityState.Detached;

                if (await _dbContext.BranchMemberships.AsNoTracking().AnyAsync(
                    existing => existing.UserId == userId
                        && existing.BranchId == branchId
                        && existing.LeftAtUtc == null,
                    cancellationToken))
                {
                    return new BranchJoinResult(MembershipJoinStatus.AlreadyMember, null);
                }

                throw;
            }
        }

        return new BranchJoinResult(
            MembershipJoinStatus.Succeeded,
            new BranchMembershipResponse
            {
                MembershipId = branchMembership.Id,
                BranchId = branch.Id,
                CommunityId = branch.CommunityId,
                BranchNameAr = branch.BranchNameAr,
                BranchNameEn = branch.BranchNameEn,
                CommunityNameAr = branch.CommunityNameAr,
                CommunityNameEn = branch.CommunityNameEn,
                JoinedAtUtc = branchMembership.JoinedAtUtc,
                AutoJoinedCommunity = autoJoinedCommunity
            });
    }

    public async Task<MembershipLeaveStatus> LeaveBranchAsync(
        Guid userId,
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        var membership = await _dbContext.BranchMemberships
            .FirstOrDefaultAsync(
                item => item.UserId == userId
                    && item.BranchId == branchId
                    && item.LeftAtUtc == null,
                cancellationToken);

        if (membership is null)
        {
            return MembershipLeaveStatus.NotMember;
        }

        membership.LeftAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MembershipLeaveStatus.Succeeded;
    }

    public async Task<PagedResponse<MembershipMemberResponse>?> GetBranchMembersAsync(
        Guid branchId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var branchExists = await _dbContext.Branches
            .AsNoTracking()
            .AnyAsync(
                branch => branch.Id == branchId && branch.IsActive && branch.Community.IsActive,
                cancellationToken);

        if (!branchExists)
        {
            return null;
        }

        var (normalizedPage, normalizedPageSize) = NormalizePagination(page, pageSize);

        var query = _dbContext.BranchMemberships
            .AsNoTracking()
            .Where(membership => membership.BranchId == branchId
                && membership.LeftAtUtc == null
                && membership.User.IsActive
                && !membership.User.IsDeleted);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = totalCount == 0
            ? []
            : await query
                .OrderByDescending(membership => membership.JoinedAtUtc)
                .ThenByDescending(membership => membership.Id)
                .Skip((normalizedPage - 1) * normalizedPageSize)
                .Take(normalizedPageSize)
                .Select(membership => new MembershipMemberResponse
                {
                    MembershipId = membership.Id,
                    UserId = membership.UserId,
                    UserName = membership.User.UserName ?? string.Empty,
                    DisplayName = membership.User.DisplayName,
                    AvatarMediaId = membership.User.AvatarMediaId,
                    JoinedAtUtc = membership.JoinedAtUtc
                })
                .ToListAsync(cancellationToken);

        return CreatePagedResponse(items, normalizedPage, normalizedPageSize, totalCount);
    }

    public async Task<IReadOnlyList<MyBranchMembershipResponse>> GetMyBranchMembershipsAsync(
        Guid userId,
        Guid? communityId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.BranchMemberships
            .AsNoTracking()
            .Where(membership => membership.UserId == userId
                && membership.LeftAtUtc == null
                && membership.Branch.IsActive
                && membership.Branch.Community.IsActive);

        if (communityId.HasValue)
        {
            query = query.Where(membership => membership.Branch.CommunityId == communityId.Value);
        }

        return await query
            .OrderByDescending(membership => membership.JoinedAtUtc)
            .ThenByDescending(membership => membership.Id)
            .Select(membership => new MyBranchMembershipResponse
            {
                MembershipId = membership.Id,
                BranchId = membership.BranchId,
                CommunityId = membership.Branch.CommunityId,
                BranchNameAr = membership.Branch.NameAr,
                BranchNameEn = membership.Branch.NameEn,
                CommunityNameAr = membership.Branch.Community.NameAr,
                CommunityNameEn = membership.Branch.Community.NameEn,
                JoinedAtUtc = membership.JoinedAtUtc
            })
            .ToListAsync(cancellationToken);
    }

    private static (int Page, int PageSize) NormalizePagination(int page, int pageSize)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize < 1 ? 20 : Math.Min(pageSize, MaxPageSize);
        return (normalizedPage, normalizedPageSize);
    }

    private static PagedResponse<T> CreatePagedResponse<T>(
        IReadOnlyList<T> items,
        int page,
        int pageSize,
        int totalCount)
    {
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)pageSize);

        return new PagedResponse<T>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasNextPage = page < totalPages,
            HasPreviousPage = page > 1 && totalPages > 0
        };
    }
}
