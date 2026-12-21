using graduation_project_backend.Models.Community;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Services;
using graduation_project_backend.Services.Interfaces;
using graduation_project_backend.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Tests;

public sealed class FollowAndFeedTests
{
    [Fact]
    public async Task FollowAndUnfollow_AreIdempotent_AndPreventSelfFollow()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var alice = TestDbFactory.CreateUser("alice");
        var bob = TestDbFactory.CreateUser("bob");
        db.Users.AddRange(alice, bob);
        await db.SaveChangesAsync();

        var followService = new FollowService(db);

        var selfFollow = await followService.FollowUserAsync(alice.Id, alice.Id);
        Assert.Equal(FollowActionStatus.SelfFollowNotAllowed, selfFollow.Status);

        var firstFollow = await followService.FollowUserAsync(alice.Id, bob.Id);
        Assert.Equal(FollowActionStatus.Created, firstFollow.Status);
        Assert.Equal(bob.Id, firstFollow.Follow?.UserId);

        var duplicateFollow = await followService.FollowUserAsync(alice.Id, bob.Id);
        Assert.Equal(FollowActionStatus.AlreadyFollowing, duplicateFollow.Status);

        var activeRows = await db.Follows.CountAsync(f =>
            f.FollowerId == alice.Id && f.FollowedUserId == bob.Id && f.UnfollowedAtUtc == null);
        Assert.Equal(1, activeRows);

        var firstUnfollow = await followService.UnfollowUserAsync(alice.Id, bob.Id);
        Assert.Equal(UnfollowUserStatus.Succeeded, firstUnfollow);

        var secondUnfollow = await followService.UnfollowUserAsync(alice.Id, bob.Id);
        Assert.Equal(UnfollowUserStatus.Succeeded, secondUnfollow);

