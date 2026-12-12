using System.Security.Claims;
using graduation_project_backend.DTOs.Auth;
using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Social;
using graduation_project_backend.DTOs.User;
using graduation_project_backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace graduation_project_backend.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public sealed class UsersController : ControllerBase
{
    private readonly ISocialService _socialService;
    private readonly IUserProfileService _userProfileService;
    private readonly IFollowService _followService;
    private readonly IAuthService _authService;

    public UsersController(
        ISocialService socialService,
        IUserProfileService userProfileService,
        IFollowService followService,
        IAuthService authService)
    {
        _socialService = socialService;
        _userProfileService = userProfileService;
        _followService = followService;
        _authService = authService;
    }

    [HttpGet("{userId}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PublicUserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublicUserProfileResponse>> GetPublicProfile(
        string userId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryParseGuid(userId, out var targetUserId))
        {
            return BadRequest(new { message = "Invalid user ID." });
        }

        Guid? currentUserId = ControllerHelpers.TryGetUserId(User, out var uid) ? uid : null;
        var profile = await _userProfileService.GetPublicProfileAsync(targetUserId, currentUserId, cancellationToken);
        if (profile is null)
        {
            return NotFound(new { message = "User not found." });
        }

        return Ok(profile);
    }

    [HttpGet("me/profile")]
    [ProducesResponseType(typeof(MyProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MyProfileResponse>> GetMyProfile(CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var currentUserId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        var profile = await _userProfileService.GetMyProfileAsync(
            currentUserId,
            GetCurrentUserRoles(),
            cancellationToken);

        if (profile is null)
        {
            return NotFound(new { message = "User profile not found." });
        }

        return Ok(profile);
    }

    [HttpPut("me/profile")]
    [ProducesResponseType(typeof(MyProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateMyProfile(
        [FromBody] UpdateMyProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var currentUserId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        var result = await _userProfileService.UpdateMyProfileAsync(
            currentUserId,
            GetCurrentUserRoles(),
            request,
            cancellationToken);

        return MapMutationResult(result, "User profile not found.");
    }

    [HttpGet("me/study-profile")]
    [ProducesResponseType(typeof(StudyProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudyProfileResponse>> GetMyStudyProfile(CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var currentUserId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        var profile = await _userProfileService.GetMyStudyProfileAsync(currentUserId, cancellationToken);
        if (profile is null)
        {
            return NotFound(new { message = "Study profile not found." });
        }

        return Ok(profile);
    }

    [HttpPut("me/study-profile")]
    [ProducesResponseType(typeof(StudyProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateMyStudyProfile(
        [FromBody] UpdateStudyProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var currentUserId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        var result = await _userProfileService.UpdateMyStudyProfileAsync(currentUserId, request, cancellationToken);
        return MapMutationResult(result, "Study profile not found.");
    }

    [HttpGet("me/community-profile")]
    [ProducesResponseType(typeof(CommunityProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CommunityProfileResponse>> GetMyCommunityProfile(CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var currentUserId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        var profile = await _userProfileService.GetMyCommunityProfileAsync(currentUserId, cancellationToken);
        if (profile is null)
        {
            return NotFound(new { message = "Community profile not found." });
        }

        return Ok(profile);
    }

    [HttpPut("me/community-profile")]
    [ProducesResponseType(typeof(CommunityProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateMyCommunityProfile(
        [FromBody] UpdateCommunityProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var currentUserId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        var result = await _userProfileService.UpdateMyCommunityProfileAsync(currentUserId, request, cancellationToken);
        return MapMutationResult(result, "Community profile not found.");
    }

    [HttpGet("blocked")]
    [ProducesResponseType(typeof(IReadOnlyList<BlockedUserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<BlockedUserResponse>>> GetBlockedUsers(
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var currentUserId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        var blockedUsers = await _socialService.GetBlockedUsersAsync(currentUserId, cancellationToken);
        return Ok(blockedUsers);
    }

    [HttpPost("{userId}/block")]
    [ProducesResponseType(typeof(BlockedUserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BlockedUserResponse>> BlockUser(
        string userId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var currentUserId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(userId, out var targetUserId))
        {
            return BadRequest(new { message = "Invalid user ID." });
        }

        var result = await _socialService.BlockUserAsync(currentUserId, targetUserId, cancellationToken);
        return result.Status switch
        {
            BlockUserStatus.Succeeded => StatusCode(StatusCodes.Status201Created, result.Block),
            BlockUserStatus.SelfBlockNotAllowed => BadRequest(new { message = "You cannot block yourself." }),
            BlockUserStatus.TargetUserNotFound => NotFound(new { message = "Target user not found." }),
            BlockUserStatus.AlreadyBlocked => Conflict(new { message = "User is already blocked." }),
            _ => BadRequest(new { message = "Unable to block user." })
        };
    }

    [HttpDelete("{userId}/block")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UnblockUser(
        string userId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var currentUserId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(userId, out var targetUserId))
        {
            return BadRequest(new { message = "Invalid user ID." });
        }

        var status = await _socialService.UnblockUserAsync(currentUserId, targetUserId, cancellationToken);
        return status switch
        {
            UnblockUserStatus.Succeeded => NoContent(),
            UnblockUserStatus.SelfUnblockNotAllowed => BadRequest(new { message = "You cannot unblock yourself." }),
            UnblockUserStatus.BlockNotFound => NotFound(new { message = "Active block for this user was not found." }),
            _ => BadRequest(new { message = "Unable to unblock user." })
        };
    }

    [HttpPost("{userId}/follow")]
    [ProducesResponseType(typeof(FollowUserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(FollowUserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FollowUserResponse>> FollowUser(
        string userId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var currentUserId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(userId, out var targetUserId))
        {
            return BadRequest(new { message = "Invalid user ID." });
        }

        var result = await _followService.FollowUserAsync(currentUserId, targetUserId, cancellationToken);
        return result.Status switch
        {
            FollowActionStatus.Created => StatusCode(StatusCodes.Status201Created, result.Follow),
            FollowActionStatus.AlreadyFollowing => Ok(result.Follow),
            FollowActionStatus.SelfFollowNotAllowed => BadRequest(new { message = "You cannot follow yourself." }),
            FollowActionStatus.TargetUserNotFound => NotFound(new { message = "Target user not found." }),
            _ => BadRequest(new { message = "Unable to follow user." })
        };
    }

    [HttpDelete("{userId}/follow")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UnfollowUser(
        string userId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var currentUserId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(userId, out var targetUserId))
        {
            return BadRequest(new { message = "Invalid user ID." });
        }

        var status = await _followService.UnfollowUserAsync(currentUserId, targetUserId, cancellationToken);
        return status switch
        {
            UnfollowUserStatus.Succeeded => NoContent(),
            UnfollowUserStatus.SelfUnfollowNotAllowed => BadRequest(new { message = "You cannot unfollow yourself." }),
            UnfollowUserStatus.TargetUserNotFound => NotFound(new { message = "Target user not found." }),
            _ => BadRequest(new { message = "Unable to unfollow user." })
        };
    }

    [HttpGet("{userId}/followers")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResponse<FollowUserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponse<FollowUserResponse>>> GetFollowers(
        string userId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryParseGuid(userId, out var targetUserId))
        {
            return BadRequest(new { message = "Invalid user ID." });
        }

        if (page < 1 || pageSize < 1)
        {
            return BadRequest(new { message = "page and pageSize must be at least 1." });
        }

        Guid? currentUserId = ControllerHelpers.TryGetUserId(User, out var uid) ? uid : null;
        var result = await _followService.GetFollowersAsync(
            targetUserId,
            currentUserId,
            page,
            pageSize,
            cancellationToken);

        if (result is null)
        {
            return NotFound(new { message = "User not found." });
        }

        return Ok(result);
    }

    [HttpGet("{userId}/following")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResponse<FollowUserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponse<FollowUserResponse>>> GetFollowing(
        string userId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryParseGuid(userId, out var targetUserId))
        {
            return BadRequest(new { message = "Invalid user ID." });
        }

        if (page < 1 || pageSize < 1)
        {
            return BadRequest(new { message = "page and pageSize must be at least 1." });
        }

        Guid? currentUserId = ControllerHelpers.TryGetUserId(User, out var uid) ? uid : null;
        var result = await _followService.GetFollowingAsync(
            targetUserId,
            currentUserId,
            page,
            pageSize,
            cancellationToken);

        if (result is null)
        {
            return NotFound(new { message = "User not found." });
        }

        return Ok(result);
    }

    [HttpGet("me/following")]
    [ProducesResponseType(typeof(PagedResponse<FollowUserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResponse<FollowUserResponse>>> GetMyFollowing(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var currentUserId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (page < 1 || pageSize < 1)
        {
            return BadRequest(new { message = "page and pageSize must be at least 1." });
        }

        var result = await _followService.GetMyFollowingAsync(currentUserId, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{userId}/follow-status")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(FollowStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FollowStatusResponse>> GetFollowStatus(
        string userId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryParseGuid(userId, out var targetUserId))
        {
            return BadRequest(new { message = "Invalid user ID." });
        }

        Guid? currentUserId = ControllerHelpers.TryGetUserId(User, out var uid) ? uid : null;
        var result = await _followService.GetFollowStatusAsync(targetUserId, currentUserId, cancellationToken);
        if (result is null)
        {
            return NotFound(new { message = "User not found." });
        }

        return Ok(result);
    }

    [HttpPost("{userId}/roles/instructor")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> GrantInstructorRole(
        string userId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryParseGuid(userId, out var targetUserId))
        {
            return BadRequest(new { message = "Invalid user ID." });
        }

        var result = await _authService.GrantInstructorRoleAsync(targetUserId, cancellationToken);
        return MapRoleAssignmentResult(result, "Unable to grant Instructor role.");
    }

    [HttpPost("{userId}/roles/admin")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> GrantAdminRole(
        string userId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryParseGuid(userId, out var targetUserId))
        {
            return BadRequest(new { message = "Invalid user ID." });
        }

        var result = await _authService.GrantAdminRoleAsync(targetUserId, cancellationToken);
        return MapRoleAssignmentResult(result, "Unable to grant Admin role.");
    }

    private ActionResult<UserResponse> MapRoleAssignmentResult(
        RoleAssignmentResult result,
        string fallbackErrorMessage)
    {
        return result.Status switch
        {
            RoleAssignmentStatus.Succeeded => Ok(result.User),
            RoleAssignmentStatus.UserNotFound => NotFound(new { message = "User not found." }),
            RoleAssignmentStatus.AdminCannotBeConvertedToInstructor => Conflict(
                new { message = "Admin users cannot be converted to Instructor." }),
            _ => BadRequest(new { errors = result.Errors ?? [fallbackErrorMessage] })
        };
    }

    private IReadOnlyList<string> GetCurrentUserRoles()
    {
        return User.FindAll(ClaimTypes.Role)
            .Select(claim => claim.Value)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private IActionResult MapMutationResult<T>(
        ProfileMutationResult<T> result,
        string notFoundMessage)
    {
        return result.Status switch
        {
            ProfileMutationStatus.Succeeded => Ok(result.Data),
            ProfileMutationStatus.NotFound => NotFound(new { message = result.ErrorMessage ?? notFoundMessage }),
            ProfileMutationStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = result.ErrorMessage ?? "You are not allowed to perform this profile update." }),
            _ => BadRequest(new { message = result.ErrorMessage ?? "Invalid profile update request." })
        };
    }
}
