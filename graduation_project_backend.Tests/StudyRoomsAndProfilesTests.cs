using graduation_project_backend.DTOs.Study;
using graduation_project_backend.DTOs.User;
using graduation_project_backend.Models.Media;
using graduation_project_backend.Services;
using graduation_project_backend.Services.Interfaces;
using graduation_project_backend.Tests.Helpers;

namespace graduation_project_backend.Tests;

public sealed class StudyRoomsAndProfilesTests
{
    [Fact]
    public async Task StudyRooms_EnforceMembershipRoomLifecycleAndBlocks()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var host = TestDbFactory.CreateUser("host");
        var guest = TestDbFactory.CreateUser("guest");
        var blocked = TestDbFactory.CreateUser("blocked");
        db.Users.AddRange(host, guest, blocked);
        await db.SaveChangesAsync();

        var roomService = new StudyRoomService(db);
        var socialService = new SocialService(db);
        await socialService.BlockUserAsync(host.Id, blocked.Id);

        // Invalid focus/break plan rejected
        var invalidPlan = await roomService.CreateRoomAsync(host.Id, new CreateStudyRoomRequest
        {
            Title = "Invalid",
            FocusMinutes = 40,
            BreakMinutes = 10
        });
        Assert.Equal(StudyRoomCreateStatus.InvalidInput, invalidPlan.Status);

        // Host creates live room
        var created = await roomService.CreateRoomAsync(host.Id, new CreateStudyRoomRequest
        {
            Title = "Focus Sprint",
            FocusMinutes = 25,
            BreakMinutes = 5
        });
        Assert.Equal(StudyRoomCreateStatus.Succeeded, created.Status);
        var roomId = created.Room!.Id;
        Assert.True(created.Room.IsParticipant);
        Assert.Equal("Host", created.Room.MyRole);

        // Blocked user cannot see, join, or message room
        Assert.Null(await roomService.GetRoomByIdAsync(blocked.Id, roomId));
        Assert.Equal(StudyRoomJoinStatus.RoomNotFound, (await roomService.JoinRoomAsync(blocked.Id, roomId, null)).Status);

        // Non-member guest cannot read or send messages before joining
        Assert.Equal(StudyRoomMessagesAccessStatus.Forbidden, (await roomService.GetMessagesAsync(guest.Id, roomId, 1, 20)).Status);
        Assert.Equal(StudyRoomMessageCreateStatus.Forbidden, (await roomService.SendMessageAsync(guest.Id, roomId, new CreateStudyRoomMessageRequest { Text = "Hi" })).Status);

        // Guest joins -> can send & read messages
        var join = await roomService.JoinRoomAsync(guest.Id, roomId, new JoinStudyRoomRequest());
        Assert.Equal(StudyRoomJoinStatus.Succeeded, join.Status);
        Assert.Equal("Viewer", join.Participant!.Role);

        var msg = await roomService.SendMessageAsync(guest.Id, roomId, new CreateStudyRoomMessageRequest { Text = "Hello room" });
        Assert.Equal(StudyRoomMessageCreateStatus.Succeeded, msg.Status);

        var messages = await roomService.GetMessagesAsync(guest.Id, roomId, 1, 20);
        Assert.Equal(StudyRoomMessagesAccessStatus.Succeeded, messages.Status);
        Assert.Single(messages.Messages!.Items);

        // Guest leaves -> cannot send messages anymore
        Assert.Equal(StudyRoomLeaveStatus.Succeeded, await roomService.LeaveRoomAsync(guest.Id, roomId));
        Assert.Equal(StudyRoomMessageCreateStatus.Forbidden, (await roomService.SendMessageAsync(guest.Id, roomId, new CreateStudyRoomMessageRequest { Text = "After leave" })).Status);

        // Non-host cannot end room
        Assert.Equal(StudyRoomEndStatus.Forbidden, (await roomService.EndRoomAsync(guest.Id, roomId)).Status);

