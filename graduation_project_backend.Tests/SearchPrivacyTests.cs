using graduation_project_backend.Models.Community;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Models.Course;
using graduation_project_backend.Services;
using graduation_project_backend.Tests.Helpers;

namespace graduation_project_backend.Tests;

public sealed class SearchPrivacyTests
{
    [Fact]
    public async Task Search_EnforcesPublicUserFieldsBlocksMembershipsAndPublishedState()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var searcher = TestDbFactory.CreateUser("searcher", "Searcher User");
        var visibleUser = TestDbFactory.CreateUser("kotlin_dev", "Kotlin Developer");
        var blockedUser = TestDbFactory.CreateUser("kotlin_blocked", "Kotlin Blocked");
        var deletedUser = TestDbFactory.CreateUser("kotlin_deleted", "Kotlin Deleted", isDeleted: true);
        db.Users.AddRange(searcher, visibleUser, blockedUser, deletedUser);

        var joinedComm = TestDbFactory.CreateCommunity("Kotlin Community");
        var unjoinedComm = TestDbFactory.CreateCommunity("Kotlin Private Group");
        var inactiveComm = TestDbFactory.CreateCommunity("Kotlin Inactive", isActive: false);
        db.Communities.AddRange(joinedComm, unjoinedComm, inactiveComm);

        var activeBranch = TestDbFactory.CreateBranch(joinedComm.Id, "Kotlin Coroutines");
        var inactiveBranch = TestDbFactory.CreateBranch(joinedComm.Id, "Kotlin Deprecated", isActive: false);
        db.Branches.AddRange(activeBranch, inactiveBranch);

        db.CommunityMemberships.Add(new CommunityMembership
        {
            Id = Guid.NewGuid(),
            UserId = searcher.Id,
            CommunityId = joinedComm.Id,
            JoinedAtUtc = DateTime.UtcNow
        });
        db.BranchMemberships.Add(new BranchMembership
        {
            Id = Guid.NewGuid(),
            UserId = searcher.Id,
            BranchId = activeBranch.Id,
            JoinedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var socialService = new SocialService(db);
        await socialService.BlockUserAsync(searcher.Id, blockedUser.Id);

        db.Posts.AddRange(
            new Post { Id = Guid.NewGuid(), AuthorId = visibleUser.Id, Section = PostSection.Study, Type = PostType.Post, Text = "Learn Kotlin tips", CreatedAtUtc = DateTime.UtcNow },
            new Post { Id = Guid.NewGuid(), AuthorId = visibleUser.Id, Section = PostSection.Community, Type = PostType.Post, CommunityId = unjoinedComm.Id, Text = "Kotlin in unjoined comm", CreatedAtUtc = DateTime.UtcNow },
            new Post { Id = Guid.NewGuid(), AuthorId = blockedUser.Id, Section = PostSection.Study, Type = PostType.Post, Text = "Kotlin from blocked user", CreatedAtUtc = DateTime.UtcNow },
            new Post { Id = Guid.NewGuid(), AuthorId = visibleUser.Id, Section = PostSection.Study, Type = PostType.Post, Text = "Kotlin deleted post", DeletedAtUtc = DateTime.UtcNow, CreatedAtUtc = DateTime.UtcNow }
        );

        db.Courses.AddRange(
            new Course { Id = Guid.NewGuid(), AuthorId = visibleUser.Id, CommunityId = joinedComm.Id, Level = CourseLevel.Beginner, Title = "Kotlin 101", Description = "Intro", Status = CourseStatus.Published, PublishedAtUtc = DateTime.UtcNow, CreatedAtUtc = DateTime.UtcNow },
            new Course { Id = Guid.NewGuid(), AuthorId = visibleUser.Id, CommunityId = joinedComm.Id, Level = CourseLevel.Beginner, Title = "Kotlin Draft", Description = "Draft", Status = CourseStatus.Draft, CreatedAtUtc = DateTime.UtcNow },
            new Course { Id = Guid.NewGuid(), AuthorId = blockedUser.Id, CommunityId = joinedComm.Id, Level = CourseLevel.Beginner, Title = "Kotlin Blocked", Description = "Blocked", Status = CourseStatus.Published, PublishedAtUtc = DateTime.UtcNow, CreatedAtUtc = DateTime.UtcNow }
        );
        await db.SaveChangesAsync();

        var searchService = new SearchService(db);

        // User search never matches by Email and hides blocked/deleted users
        var emailSearch = await searchService.SearchUsersAsync("kotlin_dev@example.com", searcher.Id, 1, 20);
        Assert.Empty(emailSearch.Items);

        var userSearch = await searchService.SearchUsersAsync("Kotlin", searcher.Id, 1, 20);
        Assert.Single(userSearch.Items);
        Assert.Equal(visibleUser.Id, userSearch.Items[0].UserId);

        // Post search hides blocked, deleted, and unjoined-community posts
        var postSearch = await searchService.SearchPostsAsync("Kotlin", searcher.Id, 1, 20);
        Assert.Single(postSearch.Items);
        Assert.Equal("Learn Kotlin tips", postSearch.Items[0].Text);

        // Community & branch search excludes inactive communities and inactive branches
        var communitySearch = await searchService.SearchCommunitiesAsync("Kotlin", 1, 20);
        Assert.Equal(2, communitySearch.Communities.Items.Count);
        Assert.DoesNotContain(communitySearch.Communities.Items, c => c.Id == inactiveComm.Id);
        Assert.Single(communitySearch.Branches.Items);
        Assert.Equal(activeBranch.Id, communitySearch.Branches.Items[0].Id);

        // Course search returns only published, active-community, non-blocked courses
        var courseSearch = await searchService.SearchCoursesAsync("Kotlin", searcher.Id, 1, 20);
        Assert.Single(courseSearch.Items);
        Assert.Equal("Kotlin 101", courseSearch.Items[0].Title);
    }
}
