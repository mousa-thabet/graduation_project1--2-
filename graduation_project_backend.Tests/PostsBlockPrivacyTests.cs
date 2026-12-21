using graduation_project_backend.Models.Content;
using graduation_project_backend.Services;
using graduation_project_backend.Tests.Helpers;

namespace graduation_project_backend.Tests;

public sealed class PostsBlockPrivacyTests
{
    [Fact]
    public async Task PostReads_HideMutuallyBlockedAuthors_KeepOwnPosts_AndPreserveGuestAccess()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;

        var alice = TestDbFactory.CreateUser("alice");
        var bob = TestDbFactory.CreateUser("bob");
        var carol = TestDbFactory.CreateUser("carol");
        db.Users.AddRange(alice, bob, carol);

        var community = TestDbFactory.CreateCommunity("Engineering");
        var branch = TestDbFactory.CreateBranch(community.Id, "Backend");
        db.Communities.Add(community);
        db.Branches.Add(branch);

        var now = DateTime.UtcNow;
        var aliceStudy = new Post { Id = Guid.NewGuid(), AuthorId = alice.Id, Section = PostSection.Study, Type = PostType.Post, Text = "Alice study", CreatedAtUtc = now.AddMinutes(-1) };
        var bobStudy = new Post { Id = Guid.NewGuid(), AuthorId = bob.Id, Section = PostSection.Study, Type = PostType.Post, Text = "Bob study", CreatedAtUtc = now.AddMinutes(-2) };
        var carolStudy = new Post { Id = Guid.NewGuid(), AuthorId = carol.Id, Section = PostSection.Study, Type = PostType.Post, Text = "Carol study", CreatedAtUtc = now.AddMinutes(-3) };
        var aliceBranchPost = new Post { Id = Guid.NewGuid(), AuthorId = alice.Id, Section = PostSection.Community, Type = PostType.Post, CommunityId = community.Id, BranchId = branch.Id, Text = "Alice branch", CreatedAtUtc = now.AddMinutes(-4) };
        var bobBranchPost = new Post { Id = Guid.NewGuid(), AuthorId = bob.Id, Section = PostSection.Community, Type = PostType.Post, CommunityId = community.Id, BranchId = branch.Id, Text = "Bob branch", CreatedAtUtc = now.AddMinutes(-5) };
        db.Posts.AddRange(aliceStudy, bobStudy, carolStudy, aliceBranchPost, bobBranchPost);
        await db.SaveChangesAsync();

        var socialService = new SocialService(db);
        var postService = new PostService(db, new FakeContentModerationService());

        await socialService.BlockUserAsync(alice.Id, bob.Id);

        // Alice (blocker): sees own + Carol's posts, NOT Bob's
        var aliceFeed = await postService.GetPostsAsync(1, 20, currentUserId: alice.Id);
        Assert.Equal([aliceStudy.Id, carolStudy.Id, aliceBranchPost.Id], aliceFeed.Items.Select(p => p.Id));
        Assert.NotNull(await postService.GetPostByIdAsync(aliceStudy.Id, alice.Id));
        Assert.Null(await postService.GetPostByIdAsync(bobStudy.Id, alice.Id));

        var aliceCommunityPosts = await postService.GetCommunityPostsAsync(community.Id, 1, 20, currentUserId: alice.Id);
        Assert.NotNull(aliceCommunityPosts);
        Assert.Equal([aliceBranchPost.Id], aliceCommunityPosts!.Items.Select(p => p.Id));

        var aliceBranchPosts = await postService.GetCommunityPostsAsync(community.Id, 1, 20, branch.Id, currentUserId: alice.Id);
        Assert.NotNull(aliceBranchPosts);
        Assert.Equal([aliceBranchPost.Id], aliceBranchPosts!.Items.Select(p => p.Id));

        // Bob (blocked): sees own + Carol's posts, NOT Alice's
        var bobFeed = await postService.GetPostsAsync(1, 20, currentUserId: bob.Id);
        Assert.Equal([bobStudy.Id, carolStudy.Id, bobBranchPost.Id], bobFeed.Items.Select(p => p.Id));
        Assert.Null(await postService.GetPostByIdAsync(aliceStudy.Id, bob.Id));
        Assert.NotNull(await postService.GetPostByIdAsync(bobStudy.Id, bob.Id));

        // Guest (anonymous): still sees all public visible posts
        var guestFeed = await postService.GetPostsAsync(1, 20, currentUserId: null);
        Assert.Equal(5, guestFeed.TotalCount);
        Assert.NotNull(await postService.GetPostByIdAsync(bobStudy.Id, null));
    }
}
