using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Social;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace graduation_project_backend.Controllers;

[ApiController]
[Route("api/posts")]
public sealed class PostsController : ControllerBase
{
    private readonly IPostService _postService;
    private readonly ISocialService _socialService;
    private readonly IPollService _pollService;

    public PostsController(
        IPostService postService,
        ISocialService socialService,
        IPollService pollService)
    {
        _postService = postService;
        _socialService = socialService;
        _pollService = pollService;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResponse<PostResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<PostResponse>>> GetPosts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? section = null,
        [FromQuery] string? type = null,
        [FromQuery] string? communityId = null,
        [FromQuery] string? branchId = null,
        [FromQuery] string? authorId = null,
        [FromQuery] string? tag = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize < 1)
        {
            return BadRequest(new { message = "Page and pageSize must be greater than zero." });
        }

        if (!TryParseOptionalEnum(section, out PostSection? parsedSection))
        {
            return BadRequest(new { message = "Invalid post section." });
        }

        if (!TryParseOptionalEnum(type, out PostType? parsedType))
        {
            return BadRequest(new { message = "Invalid post type." });
        }

        if (!TryParseOptionalGuid(communityId, out var parsedCommunityId))
        {
            return BadRequest(new { message = "Invalid community ID." });
        }

        if (!TryParseOptionalGuid(branchId, out var parsedBranchId))
        {
            return BadRequest(new { message = "Invalid branch ID." });
        }

        if (!TryParseOptionalGuid(authorId, out var parsedAuthorId))
        {
            return BadRequest(new { message = "Invalid author ID." });
        }

        Guid? currentUserId = ControllerHelpers.TryGetUserId(User, out var userId) ? userId : null;
        var result = await _postService.GetPostsAsync(
            page,
            pageSize,
            parsedSection,
            parsedType,
            parsedCommunityId,
            parsedBranchId,
            parsedAuthorId,
            tag,
            search,
            currentUserId,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{postId}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PostResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostResponse>> GetPostById(
        string postId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryParseGuid(postId, out var parsedPostId))
        {
            return BadRequest(new { message = "Invalid post ID." });
        }

        Guid? currentUserId = ControllerHelpers.TryGetUserId(User, out var userId) ? userId : null;
        var post = await _postService.GetPostByIdAsync(parsedPostId, currentUserId, cancellationToken);
        return post is null
            ? NotFound(new { message = "Post not found." })
            : Ok(post);
    }

    [HttpGet("/api/communities/{communityId}/posts")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResponse<PostResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponse<PostResponse>>> GetCommunityPosts(
        string communityId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? branchId = null,
        [FromQuery] string? type = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryParseGuid(communityId, out var parsedCommunityId))
        {
            return BadRequest(new { message = "Invalid community ID." });
        }

        if (page < 1 || pageSize < 1)
        {
            return BadRequest(new { message = "Page and pageSize must be greater than zero." });
        }

        if (!TryParseOptionalGuid(branchId, out var parsedBranchId))
        {
            return BadRequest(new { message = "Invalid branch ID." });
        }

        if (!TryParseOptionalEnum(type, out PostType? parsedType))
        {
            return BadRequest(new { message = "Invalid post type." });
        }

        Guid? currentUserId = ControllerHelpers.TryGetUserId(User, out var userId) ? userId : null;
        var result = await _postService.GetCommunityPostsAsync(
            parsedCommunityId,
            page,
            pageSize,
            parsedBranchId,
            parsedType,
            search,
            currentUserId,
            cancellationToken);

        return result is null
            ? NotFound(new { message = parsedBranchId.HasValue ? "Branch not found." : "Community not found." })
            : Ok(result);
    }

