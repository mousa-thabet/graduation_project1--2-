using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Social;
using graduation_project_backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace graduation_project_backend.Controllers;

[ApiController]
[Route("api/comments")]
public sealed class CommentsController : ControllerBase
{
    private readonly IPostService _postService;
    private readonly ISocialService _socialService;

    public CommentsController(IPostService postService, ISocialService socialService)
    {
        _postService = postService;
        _socialService = socialService;
    }

    [HttpPut("{commentId}")]
    [Authorize]
    [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<CommentResponse>> UpdateComment(
        string commentId,
        UpdateCommentRequest request,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(commentId, out var parsedCommentId))
        {
            return BadRequest(new { message = "Invalid comment ID." });
        }

        var result = await _postService.UpdateCommentAsync(userId, parsedCommentId, request, cancellationToken);
        return result.Status switch
        {
            CommentMutationStatus.Succeeded => Ok(result.Comment),
            CommentMutationStatus.NotFound => NotFound(new { message = result.ErrorMessage ?? "Comment not found." }),
            CommentMutationStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = result.ErrorMessage ?? "You can only edit your own comments." }),
            CommentMutationStatus.ContentRejected => BadRequest(new
            {
                code = "contentRejected",
                message = result.ErrorMessage ?? "This comment was rejected because it contains offensive or inappropriate content."
            }),
            CommentMutationStatus.ModerationUnavailable => StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new
                {
                    code = "moderationUnavailable",
                    message = result.ErrorMessage ?? "Unable to verify your comment right now. Please try again later."
                }),
            _ => BadRequest(new { message = result.ErrorMessage ?? "Unable to update comment." })
        };
    }

    [HttpDelete("{commentId}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteComment(
        string commentId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(commentId, out var parsedCommentId))
        {
            return BadRequest(new { message = "Invalid comment ID." });
        }

        var status = await _postService.DeleteCommentAsync(userId, parsedCommentId, cancellationToken);
        return status switch
        {
            ContentDeleteStatus.Succeeded => NoContent(),
            ContentDeleteStatus.NotFound => NotFound(new { message = "Comment not found." }),
            ContentDeleteStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "You can only delete your own comments." }),
            _ => BadRequest(new { message = "Unable to delete comment." })
        };
    }

    [HttpPost("{commentId}/like")]
    [Authorize]
    [ProducesResponseType(typeof(CommentLikeToggleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CommentLikeToggleResponse>> ToggleCommentLike(
        string commentId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(commentId, out var parsedCommentId))
        {
            return BadRequest(new { message = "Invalid comment ID." });
        }

        var result = await _socialService.ToggleCommentLikeAsync(userId, parsedCommentId, cancellationToken);
        return result is null
            ? NotFound(new { message = "Comment not found." })
            : Ok(result);
    }
}
