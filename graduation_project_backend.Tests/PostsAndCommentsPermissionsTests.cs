using graduation_project_backend.DTOs.Content;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Services;
using graduation_project_backend.Services.Interfaces;
using graduation_project_backend.Tests.Helpers;

namespace graduation_project_backend.Tests;

public sealed class PostsAndCommentsPermissionsTests
{
    [Fact]
    public async Task PostAndCommentEditDelete_EnforcesOwnershipAndModerationRules()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var author = TestDbFactory.CreateUser("author");
        var other = TestDbFactory.CreateUser("other");
        db.Users.AddRange(author, other);
        await db.SaveChangesAsync();

        var postService = new PostService(db, new FakeContentModerationService());

        var createdPost = await postService.CreatePostAsync(author.Id, new CreatePostRequest
        {
            Section = "Study",
            Type = "Post",
            Text = "Initial study post"
        });
        Assert.Equal(PostMutationStatus.Succeeded, createdPost.Status);
        var postId = createdPost.Post!.Id;

        // Non-owner cannot edit or delete post
        var nonOwnerEditPost = await postService.UpdatePostAsync(other.Id, postId, new UpdatePostRequest
        {
            Text = "Tampered text"
        });
        Assert.Equal(PostMutationStatus.Forbidden, nonOwnerEditPost.Status);
        Assert.Equal(ContentDeleteStatus.Forbidden, await postService.DeletePostAsync(other.Id, postId));

        // Owner can edit post
        var ownerEditPost = await postService.UpdatePostAsync(author.Id, postId, new UpdatePostRequest
        {
            Text = "Updated study post"
        });
        Assert.Equal(PostMutationStatus.Succeeded, ownerEditPost.Status);
        Assert.Equal("Updated study post", ownerEditPost.Post!.Text);

        // Add comment by other user
        var createdComment = await postService.AddCommentAsync(other.Id, postId, new CreateCommentRequest
        {
            Text = "Other's comment"
        });
        Assert.Equal(CommentMutationStatus.Succeeded, createdComment.Status);
        var commentId = createdComment.Comment!.Id;

        // Post author cannot edit/delete someone else's comment
        var unauthorizedCommentEdit = await postService.UpdateCommentAsync(author.Id, commentId, new UpdateCommentRequest
        {
            Text = "Edited by post author"
        });
        Assert.Equal(CommentMutationStatus.Forbidden, unauthorizedCommentEdit.Status);
        Assert.Equal(ContentDeleteStatus.Forbidden, await postService.DeleteCommentAsync(author.Id, commentId));

        // Comment author can edit and delete own comment
        var validCommentEdit = await postService.UpdateCommentAsync(other.Id, commentId, new UpdateCommentRequest
        {
            Text = "Updated comment"
        });
        Assert.Equal(CommentMutationStatus.Succeeded, validCommentEdit.Status);
        Assert.Equal(ContentDeleteStatus.Succeeded, await postService.DeleteCommentAsync(other.Id, commentId));
        Assert.Equal(ContentDeleteStatus.NotFound, await postService.DeleteCommentAsync(other.Id, commentId));

        // Moderated post cannot be edited
        var dbPost = await db.Posts.FindAsync(postId);
        dbPost!.ModeratedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var moderatedEdit = await postService.UpdatePostAsync(author.Id, postId, new UpdatePostRequest
        {
            Text = "After moderation"
        });
        Assert.Equal(PostMutationStatus.Forbidden, moderatedEdit.Status);
    }
}