        // Host ends room -> closes active participants and blocks new joins/messages
        var ended = await roomService.EndRoomAsync(host.Id, roomId);
        Assert.Equal(StudyRoomEndStatus.Succeeded, ended.Status);
        Assert.Equal("Ended", ended.Room!.Status);
        Assert.Equal(0, ended.Room.ActiveParticipantCount);

        Assert.Equal(StudyRoomJoinStatus.RoomEnded, (await roomService.JoinRoomAsync(guest.Id, roomId, null)).Status);
        Assert.Equal(StudyRoomMessageCreateStatus.RoomEnded, (await roomService.SendMessageAsync(host.Id, roomId, new CreateStudyRoomMessageRequest { Text = "After end" })).Status);
    }

    [Fact]
    public async Task UserProfiles_HideEmailRespectBlockAndValidateMediaOwnershipAndPurpose()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var user = TestDbFactory.CreateUser("user1");
        var other = TestDbFactory.CreateUser("user2");
        db.Users.AddRange(user, other);

        var userAvatar = new MediaFile
        {
            Id = Guid.NewGuid(),
            OwnerUserId = user.Id,
            Purpose = MediaPurpose.Avatar,
            Visibility = MediaVisibility.Private,
            StorageKey = "avatar-key.png",
            OriginalFileName = "avatar.png",
            ContentType = "image/png",
            SizeBytes = 100,
            CreatedAtUtc = DateTime.UtcNow
        };
        var userGeneralFile = new MediaFile
        {
            Id = Guid.NewGuid(),
            OwnerUserId = user.Id,
            Purpose = MediaPurpose.General,
            Visibility = MediaVisibility.Private,
            StorageKey = "general-key.png",
            OriginalFileName = "general.png",
            ContentType = "image/png",
            SizeBytes = 100,
            CreatedAtUtc = DateTime.UtcNow
        };
        var otherAvatar = new MediaFile
        {
            Id = Guid.NewGuid(),
            OwnerUserId = other.Id,
            Purpose = MediaPurpose.Avatar,
            Visibility = MediaVisibility.Private,
            StorageKey = "other-key.png",
            OriginalFileName = "other.png",
            ContentType = "image/png",
            SizeBytes = 100,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.MediaFiles.AddRange(userAvatar, userGeneralFile, otherAvatar);
        await db.SaveChangesAsync();

        var profileService = new UserProfileService(db);
        var socialService = new SocialService(db);

        // Public profile omits Email
        Assert.Null(typeof(PublicUserProfileResponse).GetProperty("Email"));
        var publicProfile = await profileService.GetPublicProfileAsync(user.Id, other.Id);
        Assert.NotNull(publicProfile);

        // Cannot use another user's media
        var otherMediaResult = await profileService.UpdateMyProfileAsync(user.Id, ["Student"], new UpdateMyProfileRequest
        {
            DisplayName = "User One",
            AvatarMediaId = otherAvatar.Id
        });
        Assert.Equal(ProfileMutationStatus.Forbidden, otherMediaResult.Status);

        // Cannot use General purpose media as Avatar
        var wrongPurpose = await profileService.UpdateMyProfileAsync(user.Id, ["Student"], new UpdateMyProfileRequest
        {
            DisplayName = "User One",
            AvatarMediaId = userGeneralFile.Id
        });
        Assert.Equal(ProfileMutationStatus.InvalidInput, wrongPurpose.Status);

        // Valid avatar succeeds
        var validUpdate = await profileService.UpdateMyProfileAsync(user.Id, ["Student"], new UpdateMyProfileRequest
        {
            DisplayName = "User One Updated",
            AvatarMediaId = userAvatar.Id
        });
        Assert.Equal(ProfileMutationStatus.Succeeded, validUpdate.Status);
        Assert.Equal(userAvatar.Id, validUpdate.Data!.AvatarMediaId);

        // Blocking hides public profile
        await socialService.BlockUserAsync(user.Id, other.Id);
        Assert.Null(await profileService.GetPublicProfileAsync(user.Id, other.Id));
    }
}
