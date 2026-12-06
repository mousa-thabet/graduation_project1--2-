using System.Linq.Expressions;
using System.Text.Json;
using graduation_project_backend.Data;
using graduation_project_backend.DTOs.Community;
using graduation_project_backend.Models.Community;
using graduation_project_backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Services;

public sealed class CommunityService : ICommunityService
{
    private readonly ApplicationDbContext _dbContext;

    private static readonly Expression<Func<Community, CommunityResponse>> CommunityProjection =
        community => new CommunityResponse
        {
            Id = community.Id,
            NameAr = community.NameAr,
            NameEn = community.NameEn,
            DescriptionAr = community.DescriptionAr,
            DescriptionEn = community.DescriptionEn,
            Color = community.Color,
            IsGeneral = community.IsGeneral,
            BranchCount = community.Branches.Count(branch => branch.IsActive),
            MemberCount = community.Memberships.Count(membership => membership.LeftAtUtc == null),
            CreatedAtUtc = community.CreatedAtUtc,
            UpdatedAtUtc = community.UpdatedAtUtc
        };

    private static readonly Expression<Func<Branch, BranchProjection>> BranchSelector =
        branch => new BranchProjection
        {
            Id = branch.Id,
            CommunityId = branch.CommunityId,
            NameAr = branch.NameAr,
            NameEn = branch.NameEn,
            DescriptionAr = branch.DescriptionAr,
            DescriptionEn = branch.DescriptionEn,
            TagsJson = branch.TagsJson,
            IsSystemDefined = branch.IsSystemDefined,
            MemberCount = branch.Memberships.Count(membership => membership.LeftAtUtc == null),
            CreatedAtUtc = branch.CreatedAtUtc,
            UpdatedAtUtc = branch.UpdatedAtUtc
        };

    public CommunityService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<CommunityResponse>> GetCommunitiesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Communities
            .AsNoTracking()
            .Where(community => community.IsActive)
            .OrderByDescending(community => community.IsGeneral)
            .ThenBy(community => community.NameEn)
            .Select(CommunityProjection)
            .ToListAsync(cancellationToken);
    }

    public async Task<CommunityDetailResponse?> GetCommunityByIdAsync(
        Guid communityId,
        CancellationToken cancellationToken = default)
    {
        var community = await _dbContext.Communities
            .AsNoTracking()
            .Where(item => item.Id == communityId && item.IsActive)
            .Select(CommunityProjection)
            .FirstOrDefaultAsync(cancellationToken);

        if (community is null)
        {
            return null;
        }

        var branches = await QueryActiveBranchesAsync(
            branch => branch.CommunityId == communityId,
            cancellationToken);

        return new CommunityDetailResponse
        {
            Id = community.Id,
            NameAr = community.NameAr,
            NameEn = community.NameEn,
            DescriptionAr = community.DescriptionAr,
            DescriptionEn = community.DescriptionEn,
            Color = community.Color,
            IsGeneral = community.IsGeneral,
            BranchCount = community.BranchCount,
            MemberCount = community.MemberCount,
            CreatedAtUtc = community.CreatedAtUtc,
            UpdatedAtUtc = community.UpdatedAtUtc,
            Branches = branches
        };
    }

    public async Task<IReadOnlyList<BranchResponse>?> GetBranchesByCommunityIdAsync(
        Guid communityId,
        CancellationToken cancellationToken = default)
    {
        var branches = await QueryActiveBranchesAsync(
            branch => branch.CommunityId == communityId && branch.Community.IsActive,
            cancellationToken);

        if (branches.Count > 0)
        {
            return branches;
        }

        var communityExists = await _dbContext.Communities
            .AsNoTracking()
            .AnyAsync(community => community.Id == communityId && community.IsActive, cancellationToken);

        return communityExists ? branches : null;
    }

    public Task<BranchResponse?> GetBranchByIdAsync(
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        return QuerySingleActiveBranchAsync(
            branch => branch.Id == branchId && branch.Community.IsActive,
            cancellationToken);
    }

    public Task<BranchResponse?> GetBranchByIdAsync(
        Guid communityId,
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        return QuerySingleActiveBranchAsync(
            branch => branch.Id == branchId && branch.CommunityId == communityId && branch.Community.IsActive,
            cancellationToken);
    }

    private async Task<IReadOnlyList<BranchResponse>> QueryActiveBranchesAsync(
        Expression<Func<Branch, bool>> predicate,
        CancellationToken cancellationToken)
    {
        var rows = await _dbContext.Branches
            .AsNoTracking()
            .Where(branch => branch.IsActive)
            .Where(predicate)
            .OrderBy(branch => branch.NameEn)
            .Select(BranchSelector)
            .ToListAsync(cancellationToken);

        return rows.Select(ToBranchResponse).ToList();
    }

    private async Task<BranchResponse?> QuerySingleActiveBranchAsync(
        Expression<Func<Branch, bool>> predicate,
        CancellationToken cancellationToken)
    {
        var row = await _dbContext.Branches
            .AsNoTracking()
            .Where(branch => branch.IsActive)
            .Where(predicate)
            .Select(BranchSelector)
            .FirstOrDefaultAsync(cancellationToken);

        return row is null ? null : ToBranchResponse(row);
    }

    private static BranchResponse ToBranchResponse(BranchProjection projection)
    {
        return new BranchResponse
        {
            Id = projection.Id,
            CommunityId = projection.CommunityId,
            NameAr = projection.NameAr,
            NameEn = projection.NameEn,
            DescriptionAr = projection.DescriptionAr,
            DescriptionEn = projection.DescriptionEn,
            Tags = ParseTags(projection.TagsJson),
            IsSystemDefined = projection.IsSystemDefined,
            MemberCount = projection.MemberCount,
            CreatedAtUtc = projection.CreatedAtUtc,
            UpdatedAtUtc = projection.UpdatedAtUtc
        };
    }

    internal static IReadOnlyList<string> ParseTags(string? tagsJson)
    {
        if (string.IsNullOrWhiteSpace(tagsJson))
        {
            return [];
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<string[]>(tagsJson);
            if (parsed is null || parsed.Length == 0)
            {
                return [];
            }

            return parsed
                .Where(tag => !string.IsNullOrWhiteSpace(tag))
                .Select(tag => tag.Trim())
                .ToArray();
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private sealed class BranchProjection
    {
        public Guid Id { get; init; }
        public Guid CommunityId { get; init; }
        public string NameAr { get; init; } = string.Empty;
        public string NameEn { get; init; } = string.Empty;
        public string DescriptionAr { get; init; } = string.Empty;
        public string DescriptionEn { get; init; } = string.Empty;
        public string TagsJson { get; init; } = "[]";
        public bool IsSystemDefined { get; init; }
        public int MemberCount { get; init; }
        public DateTime CreatedAtUtc { get; init; }
        public DateTime? UpdatedAtUtc { get; init; }
    }
}