        var status = await followService.GetFollowStatusAsync(bob.Id, alice.Id);
        Assert.NotNull(status);
        Assert.False(status!.IsFollowing);
        Assert.Equal(0, status.FollowersCount);
    }

    [Fact]
    public async Task Follow_RejectsInactiveOrDeletedUsers_AndHidesBlockedRelationships()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var alice = TestDbFactory.CreateUser("alice");
        var bob = TestDbFactory.CreateUser("bob");
        var charlie = TestDbFactory.CreateUser("charlie");
        var deletedUser = TestDbFactory.CreateUser("deleted_user", isDeleted: true);
        var inactiveUser = TestDbFactory.CreateUser("inactive_user", isActive: false);
        db.Users.AddRange(alice, bob, charlie, deletedUser, inactiveUser);
        await db.SaveChangesAsync();

        var followService = new FollowService(db);
        var socialService = new SocialService(db);

        Assert.Equal(FollowActionStatus.TargetUserNotFound, (await followService.FollowUserAsync(alice.Id, deletedUser.Id)).Status);
        Assert.Equal(FollowActionStatus.TargetUserNotFound, (await followService.FollowUserAsync(alice.Id, inactiveUser.Id)).Status);

        await followService.FollowUserAsync(alice.Id, bob.Id);
        await followService.FollowUserAsync(charlie.Id, bob.Id);

        var blockResult = await socialService.BlockUserAsync(bob.Id, alice.Id);
        Assert.Equal(BlockUserStatus.Succeeded, blockResult.Status);

        // Blocked users cannot follow or see follow lists/status of each other
        Assert.Equal(FollowActionStatus.TargetUserNotFound, (await followService.FollowUserAsync(alice.Id, bob.Id)).Status);
        Assert.Null(await followService.GetFollowStatusAsync(bob.Id, alice.Id));
        Assert.Null(await followService.GetFollowersAsync(bob.Id, alice.Id, 1, 20));
        Assert.Null(await followService.GetFollowingAsync(alice.Id, bob.Id, 1, 20));

        // Third-party viewer sees charlie following bob, not blocked alice
        var publicFollowers = await followService.GetFollowersAsync(bob.Id, charlie.Id, 1, 20);
        Assert.NotNull(publicFollowers);
        Assert.Single(publicFollowers!.Items);
        Assert.Equal(charlie.Id, publicFollowers.Items[0].UserId);
    }

    [Fact]
    public async Task PersonalizedFeed_RespectsFollowingBlocksMembershipsAndDeletedPosts()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var alice = TestDbFactory.CreateUser("alice");
        var bob = TestDbFactory.CreateUser("bob");
        var blockedUser = TestDbFactory.CreateUser("blocked");
        var stranger = TestDbFactory.CreateUser("stranger");
        db.Users.AddRange(alice, bob, blockedUser, stranger);

        var joinedCommunity = TestDbFactory.CreateCommunity("JoinedComm");
        var joinedBranch = TestDbFactory.CreateBranch(joinedCommunity.Id, "JoinedBranch");
        var unjoinedBranch = TestDbFactory.CreateBranch(joinedCommunity.Id, "UnjoinedBranch");
        var otherCommunity = TestDbFactory.CreateCommunity("OtherComm");
        db.Communities.AddRange(joinedCommunity, otherCommunity);
        db.Branches.AddRange(joinedBranch, unjoinedBranch);

        db.CommunityMemberships.Add(new CommunityMembership
        {
            Id = Guid.NewGuid(),
            UserId = alice.Id,
            CommunityId = joinedCommunity.Id,
            JoinedAtUtc = DateTime.UtcNow
        });
        db.BranchMemberships.Add(new BranchMembership
        {
            Id = Guid.NewGuid(),
            UserId = alice.Id,
            BranchId = joinedBranch.Id,
            JoinedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var followService = new FollowService(db);
        var socialService = new SocialService(db);
        var postService = new PostService(db, new FakeContentModerationService());

        await followService.FollowUserAsync(alice.Id, bob.Id);
        await followService.FollowUserAsync(alice.Id, blockedUser.Id);
        await socialService.BlockUserAsync(alice.Id, blockedUser.Id);

        var now = DateTime.UtcNow;
        var ownStudy = new Post { Id = Guid.NewGuid(), AuthorId = alice.Id, Section = PostSection.Study, Type = PostType.Post, Text = "Alice study", CreatedAtUtc = now.AddMinutes(-1) };
        var bobStudy = new Post { Id = Guid.NewGuid(), AuthorId = bob.Id, Section = PostSection.Study, Type = PostType.Post, Text = "Bob study", CreatedAtUtc = now.AddMinutes(-2) };
        var bobJoinedBranchPost = new Post { Id = Guid.NewGuid(), AuthorId = bob.Id, Section = PostSection.Community, Type = PostType.Post, CommunityId = joinedCommunity.Id, BranchId = joinedBranch.Id, Text = "Bob joined branch", CreatedAtUtc = now.AddMinutes(-3) };
        var bobUnjoinedBranchPost = new Post { Id = Guid.NewGuid(), AuthorId = bob.Id, Section = PostSection.Community, Type = PostType.Post, CommunityId = joinedCommunity.Id, BranchId = unjoinedBranch.Id, Text = "Bob unjoined branch", CreatedAtUtc = now.AddMinutes(-4) };
        var bobOtherCommunityPost = new Post { Id = Guid.NewGuid(), AuthorId = bob.Id, Section = PostSection.Community, Type = PostType.Post, CommunityId = otherCommunity.Id, Text = "Bob other comm", CreatedAtUtc = now.AddMinutes(-5) };
        var bobDeleted = new Post { Id = Guid.NewGuid(), AuthorId = bob.Id, Section = PostSection.Study, Type = PostType.Post, Text = "Bob deleted", DeletedAtUtc = now, CreatedAtUtc = now.AddMinutes(-6) };
        var bobModerated = new Post { Id = Guid.NewGuid(), AuthorId = bob.Id, Section = PostSection.Study, Type = PostType.Post, Text = "Bob moderated", ModeratedAtUtc = now, CreatedAtUtc = now.AddMinutes(-7) };
        var blockedPost = new Post { Id = Guid.NewGuid(), AuthorId = blockedUser.Id, Section = PostSection.Study, Type = PostType.Post, Text = "Blocked user post", CreatedAtUtc = now.AddMinutes(-8) };
        var strangerPost = new Post { Id = Guid.NewGuid(), AuthorId = stranger.Id, Section = PostSection.Study, Type = PostType.Post, Text = "Stranger post", CreatedAtUtc = now.AddMinutes(-9) };

        db.Posts.AddRange(ownStudy, bobStudy, bobJoinedBranchPost, bobUnjoinedBranchPost, bobOtherCommunityPost, bobDeleted, bobModerated, blockedPost, strangerPost);
        await db.SaveChangesAsync();

        var feed = await postService.GetPersonalizedFeedAsync(alice.Id, 1, 20);
        var returnedIds = feed.Items.Select(p => p.Id).ToList();

        Assert.Equal([ownStudy.Id, bobStudy.Id, bobJoinedBranchPost.Id], returnedIds);

        var feedWithoutOwn = await postService.GetPersonalizedFeedAsync(alice.Id, 1, 20, includeOwn: false);
        Assert.Equal([bobStudy.Id, bobJoinedBranchPost.Id], feedWithoutOwn.Items.Select(p => p.Id));
    }
}
