using System.Text.Encodings.Web;
using System.Text.Json;
using graduation_project_backend.Data;
using graduation_project_backend.Models.Badge;
using graduation_project_backend.Models.Community;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Models.Course;
using graduation_project_backend.Models.Exam;
using graduation_project_backend.Models.Profile;
using graduation_project_backend.Models.User;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace graduation_project_backend.Services.Seeding;

/// <summary>
/// Secret-free, GUID-free export bundle containing only natural keys.
/// NEVER includes passwords, tokens, keys, or local GUIDs.
/// </summary>
public sealed class DemoEngagementBundle
{
    public int SchemaVersion { get; set; } = 1;
    public DateTime ExportedAtUtc { get; set; }
    public List<ExportEngagementUser> Users { get; set; } = [];
    public List<ExportCommunityMembership> CommunityMemberships { get; set; } = [];
    public List<ExportBranchMembership> BranchMemberships { get; set; } = [];
    public List<ExportBadgeGrant> Badges { get; set; } = [];
    public List<ExportPost> Posts { get; set; } = [];
    public List<ExportComment> Comments { get; set; } = [];
    public List<ExportPostReaction> PostLikes { get; set; } = [];
    public List<ExportPostReaction> PostSaves { get; set; } = [];
    public List<ExportCommentLike> CommentLikes { get; set; } = [];
    public List<ExportCourseEnrollment> CourseEnrollments { get; set; } = [];
    public List<ExportExamAttempt> ExamAttempts { get; set; } = [];
}