    [HttpGet("/api/communities/{communityId}/branches/{branchId}/posts")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResponse<PostResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponse<PostResponse>>> GetBranchPosts(
        string communityId,
        string branchId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? type = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryParseGuid(communityId, out var parsedCommunityId))
        {
            return BadRequest(new { message = "Invalid community ID." });
        }

        if (!ControllerHelpers.TryParseGuid(branchId, out var parsedBranchId))
        {
            return BadRequest(new { message = "Invalid branch ID." });
        }

        if (page < 1 || pageSize < 1)
        {
            return BadRequest(new { message = "Page and pageSize must be greater than zero." });
        }

        if (!TryParseOptionalEnum(type, out PostType? parsedType))
        {
            return BadRequest(new { message = "Invalid post type." });
        }

        Guid? currentUserId = ControllerHelpers.TryGetUserId(User, out var userId) ? userId : null;
        var result = await _postService.GetCommunityPostsAsync(
            parsedCommunityId,
            page,
            pageSize,
            parsedBranchId,
            parsedType,
            search,
            currentUserId,
            cancellationToken);

        return result is null
            ? NotFound(new { message = "Branch not found." })
            : Ok(result);
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(PostResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostResponse>> CreatePost(
        CreatePostRequest request,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        var result = await _postService.CreatePostAsync(userId, request, cancellationToken);
        return result.Status switch
        {
            PostMutationStatus.Succeeded => StatusCode(StatusCodes.Status201Created, result.Post),
            PostMutationStatus.CommunityNotFound => NotFound(new { message = result.ErrorMessage ?? "Community not found." }),
            PostMutationStatus.BranchNotFound => NotFound(new { message = result.ErrorMessage ?? "Branch not found." }),
            PostMutationStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = result.ErrorMessage ?? "You do not have permission to attach one or more media files." }),
            _ => BadRequest(new { message = result.ErrorMessage ?? "Unable to create post." })
        };
    }

    [HttpPut("{postId}")]
    [Authorize]
    [ProducesResponseType(typeof(PostResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostResponse>> UpdatePost(
        string postId,
        UpdatePostRequest request,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(postId, out var parsedPostId))
        {
            return BadRequest(new { message = "Invalid post ID." });
        }

        var result = await _postService.UpdatePostAsync(userId, parsedPostId, request, cancellationToken);
        return result.Status switch
        {
            PostMutationStatus.Succeeded => Ok(result.Post),
            PostMutationStatus.NotFound => NotFound(new { message = result.ErrorMessage ?? "Post not found." }),
            PostMutationStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = result.ErrorMessage ?? "You do not have permission to edit this post." }),
            _ => BadRequest(new { message = result.ErrorMessage ?? "Unable to update post." })
        };
    }

