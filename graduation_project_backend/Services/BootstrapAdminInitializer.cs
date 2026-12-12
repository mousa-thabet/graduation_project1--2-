using graduation_project_backend.Models.User;
using Microsoft.AspNetCore.Identity;

namespace graduation_project_backend.Services;

public enum BootstrapAdminStatus
{
    SkippedNoUserIdConfigured,
    SkippedInvalidUserId,
    AdminAlreadyExists,
    TargetUserNotFoundOrInactive,
    Succeeded,
    Failed
}

public static class BootstrapAdminInitializer
{
    public static async Task<BootstrapAdminStatus> InitializeAsync(
        RoleManager<IdentityRole<Guid>> roleManager,
        UserManager<ApplicationUser> userManager,
        string? configuredUserId,
        ILogger? logger = null)
    {
        if (await roleManager.RoleExistsAsync(IdentityRoleInitializer.AdminRole))
        {
            var existingAdmins = await userManager.GetUsersInRoleAsync(IdentityRoleInitializer.AdminRole);
            if (existingAdmins.Count > 0)
            {
                logger?.LogInformation("Bootstrap admin check: an Admin user already exists; skipping.");
                return BootstrapAdminStatus.AdminAlreadyExists;
            }
        }

        if (string.IsNullOrWhiteSpace(configuredUserId))
        {
            logger?.LogDebug("Bootstrap admin check: no BootstrapAdminUserId environment variable configured.");
            return BootstrapAdminStatus.SkippedNoUserIdConfigured;
        }

        if (!Guid.TryParse(configuredUserId.Trim(), out var targetUserId) || targetUserId == Guid.Empty)
        {
            logger?.LogWarning("Bootstrap admin skipped: configured user ID is not a valid non-empty GUID.");
            return BootstrapAdminStatus.SkippedInvalidUserId;
        }

        var user = await userManager.FindByIdAsync(targetUserId.ToString());
        if (user is null || !user.IsActive || user.IsDeleted)
        {
            logger?.LogWarning(
                "Bootstrap admin skipped: target user '{UserId}' was not found, is inactive, or is deleted.",
                targetUserId);
            return BootstrapAdminStatus.TargetUserNotFoundOrInactive;
        }

        if (!await roleManager.RoleExistsAsync(IdentityRoleInitializer.AdminRole))
        {
            var createRoleResult = await roleManager.CreateAsync(
                new IdentityRole<Guid>(IdentityRoleInitializer.AdminRole));
            if (!createRoleResult.Succeeded)
            {
                var errors = string.Join(", ", createRoleResult.Errors.Select(error => error.Description));
                logger?.LogError("Bootstrap admin failed while creating Admin role: {Errors}", errors);
                return BootstrapAdminStatus.Failed;
            }
        }

        if (!await userManager.IsInRoleAsync(user, IdentityRoleInitializer.AdminRole))
        {
            var addRoleResult = await userManager.AddToRoleAsync(user, IdentityRoleInitializer.AdminRole);
            if (!addRoleResult.Succeeded)
            {
                var errors = string.Join(", ", addRoleResult.Errors.Select(error => error.Description));
                logger?.LogError(
                    "Bootstrap admin failed for user '{UserId}': {Errors}",
                    targetUserId,
                    errors);
                return BootstrapAdminStatus.Failed;
            }
        }

        logger?.LogInformation("Bootstrap admin granted Admin role to user '{UserId}'.", targetUserId);
        return BootstrapAdminStatus.Succeeded;
    }
}