public sealed class ExportEngagementUser
{
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string StudyBio { get; set; } = string.Empty;
    public string University { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string CommunityHeadline { get; set; } = string.Empty;
    public string CommunityBio { get; set; } = string.Empty;
    public string Website { get; set; } = string.Empty;
}

public sealed class ExportCommunityMembership
{
    public string UserName { get; set; } = string.Empty;
    public string CommunityNameEn { get; set; } = string.Empty;
}

public sealed class ExportBranchMembership
{
    public string UserName { get; set; } = string.Empty;
    public string CommunityNameEn { get; set; } = string.Empty;
    public string BranchNameEn { get; set; } = string.Empty;
}

public sealed class ExportBadgeGrant
{
    public string UserName { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? CommunityNameEn { get; set; }
    public string? Credential { get; set; }
    public string? Details { get; set; }
    public string? Proof { get; set; }
}

public sealed class ExportPost
{
    public string Key { get; set; } = string.Empty;
    public string AuthorUserName { get; set; } = string.Empty;
    public string Section { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? CommunityNameEn { get; set; }
    public string? BranchNameEn { get; set; }
    public string Text { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];
    public int? AchievementMinutes { get; set; }
    public string? AchievementTask { get; set; }
    public int? AchievementStreak { get; set; }
}

public sealed class ExportComment
{
    public string PostKey { get; set; } = string.Empty;
    public string AuthorUserName { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
}

public sealed class ExportPostReaction
{
    public string PostKey { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
}

public sealed class ExportCommentLike
{
    public string PostKey { get; set; } = string.Empty;
    public string CommentAuthorUserName { get; set; } = string.Empty;
    public string CommentText { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
}

public sealed class ExportCourseEnrollment
{
    public string UserName { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public List<int> CompletedLessonSortOrders { get; set; } = [];
}

public sealed class ExportExamAttempt
{
    public string UserName { get; set; } = string.Empty;
    public string ExamTitle { get; set; } = string.Empty;
    public int VersionNumber { get; set; }
    public List<ExportExamAnswer> Answers { get; set; } = [];
}

public sealed class ExportExamAnswer
{
    public int QuestionDisplayOrder { get; set; }
    public int? SelectedOptionDisplayOrder { get; set; }
}

public sealed class DemoEngagementTransferService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static async Task<DemoEngagementBundle> ExportAsync(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        string outputPath,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var allowedUserNames = DemoEngagementSeeder.Users
            .Select(u => u.UserName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var users = await dbContext.Users
            .AsNoTracking()
            .Include(u => u.StudyProfile)
            .Include(u => u.CommunityProfile)
            .Where(u => u.UserName != null && allowedUserNames.Contains(u.UserName))
            .OrderBy(u => u.UserName)
            .ToListAsync(cancellationToken);

        var userIds = users.Select(u => u.Id).ToHashSet();
        var userNameById = users.ToDictionary(u => u.Id, u => u.UserName!);

        var bundle = new DemoEngagementBundle { ExportedAtUtc = DateTime.UtcNow };

        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault(DemoEngagementSeeder.IsAllowedEngagementRole);
            if (role is null)
            {
                // Strictly never export Admin users.
                continue;
            }

            bundle.Users.Add(new ExportEngagementUser
            {
                UserName = user.UserName!,
                Email = user.Email ?? string.Empty,
                DisplayName = user.DisplayName,
                Role = role,
                StudyBio = user.StudyProfile?.Bio ?? string.Empty,
                University = user.StudyProfile?.University ?? user.CommunityProfile?.University ?? string.Empty,
                Location = user.StudyProfile?.Location ?? string.Empty,
                CommunityHeadline = user.CommunityProfile?.Headline ?? string.Empty,
                CommunityBio = user.CommunityProfile?.Bio ?? string.Empty,
                Website = user.StudyProfile?.Website ?? user.CommunityProfile?.Website ?? string.Empty
            });
        }

        var exportedUserIds = users
            .Where(u => bundle.Users.Any(bu => string.Equals(bu.UserName, u.UserName, StringComparison.OrdinalIgnoreCase)))
            .Select(u => u.Id)
            .ToHashSet();

        // Memberships
        var commMemberships = await dbContext.CommunityMemberships
            .AsNoTracking()
            .Include(m => m.Community)
            .Where(m => exportedUserIds.Contains(m.UserId) && m.LeftAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var m in commMemberships)
        {
            bundle.CommunityMemberships.Add(new ExportCommunityMembership
            {
                UserName = userNameById[m.UserId],
                CommunityNameEn = m.Community.NameEn
            });
        }

        var branchMemberships = await dbContext.BranchMemberships
            .AsNoTracking()
            .Include(m => m.Branch)
                .ThenInclude(b => b.Community)
            .Where(m => exportedUserIds.Contains(m.UserId) && m.LeftAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var m in branchMemberships)
        {
            bundle.BranchMemberships.Add(new ExportBranchMembership
            {
                UserName = userNameById[m.UserId],
                CommunityNameEn = m.Branch.Community.NameEn,
                BranchNameEn = m.Branch.NameEn
            });
        }

        // Badges
        var grants = await dbContext.BadgeGrants
            .AsNoTracking()
            .Include(g => g.Community)
            .Include(g => g.Experience)
            .Where(g => exportedUserIds.Contains(g.UserId) && g.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var g in grants)
        {
            bundle.Badges.Add(new ExportBadgeGrant
            {
                UserName = userNameById[g.UserId],
                Type = g.Type.ToString(),
                CommunityNameEn = g.Community?.NameEn,
                Credential = g.Experience?.Credential,
                Details = g.Experience?.Details,
                Proof = g.Experience?.Proof.ToString()
            });
        }

        // Posts
        var posts = await dbContext.Posts
            .AsNoTracking()
            .Include(p => p.Community)
            .Include(p => p.Branch)
            .Include(p => p.Tags)
            .Where(p => exportedUserIds.Contains(p.AuthorId) && p.DeletedAtUtc == null)
            .OrderBy(p => p.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var postKeyById = new Dictionary<Guid, string>();
        for (var i = 0; i < posts.Count; i++)
        {
            var p = posts[i];
            var key = $"post-{i + 1}";
            postKeyById[p.Id] = key;
            bundle.Posts.Add(new ExportPost
            {
                Key = key,
                AuthorUserName = userNameById[p.AuthorId],
                Section = p.Section.ToString(),
                Type = p.Type.ToString(),
                CommunityNameEn = p.Community?.NameEn,
                BranchNameEn = p.Branch?.NameEn,
                Text = p.Text,
                Tags = p.Tags.OrderBy(t => t.Value).Select(t => t.Value).ToList(),
                AchievementMinutes = p.AchievementMinutes,
                AchievementTask = p.AchievementTask,
                AchievementStreak = p.AchievementStreak
            });
        }

        var postIds = postKeyById.Keys.ToHashSet();

        // Comments
        var comments = await dbContext.Comments
            .AsNoTracking()
            .Where(c => postIds.Contains(c.PostId) && exportedUserIds.Contains(c.AuthorId) && c.DeletedAtUtc == null)
            .OrderBy(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var commentById = comments.ToDictionary(c => c.Id);
        foreach (var c in comments)
        {
            bundle.Comments.Add(new ExportComment
            {
                PostKey = postKeyById[c.PostId],
                AuthorUserName = userNameById[c.AuthorId],
                Text = c.Text
            });
        }

        // Likes & Saves
        var postLikes = await dbContext.PostLikes
            .AsNoTracking()
            .Where(l => postIds.Contains(l.PostId) && exportedUserIds.Contains(l.UserId))
            .ToListAsync(cancellationToken);
        foreach (var l in postLikes)
        {
            bundle.PostLikes.Add(new ExportPostReaction
            {
                PostKey = postKeyById[l.PostId],
                UserName = userNameById[l.UserId]
            });
        }

        var postSaves = await dbContext.PostSaves
            .AsNoTracking()
            .Where(s => postIds.Contains(s.PostId) && exportedUserIds.Contains(s.UserId))
            .ToListAsync(cancellationToken);
        foreach (var s in postSaves)
        {
            bundle.PostSaves.Add(new ExportPostReaction
            {
                PostKey = postKeyById[s.PostId],
                UserName = userNameById[s.UserId]
            });
        }

        var commentIds = commentById.Keys.ToHashSet();
        var commentLikes = await dbContext.CommentLikes
            .AsNoTracking()
            .Where(l => commentIds.Contains(l.CommentId) && exportedUserIds.Contains(l.UserId))
            .ToListAsync(cancellationToken);
        foreach (var l in commentLikes)
        {
            var c = commentById[l.CommentId];
            bundle.CommentLikes.Add(new ExportCommentLike
            {
                PostKey = postKeyById[c.PostId],
                CommentAuthorUserName = userNameById[c.AuthorId],
                CommentText = c.Text,
                UserName = userNameById[l.UserId]
            });
        }

        // Course enrollments + progress
        var enrollments = await dbContext.CourseEnrollments
            .AsNoTracking()
            .Include(e => e.Course)
            .Include(e => e.ProgressEntries)
                .ThenInclude(p => p.CourseLesson)
            .Where(e => exportedUserIds.Contains(e.UserId) && e.LeftAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var e in enrollments)
        {
            bundle.CourseEnrollments.Add(new ExportCourseEnrollment
            {
                UserName = userNameById[e.UserId],
                CourseTitle = e.Course.Title,
                CompletedLessonSortOrders = e.ProgressEntries
                    .Select(p => p.CourseLesson.SortOrder)
                    .OrderBy(x => x)
                    .ToList()
            });
        }

        // Exam attempts
        var attempts = await dbContext.ExamAttempts
            .AsNoTracking()
            .Include(a => a.Exam)
            .Include(a => a.ExamVersion)
            .Include(a => a.Answers)
                .ThenInclude(ans => ans.ExamQuestion)
            .Include(a => a.Answers)
                .ThenInclude(ans => ans.SelectedOption)
            .Where(a => exportedUserIds.Contains(a.UserId))
            .ToListAsync(cancellationToken);

        foreach (var a in attempts)
        {
            bundle.ExamAttempts.Add(new ExportExamAttempt
            {
                UserName = userNameById[a.UserId],
                ExamTitle = a.ExamVersion.Title,
                VersionNumber = a.ExamVersion.VersionNumber,
                Answers = a.Answers
                    .OrderBy(ans => ans.ExamQuestion.DisplayOrder)
                    .Select(ans => new ExportExamAnswer
                    {
                        QuestionDisplayOrder = ans.ExamQuestion.DisplayOrder,
                        SelectedOptionDisplayOrder = ans.SelectedOption?.DisplayOrder
                    })
                    .ToList()
            });
        }

        var fullPath = Path.GetFullPath(outputPath);
        var dir = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        await File.WriteAllTextAsync(fullPath, JsonSerializer.Serialize(bundle, JsonOptions), cancellationToken);
        logger.LogInformation("DemoEngagementTransferService exported {Users} users, {Posts} posts, {Badges} badges to '{Path}'.",
            bundle.Users.Count, bundle.Posts.Count, bundle.Badges.Count, fullPath);

        return bundle;
    }

    public static async Task<DemoEngagementSeedSummary> ImportFromFileAsync(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        IHostEnvironment environment,
        string inputPath,
        bool dryRun,
        bool confirmProduction,
        string? credentialsOutputPath,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        if (environment.IsProduction() && !dryRun && !confirmProduction)
        {
            throw new InvalidOperationException(
                "Importing engagement data into Production requires the explicit '--confirm-production' flag (or use '--dry-run' first).");
        }

        if (!File.Exists(inputPath))
        {
            throw new FileNotFoundException("Engagement bundle file not found.", inputPath);
        }

        var rawJson = await File.ReadAllTextAsync(inputPath, cancellationToken);
        var bundle = JsonSerializer.Deserialize<DemoEngagementBundle>(rawJson, JsonOptions)
            ?? throw new InvalidOperationException("Unable to deserialize engagement bundle JSON.");

        var summary = new DemoEngagementSeedSummary { DryRun = dryRun };
        var createdCredentials = new List<GeneratedCredentialEntry>();
        var now = DateTime.UtcNow;

        if (!dryRun)
        {
            await DemoEngagementSeeder.EnsureAllowedRolesExistAsync(roleManager);
        }

        await using var transaction = (!dryRun && dbContext.Database.IsRelational())
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        try
        {
            var usersByName = new Dictionary<string, ApplicationUser>(StringComparer.OrdinalIgnoreCase);

            foreach (var u in bundle.Users)
            {
                if (!DemoEngagementSeeder.IsAllowedEngagementRole(u.Role))
                {
                    throw new InvalidOperationException(
                        $"Import refused: role '{u.Role}' is forbidden. Only Student and Instructor may be imported.");
                }

                var existingByName = await userManager.FindByNameAsync(u.UserName);
                var existingByEmail = await userManager.FindByEmailAsync(u.Email);

                if (existingByName is not null || existingByEmail is not null)
                {
                    summary.UsersSkipped.Add(u.UserName);
                    if (existingByName is not null &&
                        string.Equals(existingByName.Email, u.Email, StringComparison.OrdinalIgnoreCase))
                    {
                        usersByName[u.UserName] = existingByName;
                    }
                    continue;
                }

                if (dryRun)
                {
                    summary.UsersCreated.Add(u.UserName);
                    summary.ProfilesCreated += 2;
                    continue;
                }

                var password = DemoEngagementSeeder.GenerateStrongUniquePassword();
                var user = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = u.UserName,
                    Email = u.Email,
                    DisplayName = u.DisplayName,
                    CreatedAtUtc = now,
                    IsActive = true,
                    IsDeleted = false,
                    EmailConfirmed = false
                };

                var createResult = await userManager.CreateAsync(user, password);
                if (!createResult.Succeeded)
                {
                    var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Failed to import user '{u.UserName}': {errors}");
                }

                var roleResult = await userManager.AddToRoleAsync(user, u.Role);
                if (!roleResult.Succeeded)
                {
                    var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Failed to assign role '{u.Role}' to '{u.UserName}': {errors}");
                }

                createdCredentials.Add(new GeneratedCredentialEntry(
                    user.UserName!,
                    user.Email!,
                    user.DisplayName,
                    u.Role,
                    password,
                    now));

                usersByName[u.UserName] = user;
                summary.UsersCreated.Add(u.UserName);

                if (!await dbContext.UserStudyProfiles.AnyAsync(p => p.UserId == user.Id, cancellationToken))
                {
                    dbContext.UserStudyProfiles.Add(new UserStudyProfile
                    {
                        UserId = user.Id,
                        Bio = u.StudyBio,
                        University = u.University,
                        Location = u.Location,
                        Website = u.Website,
                        JoinedAtUtc = now
                    });
                    summary.ProfilesCreated++;
                }

                if (!await dbContext.UserCommunityProfiles.AnyAsync(p => p.UserId == user.Id, cancellationToken))
                {
                    dbContext.UserCommunityProfiles.Add(new UserCommunityProfile
                    {
                        UserId = user.Id,
                        Headline = u.CommunityHeadline,
                        Bio = u.CommunityBio,
                        University = u.University,
                        Website = u.Website,
                        JoinedAtUtc = now
                    });
                    summary.ProfilesCreated++;
                }
            }

            if (dryRun)
            {
                summary.CommunityMembershipsCreated = bundle.CommunityMemberships.Count;
                summary.BranchMembershipsCreated = bundle.BranchMemberships.Count;
                summary.BadgeGrantsCreated = bundle.Badges.Count;
                summary.BadgeExperiencesCreated = bundle.Badges.Count(b =>
                    !string.IsNullOrWhiteSpace(b.Credential) &&
                    !string.IsNullOrWhiteSpace(b.Proof));
                summary.PostsCreated = bundle.Posts.Count;
                summary.CommentsCreated = bundle.Comments.Count;
                summary.PostLikesCreated = bundle.PostLikes.Count;
                summary.PostSavesCreated = bundle.PostSaves.Count;
                summary.CommentLikesCreated = bundle.CommentLikes.Count;
                summary.CourseEnrollmentsCreated = bundle.CourseEnrollments.Count;
                summary.LessonProgressCreated = bundle.CourseEnrollments.Sum(e => e.CompletedLessonSortOrders.Count);
                summary.ExamAttemptsCreated = bundle.ExamAttempts.Count;
                summary.ExamAnswersCreated = bundle.ExamAttempts.Sum(a => a.Answers.Count);
                return summary;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            var communitiesByNameEn = await dbContext.Communities
                .Where(c => c.IsActive)
                .ToDictionaryAsync(c => c.NameEn, StringComparer.OrdinalIgnoreCase, cancellationToken);

            var branches = await dbContext.Branches
                .Include(b => b.Community)
                .Where(b => b.IsActive)
                .ToListAsync(cancellationToken);

            var branchesByKey = branches.ToDictionary(
                b => (b.Community.NameEn.ToLowerInvariant(), b.NameEn.ToLowerInvariant()));

            // Memberships
            foreach (var m in bundle.CommunityMemberships)
            {
                if (!usersByName.TryGetValue(m.UserName, out var user) ||
                    !communitiesByNameEn.TryGetValue(m.CommunityNameEn, out var community))
                {
                    continue;
                }

                if (await dbContext.CommunityMemberships.AnyAsync(
                    x => x.UserId == user.Id && x.CommunityId == community.Id && x.LeftAtUtc == null, cancellationToken))
                {
                    summary.CommunityMembershipsSkipped++;
                    continue;
                }

                dbContext.CommunityMemberships.Add(new CommunityMembership
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    CommunityId = community.Id,
                    JoinedAtUtc = now
                });
                summary.CommunityMembershipsCreated++;
            }

            foreach (var m in bundle.BranchMemberships)
            {
                if (!usersByName.TryGetValue(m.UserName, out var user) ||
                    !branchesByKey.TryGetValue((m.CommunityNameEn.ToLowerInvariant(), m.BranchNameEn.ToLowerInvariant()), out var branch))
                {
                    continue;
                }

                if (await dbContext.BranchMemberships.AnyAsync(
                    x => x.UserId == user.Id && x.BranchId == branch.Id && x.LeftAtUtc == null, cancellationToken))
                {
                    summary.BranchMembershipsSkipped++;
                    continue;
                }

                dbContext.BranchMemberships.Add(new BranchMembership
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    BranchId = branch.Id,
                    JoinedAtUtc = now
                });
                summary.BranchMembershipsCreated++;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            // Badges
            foreach (var b in bundle.Badges)
            {
                if (!usersByName.TryGetValue(b.UserName, out var user) ||
                    !Enum.TryParse<BadgeType>(b.Type, ignoreCase: true, out var badgeType))
                {
                    continue;
                }

                Guid? communityId = null;
                if (badgeType == BadgeType.Expert)
                {
                    if (string.IsNullOrWhiteSpace(b.CommunityNameEn) ||
                        !communitiesByNameEn.TryGetValue(b.CommunityNameEn, out var community))
                    {
                        continue;
                    }
                    communityId = community.Id;
                }

                if (await dbContext.BadgeGrants.AnyAsync(
                    g => g.UserId == user.Id && g.Type == badgeType && g.CommunityId == communityId && g.RevokedAtUtc == null,
                    cancellationToken))
                {
                    summary.BadgeGrantsSkipped++;
                    continue;
                }

                var grant = new BadgeGrant
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    Type = badgeType,
                    CommunityId = communityId,
                    GrantedAtUtc = now
                };
                dbContext.BadgeGrants.Add(grant);
                summary.BadgeGrantsCreated++;

                if (!string.IsNullOrWhiteSpace(b.Credential) &&
                    Enum.TryParse<BadgeExperienceProofType>(b.Proof, ignoreCase: true, out var proofType))
                {
                    dbContext.BadgeExperiences.Add(new BadgeExperience
                    {
                        Id = Guid.NewGuid(),
                        UserId = user.Id,
                        BadgeGrantId = grant.Id,
                        Credential = b.Credential,
                        Details = b.Details ?? string.Empty,
                        Proof = proofType,
                        VerifiedAtUtc = now
                    });
                    summary.BadgeExperiencesCreated++;
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            // Posts
            var postsByKey = new Dictionary<string, Post>(StringComparer.Ordinal);
            foreach (var p in bundle.Posts)
            {
                if (!usersByName.TryGetValue(p.AuthorUserName, out var author) ||
                    !Enum.TryParse<PostSection>(p.Section, ignoreCase: true, out var section) ||
                    !Enum.TryParse<PostType>(p.Type, ignoreCase: true, out var postType))
                {
                    continue;
                }

                Guid? communityId = null;
                Guid? branchId = null;
                if (section == PostSection.Community)
                {
                    if (string.IsNullOrWhiteSpace(p.CommunityNameEn) ||
                        !communitiesByNameEn.TryGetValue(p.CommunityNameEn, out var community))
                    {
                        continue;
                    }
                    communityId = community.Id;

                    if (!string.IsNullOrWhiteSpace(p.BranchNameEn) &&
                        branchesByKey.TryGetValue((p.CommunityNameEn.ToLowerInvariant(), p.BranchNameEn.ToLowerInvariant()), out var branch))
                    {
                        branchId = branch.Id;
                    }
                }

                var existingPost = await dbContext.Posts.FirstOrDefaultAsync(
                    x => x.AuthorId == author.Id && x.Text == p.Text && x.DeletedAtUtc == null,
                    cancellationToken);

                if (existingPost is not null)
                {
                    postsByKey[p.Key] = existingPost;
                    summary.PostsSkipped++;
                    continue;
                }

                var post = new Post
                {
                    Id = Guid.NewGuid(),
                    AuthorId = author.Id,
                    Section = section,
                    Type = postType,
                    CommunityId = communityId,
                    BranchId = branchId,
                    Text = p.Text,
                    AchievementMinutes = p.AchievementMinutes,
                    AchievementTask = p.AchievementTask,
                    AchievementStreak = p.AchievementStreak,
                    CreatedAtUtc = now
                };

                foreach (var tag in p.Tags)
                {
                    post.Tags.Add(new PostTag { Id = Guid.NewGuid(), PostId = post.Id, Value = tag });
                }

                dbContext.Posts.Add(post);
                postsByKey[p.Key] = post;
                summary.PostsCreated++;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            // Comments
            var commentsByNaturalKey = new Dictionary<(Guid PostId, Guid AuthorId, string Text), Comment>();
            foreach (var c in bundle.Comments)
            {
                if (!postsByKey.TryGetValue(c.PostKey, out var post) ||
                    !usersByName.TryGetValue(c.AuthorUserName, out var author))
                {
                    continue;
                }

                var existingComment = await dbContext.Comments.FirstOrDefaultAsync(
                    x => x.PostId == post.Id && x.AuthorId == author.Id && x.Text == c.Text && x.DeletedAtUtc == null,
                    cancellationToken);

                if (existingComment is not null)
                {
                    commentsByNaturalKey[(post.Id, author.Id, c.Text)] = existingComment;
                    summary.CommentsSkipped++;
                    continue;
                }

                var comment = new Comment
                {
                    Id = Guid.NewGuid(),
                    PostId = post.Id,
                    AuthorId = author.Id,
                    Text = c.Text,
                    CreatedAtUtc = now
                };
                dbContext.Comments.Add(comment);
                commentsByNaturalKey[(post.Id, author.Id, c.Text)] = comment;
                summary.CommentsCreated++;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            foreach (var l in bundle.PostLikes)
            {
                if (!postsByKey.TryGetValue(l.PostKey, out var post) ||
                    !usersByName.TryGetValue(l.UserName, out var user))
                {
                    continue;
                }

                if (await dbContext.PostLikes.AnyAsync(x => x.PostId == post.Id && x.UserId == user.Id, cancellationToken))
                {
                    summary.PostLikesSkipped++;
                    continue;
                }

                dbContext.PostLikes.Add(new PostLike { Id = Guid.NewGuid(), PostId = post.Id, UserId = user.Id, CreatedAtUtc = now });
                summary.PostLikesCreated++;
            }

            foreach (var s in bundle.PostSaves)
            {
                if (!postsByKey.TryGetValue(s.PostKey, out var post) ||
                    !usersByName.TryGetValue(s.UserName, out var user))
                {
                    continue;
                }

                if (await dbContext.PostSaves.AnyAsync(x => x.PostId == post.Id && x.UserId == user.Id, cancellationToken))
                {
                    summary.PostSavesSkipped++;
                    continue;
                }

                dbContext.PostSaves.Add(new PostSave { Id = Guid.NewGuid(), PostId = post.Id, UserId = user.Id, CreatedAtUtc = now });
                summary.PostSavesCreated++;
            }

            foreach (var l in bundle.CommentLikes)
            {
                if (!postsByKey.TryGetValue(l.PostKey, out var post) ||
                    !usersByName.TryGetValue(l.CommentAuthorUserName, out var cAuthor) ||
                    !usersByName.TryGetValue(l.UserName, out var liker) ||
                    !commentsByNaturalKey.TryGetValue((post.Id, cAuthor.Id, l.CommentText), out var comment))
                {
                    continue;
                }

                if (await dbContext.CommentLikes.AnyAsync(x => x.CommentId == comment.Id && x.UserId == liker.Id, cancellationToken))
                {
                    summary.CommentLikesSkipped++;
                    continue;
                }

                dbContext.CommentLikes.Add(new CommentLike { Id = Guid.NewGuid(), CommentId = comment.Id, UserId = liker.Id, CreatedAtUtc = now });
                summary.CommentLikesCreated++;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            // Course enrollments & progress
            var coursesByTitle = await dbContext.Courses
                .Include(c => c.Lessons)
                .Where(c => c.Status == CourseStatus.Published && c.DeletedAtUtc == null)
                .ToDictionaryAsync(c => c.Title, StringComparer.OrdinalIgnoreCase, cancellationToken);

            foreach (var e in bundle.CourseEnrollments)
            {
                if (!usersByName.TryGetValue(e.UserName, out var user) ||
                    !coursesByTitle.TryGetValue(e.CourseTitle, out var course))
                {
                    continue;
                }

                var enrollment = await dbContext.CourseEnrollments.FirstOrDefaultAsync(
                    x => x.UserId == user.Id && x.CourseId == course.Id && x.LeftAtUtc == null,
                    cancellationToken);

                if (enrollment is null)
                {
                    enrollment = new CourseEnrollment
                    {
                        Id = Guid.NewGuid(),
                        CourseId = course.Id,
                        UserId = user.Id,
                        EnrolledAtUtc = now
                    };
                    dbContext.CourseEnrollments.Add(enrollment);
                    await dbContext.SaveChangesAsync(cancellationToken);
                    summary.CourseEnrollmentsCreated++;
                }
                else
                {
                    summary.CourseEnrollmentsSkipped++;
                }

                foreach (var sortOrder in e.CompletedLessonSortOrders)
                {
                    var lesson = course.Lessons.FirstOrDefault(l => l.SortOrder == sortOrder);
                    if (lesson is null)
                    {
                        continue;
                    }

                    if (await dbContext.CourseLessonProgress.AnyAsync(
                        p => p.CourseEnrollmentId == enrollment.Id && p.CourseLessonId == lesson.Id, cancellationToken))
                    {
                        summary.LessonProgressSkipped++;
                    }
                    else
                    {
                        dbContext.CourseLessonProgress.Add(new CourseLessonProgress
                        {
                            CourseEnrollmentId = enrollment.Id,
                            CourseLessonId = lesson.Id,
                            CompletedAtUtc = now
                        });
                        summary.LessonProgressCreated++;
                    }
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            // Exam attempts
            var versions = await dbContext.ExamVersions
                .Include(v => v.Exam)
                .Include(v => v.Questions)
                    .ThenInclude(q => q.Options)
                .Where(v => v.Exam.Status == ExamStatus.Published && v.Exam.DeletedAtUtc == null)
                .ToListAsync(cancellationToken);

            var versionByKey = versions.ToDictionary(
                v => (v.Title.ToLowerInvariant(), v.VersionNumber));

            foreach (var a in bundle.ExamAttempts)
            {
                if (!usersByName.TryGetValue(a.UserName, out var user) ||
                    !versionByKey.TryGetValue((a.ExamTitle.ToLowerInvariant(), a.VersionNumber), out var version) ||
                    version.Questions.Count == 0)
                {
                    continue;
                }

                if (await dbContext.ExamAttempts.AnyAsync(
                    x => x.UserId == user.Id && x.ExamVersionId == version.Id, cancellationToken))
                {
                    summary.ExamAttemptsSkipped++;
                    continue;
                }

                var maxScore = version.Questions.Sum(q => Math.Max(1, q.Points));
                var totalScore = 0;

                var attempt = new ExamAttempt
                {
                    Id = Guid.NewGuid(),
                    ExamId = version.ExamId,
                    ExamVersionId = version.Id,
                    UserId = user.Id,
                    StartedAtUtc = now.AddMinutes(-15),
                    SubmittedAtUtc = now.AddMinutes(-2),
                    MaxScore = maxScore,
                    PassingScore = version.PassingScore,
                    TotalQuestions = version.Questions.Count
                };

                var answers = new List<ExamAnswer>();
                foreach (var ans in a.Answers)
                {
                    var question = version.Questions.FirstOrDefault(q => q.DisplayOrder == ans.QuestionDisplayOrder);
                    if (question is null)
                    {
                        continue;
                    }

                    var selectedOpt = ans.SelectedOptionDisplayOrder.HasValue
                        ? question.Options.FirstOrDefault(o => o.DisplayOrder == ans.SelectedOptionDisplayOrder.Value)
                        : null;
                    var isCorrect = selectedOpt is not null && selectedOpt.IsCorrect;
                    var earned = isCorrect ? Math.Max(1, question.Points) : 0;
                    totalScore += earned;

                    answers.Add(new ExamAnswer
                    {
                        Id = Guid.NewGuid(),
                        ExamAttemptId = attempt.Id,
                        ExamVersionId = version.Id,
                        ExamQuestionId = question.Id,
                        SelectedOptionId = selectedOpt?.Id,
                        IsCorrect = isCorrect,
                        EarnedPoints = earned,
                        AnsweredAtUtc = now.AddMinutes(-3)
                    });
                }

                attempt.Score = Math.Min(totalScore, maxScore);
                dbContext.ExamAttempts.Add(attempt);
                dbContext.ExamAnswers.AddRange(answers);
                summary.ExamAttemptsCreated++;
                summary.ExamAnswersCreated += answers.Count;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            if (createdCredentials.Count > 0 && !string.IsNullOrWhiteSpace(credentialsOutputPath))
            {
                await DemoEngagementSeeder.WriteCredentialsFileAsync(credentialsOutputPath, createdCredentials, cancellationToken);
                summary.CredentialsOutputPath = Path.GetFullPath(credentialsOutputPath);
            }

            logger.LogInformation(
                "DemoEngagementTransferService import finished (DryRun={DryRun}): Users=+{UC}/{US}, Badges=+{BC}/{BS}, Posts=+{PoC}/{PoS}, Attempts=+{AC}/{AS}",
                dryRun,
                summary.UsersCreated.Count, summary.UsersSkipped.Count,
                summary.BadgeGrantsCreated, summary.BadgeGrantsSkipped,
                summary.PostsCreated, summary.PostsSkipped,
                summary.ExamAttemptsCreated, summary.ExamAttemptsSkipped);

            return summary;
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw;
        }
    }
}