    [HttpDelete("{postId}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePost(
        string postId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(postId, out var parsedPostId))
        {
            return BadRequest(new { message = "Invalid post ID." });
        }

        var status = await _postService.DeletePostAsync(userId, parsedPostId, cancellationToken);
        return status switch
        {
            ContentDeleteStatus.Succeeded => NoContent(),
            ContentDeleteStatus.NotFound => NotFound(new { message = "Post not found." }),
            ContentDeleteStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "You can only delete your own posts." }),
            _ => BadRequest(new { message = "Unable to delete post." })
        };
    }

    [HttpGet("{postId}/comments")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResponse<CommentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponse<CommentResponse>>> GetComments(
        string postId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? parentCommentId = null,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryParseGuid(postId, out var parsedPostId))
        {
            return BadRequest(new { message = "Invalid post ID." });
        }

        if (page < 1 || pageSize < 1)
        {
            return BadRequest(new { message = "Page and pageSize must be greater than zero." });
        }

        if (!TryParseOptionalGuid(parentCommentId, out var parsedParentCommentId))
        {
            return BadRequest(new { message = "Invalid parent comment ID." });
        }

        var result = await _postService.GetCommentsAsync(
            parsedPostId,
            page,
            pageSize,
            parsedParentCommentId,
            cancellationToken);

        return result is null
            ? NotFound(new { message = "Post not found." })
            : Ok(result);
    }

    [HttpPost("{postId}/comments")]
    [Authorize]
    [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<CommentResponse>> AddComment(
        string postId,
        CreateCommentRequest request,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(postId, out var parsedPostId))
        {
            return BadRequest(new { message = "Invalid post ID." });
        }

        var result = await _postService.AddCommentAsync(userId, parsedPostId, request, cancellationToken);
        return result.Status switch
        {
            CommentMutationStatus.Succeeded => StatusCode(StatusCodes.Status201Created, result.Comment),
            CommentMutationStatus.NotFound => NotFound(new { message = result.ErrorMessage ?? "Post not found." }),
            CommentMutationStatus.ParentCommentNotFound => NotFound(new { message = result.ErrorMessage ?? "Parent comment not found." }),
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
            _ => BadRequest(new { message = result.ErrorMessage ?? "Unable to create comment." })
        };
    }

    [HttpGet("saved")]
    [Authorize]
    [ProducesResponseType(typeof(PagedResponse<SavedPostResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResponse<SavedPostResponse>>> GetSavedPosts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (page < 1 || pageSize < 1)
        {
            return BadRequest(new { message = "Page and pageSize must be greater than zero." });
        }

        var result = await _socialService.GetSavedPostsAsync(userId, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{postId}/like")]
    [Authorize]
    [ProducesResponseType(typeof(PostLikeToggleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostLikeToggleResponse>> TogglePostLike(
        string postId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(postId, out var parsedPostId))
        {
            return BadRequest(new { message = "Invalid post ID." });
        }

        var result = await _socialService.TogglePostLikeAsync(userId, parsedPostId, cancellationToken);
        return result is null
            ? NotFound(new { message = "Post not found." })
            : Ok(result);
    }

    [HttpGet("{postId}/likes")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PostLikesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostLikesResponse>> GetPostLikes(
        string postId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryParseGuid(postId, out var parsedPostId))
        {
            return BadRequest(new { message = "Invalid post ID." });
        }

        var result = await _socialService.GetPostLikesAsync(parsedPostId, cancellationToken);
        return result is null
            ? NotFound(new { message = "Post not found." })
            : Ok(result);
    }

    [HttpPost("{postId}/save")]
    [Authorize]
    [ProducesResponseType(typeof(PostSaveToggleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostSaveToggleResponse>> TogglePostSave(
        string postId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(postId, out var parsedPostId))
        {
            return BadRequest(new { message = "Invalid post ID." });
        }

        var result = await _socialService.TogglePostSaveAsync(userId, parsedPostId, cancellationToken);
        return result is null
            ? NotFound(new { message = "Post not found." })
            : Ok(result);
    }

    [HttpGet("{postId}/poll")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PollResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PollResponse>> GetPostPoll(
        string postId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryParseGuid(postId, out var parsedPostId))
        {
            return BadRequest(new { message = "Invalid post ID." });
        }

        Guid? currentUserId = ControllerHelpers.TryGetUserId(User, out var userId) ? userId : null;
        var poll = await _pollService.GetPollByPostIdAsync(parsedPostId, currentUserId, cancellationToken);

        return poll is null
            ? NotFound(new { message = "Poll not found for this post." })
            : Ok(poll);
    }

    private static bool TryParseOptionalGuid(string? value, out Guid? parsed)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            parsed = null;
            return true;
        }

        if (!ControllerHelpers.TryParseGuid(value, out var id))
        {
            parsed = null;
            return false;
        }

        parsed = id;
        return true;
    }

    private static bool TryParseOptionalEnum<TEnum>(string? value, out TEnum? parsed)
        where TEnum : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            parsed = null;
            return true;
        }

        if (int.TryParse(value, out _) ||
            !Enum.TryParse<TEnum>(value.Trim(), ignoreCase: true, out var result) ||
            !Enum.IsDefined(result))
        {
            parsed = null;
            return false;
        }

        parsed = result;
        return true;
    }
}
