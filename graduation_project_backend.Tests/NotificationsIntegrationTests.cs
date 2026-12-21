using graduation_project_backend.DTOs.Content;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Models.Notification;
using graduation_project_backend.Services;
using graduation_project_backend.Services.Interfaces;
using graduation_project_backend.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Tests;

public sealed class NotificationsIntegrationTests
{
    [Fact]
    public async Task Interactions_CreateDeduplicatedNotifications_AndRespectBlocksAndPrivacy()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var author = TestDbFactory.CreateUser("author");
        var actor = TestDbFactory.CreateUser("actor");
        var blockedActor = TestDbFactory.CreateUser("blocked_actor");
        db.Users.AddRange(author, actor, blockedActor);

        var post = new Post
        {
            Id = Guid.NewGuid(),
            AuthorId = author.Id,
            Section = PostSection.Study,
            Type = PostType.Post,
            Text = "Helpful study notes",
            CreatedAtUtc = DateTime.UtcNow
        };
        var poll = new Poll
        {
            Id = Guid.NewGuid(),
            PostId = post.Id,
            Options =
            [
                new PollOption { Id = Guid.NewGuid(), Text = "Yes", SortOrder = 1 }
            ]
        };
        db.Posts.Add(post);
        db.Polls.Add(poll);
        await db.SaveChangesAsync();

        var socialService = new SocialService(db);
        var postService = new PostService(db, new FakeContentModerationService());
        var pollService = new PollService(db);
        var notificationService = new NotificationService(db);

        // Self-like does not create a notification
        await socialService.TogglePostLikeAsync(author.Id, post.Id);
        Assert.Equal(0, await notificationService.GetUnreadCountAsync(author.Id));

        // Actor likes post -> 1 PostLike notification; unlike + re-like -> still 1 notification
        await socialService.TogglePostLikeAsync(actor.Id, post.Id);
        await socialService.TogglePostLikeAsync(actor.Id, post.Id);
        await socialService.TogglePostLikeAsync(actor.Id, post.Id);
        Assert.Equal(1, await db.Notifications.CountAsync(n => n.RecipientId == author.Id && n.Type == NotificationType.PostLike));

        // Actor comments on post -> PostComment; Author replies -> CommentReply to Actor
        var comment = await postService.AddCommentAsync(actor.Id, post.Id, new CreateCommentRequest { Text = "Nice post" });
        Assert.Equal(CommentMutationStatus.Succeeded, comment.Status);

        var reply = await postService.AddCommentAsync(author.Id, post.Id, new CreateCommentRequest
        {
            ParentCommentId = comment.Comment!.Id,
            Text = "Thanks!"
        });
        Assert.Equal(CommentMutationStatus.Succeeded, reply.Status);

        // Actor likes Author's reply -> CommentLike
        await socialService.ToggleCommentLikeAsync(actor.Id, reply.Comment!.Id);

        // Actor votes on poll -> PollVote; retract vote -> no new notification
        var vote = await pollService.VoteAsync(actor.Id, poll.Id, poll.Options.First().Id);
        Assert.Equal(PollVoteStatus.Succeeded, vote.Status);
        await pollService.RetractVoteAsync(actor.Id, poll.Id);

        // Blocked actor interactions do not create notifications
        await socialService.BlockUserAsync(author.Id, blockedActor.Id);
        await socialService.TogglePostLikeAsync(blockedActor.Id, post.Id);

        // Author has: PostLike, PostComment, CommentLike, PollVote = 4 unread
        Assert.Equal(4, await notificationService.GetUnreadCountAsync(author.Id));
        // Actor has: CommentReply = 1 unread
        Assert.Equal(1, await notificationService.GetUnreadCountAsync(actor.Id));

        // Actor cannot read or mark Author's notification as read
        var authorPage = await notificationService.GetMyNotificationsAsync(author.Id, 1, 20);
        var authorNotifId = authorPage.Items[0].Id;
        Assert.Null(await notificationService.GetByIdAsync(actor.Id, authorNotifId));
        Assert.Null(await notificationService.MarkAsReadAsync(actor.Id, authorNotifId));

        // Author marks single notification as read (idempotent)
        var readResult = await notificationService.MarkAsReadAsync(author.Id, authorNotifId);
        Assert.NotNull(readResult);
        Assert.True(readResult!.IsRead);
        Assert.Equal(3, await notificationService.GetUnreadCountAsync(author.Id));

        // Soft-deleting actor hides Actor details while keeping notification visible
        var trackedActor = await db.Users.FindAsync(actor.Id);
        trackedActor!.IsDeleted = true;
        trackedActor.IsActive = false;
        await db.SaveChangesAsync();

        var afterActorDelete = await notificationService.GetMyNotificationsAsync(author.Id, 1, 20);
        Assert.Equal(4, afterActorDelete.TotalCount);
        Assert.All(afterActorDelete.Items, item => Assert.Null(item.Actor));

        // MarkAllAsReadAsync marks remaining visible unread notifications via ExecuteUpdateAsync
        var markAll = await notificationService.MarkAllAsReadAsync(author.Id);
        Assert.Equal(3, markAll.MarkedCount);
        Assert.Equal(0, await notificationService.GetUnreadCountAsync(author.Id));

        // Soft-deleting post hides post-linked notifications
        await postService.DeletePostAsync(author.Id, post.Id);
        Assert.Equal(0, await notificationService.GetUnreadCountAsync(author.Id));
        Assert.Empty((await notificationService.GetMyNotificationsAsync(author.Id, 1, 20)).Items);
    }
}
