using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace graduation_project_backend.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    AvatarMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Communities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DescriptionAr = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    DescriptionEn = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Color = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsGeneral = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Communities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MediaFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    DurationSeconds = table.Column<int>(type: "int", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DeletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediaFiles", x => x.Id);
                    table.CheckConstraint("CK_MediaFiles_ContentType", "LEN(LTRIM(RTRIM([ContentType]))) > 0");
                    table.CheckConstraint("CK_MediaFiles_DeletedAtUtc", "[DeletedAtUtc] IS NULL OR [DeletedAtUtc] >= [CreatedAtUtc]");
                    table.CheckConstraint("CK_MediaFiles_DurationSeconds", "[DurationSeconds] IS NULL OR [DurationSeconds] > 0");
                    table.CheckConstraint("CK_MediaFiles_OriginalFileName", "LEN(LTRIM(RTRIM([OriginalFileName]))) > 0");
                    table.CheckConstraint("CK_MediaFiles_SizeBytes", "[SizeBytes] > 0");
                    table.CheckConstraint("CK_MediaFiles_StorageKey", "LEN(LTRIM(RTRIM([StorageKey]))) > 0");
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Blocks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BlockerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BlockedUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RemovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Blocks", x => x.Id);
                    table.CheckConstraint("CK_Blocks_NoSelfBlock", "[BlockerId] <> [BlockedUserId]");
                    table.ForeignKey(
                        name: "FK_Blocks_AspNetUsers_BlockedUserId",
                        column: x => x.BlockedUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Blocks_AspNetUsers_BlockerId",
                        column: x => x.BlockerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Follows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FollowerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FollowedUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UnfollowedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Follows", x => x.Id);
                    table.CheckConstraint("CK_Follows_NoSelfFollow", "[FollowerId] <> [FollowedUserId]");
                    table.ForeignKey(
                        name: "FK_Follows_AspNetUsers_FollowedUserId",
                        column: x => x.FollowedUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Follows_AspNetUsers_FollowerId",
                        column: x => x.FollowerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PasswordResetCodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CodeHash = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FailedAttempts = table.Column<int>(type: "int", nullable: false),
                    UsedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PasswordResetCodes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PasswordResetCodes_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudyRooms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HostUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FocusMinutes = table.Column<int>(type: "int", nullable: false),
                    BreakMinutes = table.Column<int>(type: "int", nullable: false),
                    IsRecorded = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyRooms", x => x.Id);
                    table.CheckConstraint("CK_StudyRooms_DateRange", "[EndedAtUtc] IS NULL OR [EndedAtUtc] >= [StartedAtUtc]");
                    table.CheckConstraint("CK_StudyRooms_FocusBreakPlan", "([FocusMinutes] = 25 AND [BreakMinutes] = 5) OR ([FocusMinutes] = 50 AND [BreakMinutes] = 10) OR ([FocusMinutes] = 90 AND [BreakMinutes] = 15)");
                    table.CheckConstraint("CK_StudyRooms_Lifecycle", "([Status] = 'Live' AND [EndedAtUtc] IS NULL) OR ([Status] = 'Ended' AND [EndedAtUtc] IS NOT NULL)");
                    table.CheckConstraint("CK_StudyRooms_Status", "[Status] IN ('Live', 'Ended')");
                    table.CheckConstraint("CK_StudyRooms_Title", "LEN(LTRIM(RTRIM([Title]))) > 0");
                    table.ForeignKey(
                        name: "FK_StudyRooms_AspNetUsers_HostUserId",
                        column: x => x.HostUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudySessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastHeartbeatAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TimeZoneId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Goal = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    TaskId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SceneId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RepeatPlan = table.Column<bool>(type: "bit", nullable: false),
                    PlanSegmentsJson = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudySessions", x => x.Id);
                    table.CheckConstraint("CK_StudySessions_DateRange", "[EndedAtUtc] IS NULL OR [EndedAtUtc] >= [StartedAtUtc]");
                    table.CheckConstraint("CK_StudySessions_Lifecycle", "([Status] IN ('Running', 'Paused') AND [EndedAtUtc] IS NULL) OR ([Status] IN ('Completed', 'Abandoned') AND [EndedAtUtc] IS NOT NULL)");
                    table.CheckConstraint("CK_StudySessions_PlanSegmentsJson", "ISJSON([PlanSegmentsJson]) = 1");
                    table.CheckConstraint("CK_StudySessions_Status", "[Status] IN ('Running', 'Paused', 'Completed', 'Abandoned')");
                    table.CheckConstraint("CK_StudySessions_TimeZoneId", "LEN(LTRIM(RTRIM([TimeZoneId]))) > 0");
                    table.ForeignKey(
                        name: "FK_StudySessions_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserCommunityProfiles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Headline = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Bio = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    University = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Website = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    JoinedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CoverMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PinnedPostId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserCommunityProfiles", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_UserCommunityProfiles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserStudyProfiles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Bio = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    University = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Website = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    JoinedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CoverMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PinnedPostId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserStudyProfiles", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_UserStudyProfiles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BadgeRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CommunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    About = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ProofMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProofName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsNotified = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BadgeRequests", x => x.Id);
                    table.CheckConstraint("CK_BadgeRequests_TypeCommunity", "([Type] = 'Expert' AND [CommunityId] IS NOT NULL) OR ([Type] = 'Scholar' AND [CommunityId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_BadgeRequests_AspNetUsers_ApplicantId",
                        column: x => x.ApplicantId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BadgeRequests_AspNetUsers_ReviewedById",
                        column: x => x.ReviewedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BadgeRequests_Communities_CommunityId",
                        column: x => x.CommunityId,
                        principalTable: "Communities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Branches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DescriptionAr = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    DescriptionEn = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    TagsJson = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    IsSystemDefined = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Branches", x => x.Id);
                    table.UniqueConstraint("AK_Branches_CommunityId_Id", x => new { x.CommunityId, x.Id });
                    table.ForeignKey(
                        name: "FK_Branches_Communities_CommunityId",
                        column: x => x.CommunityId,
                        principalTable: "Communities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BranchRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestedBranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    TagsJson = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    RejectReason = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BranchRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BranchRequests_AspNetUsers_ApplicantId",
                        column: x => x.ApplicantId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BranchRequests_AspNetUsers_ReviewedById",
                        column: x => x.ReviewedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BranchRequests_Communities_CommunityId",
                        column: x => x.CommunityId,
                        principalTable: "Communities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CommunityMemberships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JoinedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LeftAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunityMemberships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommunityMemberships_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CommunityMemberships_Communities_CommunityId",
                        column: x => x.CommunityId,
                        principalTable: "Communities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LibraryItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MediaFileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OwnerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MediaType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ReviewStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    DescriptionAr = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DescriptionEn = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReviewReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibraryItems", x => x.Id);
                    table.CheckConstraint("CK_LibraryItems_MediaType", "[MediaType] IN ('Sound', 'Scene')");
                    table.CheckConstraint("CK_LibraryItems_Names", "LEN(LTRIM(RTRIM([NameAr]))) > 0 AND ([NameEn] IS NULL OR LEN(LTRIM(RTRIM([NameEn]))) > 0)");
                    table.CheckConstraint("CK_LibraryItems_ReviewLifecycle", "([ReviewStatus] = 'Pending' AND [ReviewedAtUtc] IS NULL) OR ([ReviewStatus] IN ('Approved', 'Rejected') AND [ReviewedAtUtc] IS NOT NULL)");
                    table.CheckConstraint("CK_LibraryItems_ReviewReason", "[ReviewStatus] = 'Rejected' OR [ReviewReason] IS NULL");
                    table.CheckConstraint("CK_LibraryItems_ReviewStatus", "[ReviewStatus] IN ('Pending', 'Approved', 'Rejected')");
                    table.CheckConstraint("CK_LibraryItems_Source", "[Source] IN ('Official', 'User')");
                    table.CheckConstraint("CK_LibraryItems_SourceOwner", "([Source] = 'Official' AND [OwnerUserId] IS NULL) OR ([Source] = 'User' AND [OwnerUserId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_LibraryItems_AspNetUsers_OwnerUserId",
                        column: x => x.OwnerUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LibraryItems_MediaFiles_MediaFileId",
                        column: x => x.MediaFileId,
                        principalTable: "MediaFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudyRoomMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudyRoomId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyRoomMessages", x => x.Id);
                    table.CheckConstraint("CK_StudyRoomMessages_Text", "LEN(LTRIM(RTRIM([Text]))) > 0");
                    table.ForeignKey(
                        name: "FK_StudyRoomMessages_AspNetUsers_AuthorId",
                        column: x => x.AuthorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudyRoomMessages_StudyRooms_StudyRoomId",
                        column: x => x.StudyRoomId,
                        principalTable: "StudyRooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudyRoomParticipants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudyRoomId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Role = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    JoinedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LeftAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastHeartbeatAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsCameraEnabled = table.Column<bool>(type: "bit", nullable: false),
                    IsMicrophoneEnabled = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyRoomParticipants", x => x.Id);
                    table.CheckConstraint("CK_StudyRoomParticipants_Heartbeat", "[LastHeartbeatAtUtc] >= [JoinedAtUtc]");
                    table.CheckConstraint("CK_StudyRoomParticipants_LeftDate", "[LeftAtUtc] IS NULL OR [LeftAtUtc] >= [JoinedAtUtc]");
                    table.CheckConstraint("CK_StudyRoomParticipants_Role", "[Role] IN ('Host', 'Participant', 'Viewer')");
                    table.ForeignKey(
                        name: "FK_StudyRoomParticipants_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudyRoomParticipants_StudyRooms_StudyRoomId",
                        column: x => x.StudyRoomId,
                        principalTable: "StudyRooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudySessionSegments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudySessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    PlannedMinutes = table.Column<int>(type: "int", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ActualSeconds = table.Column<int>(type: "int", nullable: false),
                    CompletionState = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    SoundIdsJson = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudySessionSegments", x => x.Id);
                    table.UniqueConstraint("AK_StudySessionSegments_StudySessionId_Id", x => new { x.StudySessionId, x.Id });
                    table.CheckConstraint("CK_StudySessionSegments_ActualSeconds", "[ActualSeconds] >= 0");
                    table.CheckConstraint("CK_StudySessionSegments_CompletionState", "[CompletionState] IN ('InProgress', 'Completed', 'Skipped', 'Interrupted')");
                    table.CheckConstraint("CK_StudySessionSegments_DateRange", "[EndedAtUtc] IS NULL OR [EndedAtUtc] >= [StartedAtUtc]");
                    table.CheckConstraint("CK_StudySessionSegments_Kind", "[Kind] IN ('Study', 'Break')");
                    table.CheckConstraint("CK_StudySessionSegments_Lifecycle", "([CompletionState] = 'InProgress' AND [EndedAtUtc] IS NULL) OR ([CompletionState] IN ('Completed', 'Skipped', 'Interrupted') AND [EndedAtUtc] IS NOT NULL)");
                    table.CheckConstraint("CK_StudySessionSegments_PlannedMinutes", "[PlannedMinutes] BETWEEN 5 AND 180");
                    table.CheckConstraint("CK_StudySessionSegments_Sequence", "[Sequence] >= 0");
                    table.CheckConstraint("CK_StudySessionSegments_SoundIdsJson", "[SoundIdsJson] IS NULL OR ISJSON([SoundIdsJson]) = 1");
                    table.ForeignKey(
                        name: "FK_StudySessionSegments_StudySessions_StudySessionId",
                        column: x => x.StudySessionId,
                        principalTable: "StudySessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BadgeGrants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CommunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BadgeRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    GrantedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    GrantedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevokedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevocationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BadgeGrants", x => x.Id);
                    table.CheckConstraint("CK_BadgeGrants_TypeCommunity", "([Type] = 'Expert' AND [CommunityId] IS NOT NULL) OR ([Type] = 'Scholar' AND [CommunityId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_BadgeGrants_AspNetUsers_GrantedById",
                        column: x => x.GrantedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BadgeGrants_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BadgeGrants_BadgeRequests_BadgeRequestId",
                        column: x => x.BadgeRequestId,
                        principalTable: "BadgeRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BadgeGrants_Communities_CommunityId",
                        column: x => x.CommunityId,
                        principalTable: "Communities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BranchMemberships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JoinedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LeftAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BranchMemberships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BranchMemberships_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BranchMemberships_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Courses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Level = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PublishedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Courses", x => x.Id);
                    table.CheckConstraint("CK_Courses_Level", "[Level] IN ('Beginner', 'Intermediate', 'Advanced')");
                    table.CheckConstraint("CK_Courses_Status", "[Status] IN ('Draft', 'Published')");
                    table.ForeignKey(
                        name: "FK_Courses_AspNetUsers_AuthorId",
                        column: x => x.AuthorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Courses_Branches_CommunityId_BranchId",
                        columns: x => new { x.CommunityId, x.BranchId },
                        principalTable: "Branches",
                        principalColumns: new[] { "CommunityId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Courses_Communities_CommunityId",
                        column: x => x.CommunityId,
                        principalTable: "Communities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Exams", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Exams_AspNetUsers_AuthorId",
                        column: x => x.AuthorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Exams_Branches_CommunityId_BranchId",
                        columns: x => new { x.CommunityId, x.BranchId },
                        principalTable: "Branches",
                        principalColumns: new[] { "CommunityId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Exams_Communities_CommunityId",
                        column: x => x.CommunityId,
                        principalTable: "Communities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Posts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Section = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CommunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Text = table.Column<string>(type: "nvarchar(280)", maxLength: 280, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModeratedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModeratedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModerationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AchievementMinutes = table.Column<int>(type: "int", nullable: true),
                    AchievementTask = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AchievementStreak = table.Column<int>(type: "int", nullable: true),
                    LiveStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    LiveStartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LiveEndedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LiveThumbnailMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LiveIsRecorded = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Posts", x => x.Id);
                    table.CheckConstraint("CK_Posts_SectionContext", "([Section] = 'Study' AND [CommunityId] IS NULL AND [BranchId] IS NULL) OR ([Section] = 'Community' AND [CommunityId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_Posts_AspNetUsers_AuthorId",
                        column: x => x.AuthorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Posts_AspNetUsers_ModeratedById",
                        column: x => x.ModeratedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Posts_Branches_CommunityId_BranchId",
                        columns: x => new { x.CommunityId, x.BranchId },
                        principalTable: "Branches",
                        principalColumns: new[] { "CommunityId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Posts_Communities_CommunityId",
                        column: x => x.CommunityId,
                        principalTable: "Communities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SessionLibraryItems",
                columns: table => new
                {
                    StudySessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LibraryItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AddedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionLibraryItems", x => new { x.StudySessionId, x.LibraryItemId });
                    table.ForeignKey(
                        name: "FK_SessionLibraryItems_LibraryItems_LibraryItemId",
                        column: x => x.LibraryItemId,
                        principalTable: "LibraryItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SessionLibraryItems_StudySessions_StudySessionId",
                        column: x => x.StudySessionId,
                        principalTable: "StudySessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserLibraryItems",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LibraryItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AddedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserLibraryItems", x => new { x.UserId, x.LibraryItemId });
                    table.ForeignKey(
                        name: "FK_UserLibraryItems_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserLibraryItems_LibraryItems_LibraryItemId",
                        column: x => x.LibraryItemId,
                        principalTable: "LibraryItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudySessionMediaSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudySessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudySessionSegmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LibraryItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MediaFileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MediaType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    NameArSnapshot = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    NameEnSnapshot = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    StorageKeySnapshot = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    BuiltInKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    UsageKind = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CapturedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudySessionMediaSnapshots", x => x.Id);
                    table.CheckConstraint("CK_StudySessionMediaSnapshots_BuiltInReference", "[Source] <> 'BuiltIn' OR [BuiltInKey] IS NOT NULL");
                    table.CheckConstraint("CK_StudySessionMediaSnapshots_DateRange", "[EndedAtUtc] IS NULL OR [StartedAtUtc] IS NULL OR [EndedAtUtc] >= [StartedAtUtc]");
                    table.CheckConstraint("CK_StudySessionMediaSnapshots_ExternalReference", "[MediaFileId] IS NULL OR [StorageKeySnapshot] IS NOT NULL");
                    table.CheckConstraint("CK_StudySessionMediaSnapshots_MediaReference", "[LibraryItemId] IS NOT NULL OR [MediaFileId] IS NOT NULL OR [BuiltInKey] IS NOT NULL");
                    table.CheckConstraint("CK_StudySessionMediaSnapshots_MediaType", "[MediaType] IN ('Sound', 'Scene')");
                    table.CheckConstraint("CK_StudySessionMediaSnapshots_Name", "LEN(LTRIM(RTRIM([NameArSnapshot]))) > 0 AND ([NameEnSnapshot] IS NULL OR LEN(LTRIM(RTRIM([NameEnSnapshot]))) > 0)");
                    table.CheckConstraint("CK_StudySessionMediaSnapshots_SceneSegment", "[MediaType] <> 'Scene' OR [StudySessionSegmentId] IS NULL");
                    table.CheckConstraint("CK_StudySessionMediaSnapshots_SoundSegment", "[MediaType] <> 'Sound' OR [StudySessionSegmentId] IS NOT NULL");
                    table.CheckConstraint("CK_StudySessionMediaSnapshots_Source", "[Source] IN ('Official', 'User', 'BuiltIn')");
                    table.CheckConstraint("CK_StudySessionMediaSnapshots_UsageKind", "[UsageKind] IN ('Started', 'Used')");
                    table.CheckConstraint("CK_StudySessionMediaSnapshots_UsageLifecycle", "([UsageKind] = 'Started' AND [StartedAtUtc] IS NOT NULL AND [EndedAtUtc] IS NULL) OR ([UsageKind] = 'Used' AND [StartedAtUtc] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_StudySessionMediaSnapshots_LibraryItems_LibraryItemId",
                        column: x => x.LibraryItemId,
                        principalTable: "LibraryItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudySessionMediaSnapshots_MediaFiles_MediaFileId",
                        column: x => x.MediaFileId,
                        principalTable: "MediaFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudySessionMediaSnapshots_StudySessionSegments_StudySessionId_StudySessionSegmentId",
                        columns: x => new { x.StudySessionId, x.StudySessionSegmentId },
                        principalTable: "StudySessionSegments",
                        principalColumns: new[] { "StudySessionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudySessionMediaSnapshots_StudySessions_StudySessionId",
                        column: x => x.StudySessionId,
                        principalTable: "StudySessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BadgeExperiences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BadgeGrantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Credential = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Details = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Proof = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    VerifiedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VerifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BadgeExperiences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BadgeExperiences_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BadgeExperiences_AspNetUsers_VerifiedById",
                        column: x => x.VerifiedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BadgeExperiences_BadgeGrants_BadgeGrantId",
                        column: x => x.BadgeGrantId,
                        principalTable: "BadgeGrants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CourseEnrollments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnrolledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LeftAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseEnrollments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseEnrollments_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseEnrollments_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CourseLessons",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    VideoMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VideoName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseLessons", x => x.Id);
                    table.CheckConstraint("CK_CourseLessons_DurationMinutes", "[DurationMinutes] BETWEEN 1 AND 600");
                    table.CheckConstraint("CK_CourseLessons_SortOrder", "[SortOrder] >= 0");
                    table.ForeignKey(
                        name: "FK_CourseLessons_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ExamVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamVersions", x => x.Id);
                    table.UniqueConstraint("AK_ExamVersions_ExamId_Id", x => new { x.ExamId, x.Id });
                    table.CheckConstraint("CK_ExamVersions_DurationMinutes", "[DurationMinutes] IN (3, 5, 10, 15, 20, 30, 45, 60, 90, 120)");
                    table.CheckConstraint("CK_ExamVersions_VersionNumber", "[VersionNumber] > 0");
                    table.ForeignKey(
                        name: "FK_ExamVersions_Exams_ExamId",
                        column: x => x.ExamId,
                        principalTable: "Exams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Comments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PostId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParentCommentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Text = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ReplyToHandle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Comments", x => x.Id);
                    table.UniqueConstraint("AK_Comments_PostId_Id", x => new { x.PostId, x.Id });
                    table.ForeignKey(
                        name: "FK_Comments_AspNetUsers_AuthorId",
                        column: x => x.AuthorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Comments_Comments_PostId_ParentCommentId",
                        columns: x => new { x.PostId, x.ParentCommentId },
                        principalTable: "Comments",
                        principalColumns: new[] { "PostId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Comments_Posts_PostId",
                        column: x => x.PostId,
                        principalTable: "Posts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Polls",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PostId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Polls", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Polls_Posts_PostId",
                        column: x => x.PostId,
                        principalTable: "Posts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PostLikes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PostId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PostLikes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PostLikes_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PostLikes_Posts_PostId",
                        column: x => x.PostId,
                        principalTable: "Posts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PostMedia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PostId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PostMedia", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PostMedia_MediaFiles_MediaId",
                        column: x => x.MediaId,
                        principalTable: "MediaFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PostMedia_Posts_PostId",
                        column: x => x.PostId,
                        principalTable: "Posts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PostSaves",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PostId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PostSaves", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PostSaves_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PostSaves_Posts_PostId",
                        column: x => x.PostId,
                        principalTable: "Posts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PostTags",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PostId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PostTags", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PostTags_Posts_PostId",
                        column: x => x.PostId,
                        principalTable: "Posts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CourseLessonProgress",
                columns: table => new
                {
                    CourseEnrollmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseLessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseLessonProgress", x => new { x.CourseEnrollmentId, x.CourseLessonId });
                    table.ForeignKey(
                        name: "FK_CourseLessonProgress_CourseEnrollments_CourseEnrollmentId",
                        column: x => x.CourseEnrollmentId,
                        principalTable: "CourseEnrollments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseLessonProgress_CourseLessons_CourseLessonId",
                        column: x => x.CourseLessonId,
                        principalTable: "CourseLessons",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExamAttempts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Score = table.Column<int>(type: "int", nullable: true),
                    TotalQuestions = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamAttempts", x => x.Id);
                    table.UniqueConstraint("AK_ExamAttempts_ExamVersionId_Id", x => new { x.ExamVersionId, x.Id });
                    table.CheckConstraint("CK_ExamAttempts_Score", "[Score] IS NULL OR ([Score] >= 0 AND [Score] <= [TotalQuestions])");
                    table.CheckConstraint("CK_ExamAttempts_TotalQuestions", "[TotalQuestions] > 0");
                    table.ForeignKey(
                        name: "FK_ExamAttempts_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamAttempts_ExamVersions_ExamId_ExamVersionId",
                        columns: x => new { x.ExamId, x.ExamVersionId },
                        principalTable: "ExamVersions",
                        principalColumns: new[] { "ExamId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamAttempts_Exams_ExamId",
                        column: x => x.ExamId,
                        principalTable: "Exams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CommentLikes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommentLikes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommentLikes_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CommentLikes_Comments_CommentId",
                        column: x => x.CommentId,
                        principalTable: "Comments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PollOptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PollId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PollOptions", x => x.Id);
                    table.UniqueConstraint("AK_PollOptions_PollId_Id", x => new { x.PollId, x.Id });
                    table.ForeignKey(
                        name: "FK_PollOptions_Polls_PollId",
                        column: x => x.PollId,
                        principalTable: "Polls",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PollVotes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PollId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PollOptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PollVotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PollVotes_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PollVotes_PollOptions_PollId_PollOptionId",
                        columns: x => new { x.PollId, x.PollOptionId },
                        principalTable: "PollOptions",
                        principalColumns: new[] { "PollId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PollVotes_Polls_PollId",
                        column: x => x.PollId,
                        principalTable: "Polls",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExamAnswers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamAttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamQuestionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SelectedOptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false),
                    AnsweredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamAnswers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamAnswers_ExamAttempts_ExamVersionId_ExamAttemptId",
                        columns: x => new { x.ExamVersionId, x.ExamAttemptId },
                        principalTable: "ExamAttempts",
                        principalColumns: new[] { "ExamVersionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExamQuestionOptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamQuestionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamQuestionOptions", x => x.Id);
                    table.UniqueConstraint("AK_ExamQuestionOptions_ExamQuestionId_Id", x => new { x.ExamQuestionId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "ExamQuestions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: false),
                    CorrectOptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ImageMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TableJson = table.Column<string>(type: "nvarchar(max)", maxLength: 12000, nullable: true),
                    Code = table.Column<string>(type: "nvarchar(max)", maxLength: 12000, nullable: true),
                    Explanation = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamQuestions", x => x.Id);
                    table.UniqueConstraint("AK_ExamQuestions_ExamVersionId_Id", x => new { x.ExamVersionId, x.Id });
                    table.ForeignKey(
                        name: "FK_ExamQuestions_ExamQuestionOptions_Id_CorrectOptionId",
                        columns: x => new { x.Id, x.CorrectOptionId },
                        principalTable: "ExamQuestionOptions",
                        principalColumns: new[] { "ExamQuestionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamQuestions_ExamVersions_ExamVersionId",
                        column: x => x.ExamVersionId,
                        principalTable: "ExamVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BadgeExperiences_BadgeGrantId",
                table: "BadgeExperiences",
                column: "BadgeGrantId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BadgeExperiences_UserId",
                table: "BadgeExperiences",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_BadgeExperiences_VerifiedById",
                table: "BadgeExperiences",
                column: "VerifiedById");

            migrationBuilder.CreateIndex(
                name: "IX_BadgeGrants_BadgeRequestId",
                table: "BadgeGrants",
                column: "BadgeRequestId",
                unique: true,
                filter: "[BadgeRequestId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BadgeGrants_CommunityId",
                table: "BadgeGrants",
                column: "CommunityId");

            migrationBuilder.CreateIndex(
                name: "IX_BadgeGrants_GrantedById",
                table: "BadgeGrants",
                column: "GrantedById");

            migrationBuilder.CreateIndex(
                name: "IX_BadgeGrants_UserId",
                table: "BadgeGrants",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_BadgeGrants_UserId_Type_CommunityId",
                table: "BadgeGrants",
                columns: new[] { "UserId", "Type", "CommunityId" },
                unique: true,
                filter: "[RevokedAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BadgeRequests_ApplicantId",
                table: "BadgeRequests",
                column: "ApplicantId");

            migrationBuilder.CreateIndex(
                name: "IX_BadgeRequests_ApplicantId_Type_CommunityId",
                table: "BadgeRequests",
                columns: new[] { "ApplicantId", "Type", "CommunityId" },
                unique: true,
                filter: "[Status] = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_BadgeRequests_CommunityId",
                table: "BadgeRequests",
                column: "CommunityId");

            migrationBuilder.CreateIndex(
                name: "IX_BadgeRequests_ReviewedById",
                table: "BadgeRequests",
                column: "ReviewedById");

            migrationBuilder.CreateIndex(
                name: "IX_Blocks_BlockedUserId",
                table: "Blocks",
                column: "BlockedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Blocks_BlockerId",
                table: "Blocks",
                column: "BlockerId");

            migrationBuilder.CreateIndex(
                name: "IX_Blocks_BlockerId_BlockedUserId",
                table: "Blocks",
                columns: new[] { "BlockerId", "BlockedUserId" },
                unique: true,
                filter: "[RemovedAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Branches_CommunityId_NameAr",
                table: "Branches",
                columns: new[] { "CommunityId", "NameAr" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Branches_CommunityId_NameEn",
                table: "Branches",
                columns: new[] { "CommunityId", "NameEn" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BranchMemberships_BranchId",
                table: "BranchMemberships",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_BranchMemberships_UserId",
                table: "BranchMemberships",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_BranchMemberships_UserId_BranchId",
                table: "BranchMemberships",
                columns: new[] { "UserId", "BranchId" },
                unique: true,
                filter: "[LeftAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BranchRequests_ApplicantId",
                table: "BranchRequests",
                column: "ApplicantId");

            migrationBuilder.CreateIndex(
                name: "IX_BranchRequests_ApplicantId_CommunityId_Name",
                table: "BranchRequests",
                columns: new[] { "ApplicantId", "CommunityId", "Name" },
                unique: true,
                filter: "[Status] = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_BranchRequests_CommunityId",
                table: "BranchRequests",
                column: "CommunityId");

            migrationBuilder.CreateIndex(
                name: "IX_BranchRequests_RequestedBranchId",
                table: "BranchRequests",
                column: "RequestedBranchId");

            migrationBuilder.CreateIndex(
                name: "IX_BranchRequests_ReviewedById",
                table: "BranchRequests",
                column: "ReviewedById");

            migrationBuilder.CreateIndex(
                name: "IX_CommentLikes_CommentId_UserId",
                table: "CommentLikes",
                columns: new[] { "CommentId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommentLikes_UserId",
                table: "CommentLikes",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Comments_AuthorId",
                table: "Comments",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_Comments_ParentCommentId",
                table: "Comments",
                column: "ParentCommentId");

            migrationBuilder.CreateIndex(
                name: "IX_Comments_PostId_CreatedAtUtc",
                table: "Comments",
                columns: new[] { "PostId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Comments_PostId_ParentCommentId",
                table: "Comments",
                columns: new[] { "PostId", "ParentCommentId" });

            migrationBuilder.CreateIndex(
                name: "IX_Communities_IsGeneral",
                table: "Communities",
                column: "IsGeneral",
                unique: true,
                filter: "[IsGeneral] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Communities_NameAr",
                table: "Communities",
                column: "NameAr",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Communities_NameEn",
                table: "Communities",
                column: "NameEn",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommunityMemberships_CommunityId",
                table: "CommunityMemberships",
                column: "CommunityId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityMemberships_UserId",
                table: "CommunityMemberships",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityMemberships_UserId_CommunityId",
                table: "CommunityMemberships",
                columns: new[] { "UserId", "CommunityId" },
                unique: true,
                filter: "[LeftAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CourseEnrollments_CourseId_EnrolledAtUtc",
                table: "CourseEnrollments",
                columns: new[] { "CourseId", "EnrolledAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseEnrollments_UserId_CourseId",
                table: "CourseEnrollments",
                columns: new[] { "UserId", "CourseId" },
                unique: true,
                filter: "[LeftAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CourseEnrollments_UserId_EnrolledAtUtc",
                table: "CourseEnrollments",
                columns: new[] { "UserId", "EnrolledAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseLessonProgress_CourseLessonId",
                table: "CourseLessonProgress",
                column: "CourseLessonId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseLessons_CourseId",
                table: "CourseLessons",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseLessons_CourseId_SortOrder",
                table: "CourseLessons",
                columns: new[] { "CourseId", "SortOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Courses_AuthorId_Status",
                table: "Courses",
                columns: new[] { "AuthorId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Courses_BranchId_Status",
                table: "Courses",
                columns: new[] { "BranchId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Courses_CommunityId_BranchId",
                table: "Courses",
                columns: new[] { "CommunityId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_Courses_CommunityId_Status_CreatedAtUtc",
                table: "Courses",
                columns: new[] { "CommunityId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Courses_CreatedAtUtc",
                table: "Courses",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_ExamAnswers_ExamAttemptId_ExamQuestionId",
                table: "ExamAnswers",
                columns: new[] { "ExamAttemptId", "ExamQuestionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamAnswers_ExamQuestionId_SelectedOptionId",
                table: "ExamAnswers",
                columns: new[] { "ExamQuestionId", "SelectedOptionId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamAnswers_ExamVersionId_ExamAttemptId",
                table: "ExamAnswers",
                columns: new[] { "ExamVersionId", "ExamAttemptId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamAnswers_ExamVersionId_ExamQuestionId",
                table: "ExamAnswers",
                columns: new[] { "ExamVersionId", "ExamQuestionId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamAttempts_ExamId_ExamVersionId",
                table: "ExamAttempts",
                columns: new[] { "ExamId", "ExamVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamAttempts_ExamId_StartedAtUtc",
                table: "ExamAttempts",
                columns: new[] { "ExamId", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamAttempts_UserId_ExamVersionId",
                table: "ExamAttempts",
                columns: new[] { "UserId", "ExamVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamQuestionOptions_ExamQuestionId_DisplayOrder",
                table: "ExamQuestionOptions",
                columns: new[] { "ExamQuestionId", "DisplayOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamQuestions_ExamVersionId_DisplayOrder",
                table: "ExamQuestions",
                columns: new[] { "ExamVersionId", "DisplayOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamQuestions_Id_CorrectOptionId",
                table: "ExamQuestions",
                columns: new[] { "Id", "CorrectOptionId" });

            migrationBuilder.CreateIndex(
                name: "IX_Exams_AuthorId",
                table: "Exams",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_Exams_CommunityId_BranchId",
                table: "Exams",
                columns: new[] { "CommunityId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_Exams_CommunityId_CreatedAtUtc",
                table: "Exams",
                columns: new[] { "CommunityId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamVersions_ExamId_VersionNumber",
                table: "ExamVersions",
                columns: new[] { "ExamId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Follows_FollowedUserId",
                table: "Follows",
                column: "FollowedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Follows_FollowerId",
                table: "Follows",
                column: "FollowerId");

            migrationBuilder.CreateIndex(
                name: "IX_Follows_FollowerId_FollowedUserId",
                table: "Follows",
                columns: new[] { "FollowerId", "FollowedUserId" },
                unique: true,
                filter: "[UnfollowedAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryItems_MediaFileId",
                table: "LibraryItems",
                column: "MediaFileId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryItems_OwnerUserId_ReviewStatus",
                table: "LibraryItems",
                columns: new[] { "OwnerUserId", "ReviewStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_LibraryItems_Source_ReviewStatus",
                table: "LibraryItems",
                columns: new[] { "Source", "ReviewStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_MediaFiles_StorageKey",
                table: "MediaFiles",
                column: "StorageKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PasswordResetCodes_UserId_ExpiresAtUtc_UsedAtUtc_RevokedAtUtc",
                table: "PasswordResetCodes",
                columns: new[] { "UserId", "ExpiresAtUtc", "UsedAtUtc", "RevokedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PollOptions_PollId_SortOrder",
                table: "PollOptions",
                columns: new[] { "PollId", "SortOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Polls_PostId",
                table: "Polls",
                column: "PostId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PollVotes_PollId_PollOptionId",
                table: "PollVotes",
                columns: new[] { "PollId", "PollOptionId" });

            migrationBuilder.CreateIndex(
                name: "IX_PollVotes_PollId_UserId",
                table: "PollVotes",
                columns: new[] { "PollId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PollVotes_PollOptionId",
                table: "PollVotes",
                column: "PollOptionId");

            migrationBuilder.CreateIndex(
                name: "IX_PollVotes_UserId",
                table: "PollVotes",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_PostLikes_PostId_UserId",
                table: "PostLikes",
                columns: new[] { "PostId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PostLikes_UserId",
                table: "PostLikes",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_PostMedia_MediaId",
                table: "PostMedia",
                column: "MediaId");

            migrationBuilder.CreateIndex(
                name: "IX_PostMedia_PostId_MediaId",
                table: "PostMedia",
                columns: new[] { "PostId", "MediaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PostMedia_PostId_SortOrder",
                table: "PostMedia",
                columns: new[] { "PostId", "SortOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Posts_AuthorId_CreatedAtUtc",
                table: "Posts",
                columns: new[] { "AuthorId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Posts_BranchId_CreatedAtUtc",
                table: "Posts",
                columns: new[] { "BranchId", "CreatedAtUtc" },
                filter: "[DeletedAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Posts_CommunityId_BranchId",
                table: "Posts",
                columns: new[] { "CommunityId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_Posts_CommunityId_CreatedAtUtc",
                table: "Posts",
                columns: new[] { "CommunityId", "CreatedAtUtc" },
                filter: "[DeletedAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Posts_ModeratedById",
                table: "Posts",
                column: "ModeratedById");

            migrationBuilder.CreateIndex(
                name: "IX_Posts_Section_CreatedAtUtc",
                table: "Posts",
                columns: new[] { "Section", "CreatedAtUtc" },
                filter: "[DeletedAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PostSaves_PostId_UserId",
                table: "PostSaves",
                columns: new[] { "PostId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PostSaves_UserId",
                table: "PostSaves",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_PostTags_PostId_Value",
                table: "PostTags",
                columns: new[] { "PostId", "Value" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PostTags_Value",
                table: "PostTags",
                column: "Value");

            migrationBuilder.CreateIndex(
                name: "IX_SessionLibraryItems_LibraryItemId",
                table: "SessionLibraryItems",
                column: "LibraryItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SessionLibraryItems_StudySessionId_AddedAtUtc",
                table: "SessionLibraryItems",
                columns: new[] { "StudySessionId", "AddedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyRoomMessages_AuthorId_CreatedAtUtc",
                table: "StudyRoomMessages",
                columns: new[] { "AuthorId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyRoomMessages_StudyRoomId_CreatedAtUtc_Id",
                table: "StudyRoomMessages",
                columns: new[] { "StudyRoomId", "CreatedAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyRoomParticipants_StudyRoomId_LastHeartbeatAtUtc",
                table: "StudyRoomParticipants",
                columns: new[] { "StudyRoomId", "LastHeartbeatAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyRoomParticipants_StudyRoomId_Role",
                table: "StudyRoomParticipants",
                columns: new[] { "StudyRoomId", "Role" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyRoomParticipants_StudyRoomId_UserId",
                table: "StudyRoomParticipants",
                columns: new[] { "StudyRoomId", "UserId" },
                unique: true,
                filter: "[LeftAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StudyRoomParticipants_UserId_JoinedAtUtc",
                table: "StudyRoomParticipants",
                columns: new[] { "UserId", "JoinedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyRooms_HostUserId_StartedAtUtc",
                table: "StudyRooms",
                columns: new[] { "HostUserId", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyRooms_Status_StartedAtUtc",
                table: "StudyRooms",
                columns: new[] { "Status", "StartedAtUtc" },
                filter: "[Status] = 'Live'");

            migrationBuilder.CreateIndex(
                name: "IX_StudySessionMediaSnapshots_LibraryItemId",
                table: "StudySessionMediaSnapshots",
                column: "LibraryItemId");

            migrationBuilder.CreateIndex(
                name: "IX_StudySessionMediaSnapshots_MediaFileId",
                table: "StudySessionMediaSnapshots",
                column: "MediaFileId");

            migrationBuilder.CreateIndex(
                name: "IX_StudySessionMediaSnapshots_StorageKeySnapshot",
                table: "StudySessionMediaSnapshots",
                column: "StorageKeySnapshot");

            migrationBuilder.CreateIndex(
                name: "IX_StudySessionMediaSnapshots_StudySessionId_StudySessionSegmentId",
                table: "StudySessionMediaSnapshots",
                columns: new[] { "StudySessionId", "StudySessionSegmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudySessionMediaSnapshots_StudySessionId_UsageKind",
                table: "StudySessionMediaSnapshots",
                columns: new[] { "StudySessionId", "UsageKind" });

            migrationBuilder.CreateIndex(
                name: "IX_StudySessions_UserId",
                table: "StudySessions",
                column: "UserId",
                unique: true,
                filter: "[Status] IN ('Running', 'Paused')");

            migrationBuilder.CreateIndex(
                name: "IX_StudySessions_UserId_StartedAtUtc",
                table: "StudySessions",
                columns: new[] { "UserId", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudySessions_UserId_Status",
                table: "StudySessions",
                columns: new[] { "UserId", "Status" },
                filter: "[Status] IN ('Running', 'Paused')");

            migrationBuilder.CreateIndex(
                name: "IX_StudySessionSegments_StudySessionId_Sequence",
                table: "StudySessionSegments",
                columns: new[] { "StudySessionId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudySessionSegments_StudySessionId_StartedAtUtc",
                table: "StudySessionSegments",
                columns: new[] { "StudySessionId", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_UserLibraryItems_LibraryItemId",
                table: "UserLibraryItems",
                column: "LibraryItemId");

            migrationBuilder.CreateIndex(
                name: "IX_UserLibraryItems_UserId_AddedAtUtc",
                table: "UserLibraryItems",
                columns: new[] { "UserId", "AddedAtUtc" });

            migrationBuilder.AddForeignKey(
                name: "FK_ExamAnswers_ExamQuestionOptions_ExamQuestionId_SelectedOptionId",
                table: "ExamAnswers",
                columns: new[] { "ExamQuestionId", "SelectedOptionId" },
                principalTable: "ExamQuestionOptions",
                principalColumns: new[] { "ExamQuestionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ExamAnswers_ExamQuestions_ExamVersionId_ExamQuestionId",
                table: "ExamAnswers",
                columns: new[] { "ExamVersionId", "ExamQuestionId" },
                principalTable: "ExamQuestions",
                principalColumns: new[] { "ExamVersionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ExamQuestionOptions_ExamQuestions_ExamQuestionId",
                table: "ExamQuestionOptions",
                column: "ExamQuestionId",
                principalTable: "ExamQuestions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Exams_AspNetUsers_AuthorId",
                table: "Exams");

            migrationBuilder.DropForeignKey(
                name: "FK_Branches_Communities_CommunityId",
                table: "Branches");

            migrationBuilder.DropForeignKey(
                name: "FK_Exams_Communities_CommunityId",
                table: "Exams");

            migrationBuilder.DropForeignKey(
                name: "FK_Exams_Branches_CommunityId_BranchId",
                table: "Exams");

            migrationBuilder.DropForeignKey(
                name: "FK_ExamQuestions_ExamQuestionOptions_Id_CorrectOptionId",
                table: "ExamQuestions");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "BadgeExperiences");

            migrationBuilder.DropTable(
                name: "Blocks");

            migrationBuilder.DropTable(
                name: "BranchMemberships");

            migrationBuilder.DropTable(
                name: "BranchRequests");

            migrationBuilder.DropTable(
                name: "CommentLikes");

            migrationBuilder.DropTable(
                name: "CommunityMemberships");

            migrationBuilder.DropTable(
                name: "CourseLessonProgress");

            migrationBuilder.DropTable(
                name: "ExamAnswers");

            migrationBuilder.DropTable(
                name: "Follows");

            migrationBuilder.DropTable(
                name: "PasswordResetCodes");

            migrationBuilder.DropTable(
                name: "PollVotes");

            migrationBuilder.DropTable(
                name: "PostLikes");

            migrationBuilder.DropTable(
                name: "PostMedia");

            migrationBuilder.DropTable(
                name: "PostSaves");

            migrationBuilder.DropTable(
                name: "PostTags");

            migrationBuilder.DropTable(
                name: "SessionLibraryItems");

            migrationBuilder.DropTable(
                name: "StudyRoomMessages");

            migrationBuilder.DropTable(
                name: "StudyRoomParticipants");

            migrationBuilder.DropTable(
                name: "StudySessionMediaSnapshots");

            migrationBuilder.DropTable(
                name: "UserCommunityProfiles");

            migrationBuilder.DropTable(
                name: "UserLibraryItems");

            migrationBuilder.DropTable(
                name: "UserStudyProfiles");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "BadgeGrants");

            migrationBuilder.DropTable(
                name: "Comments");

            migrationBuilder.DropTable(
                name: "CourseEnrollments");

            migrationBuilder.DropTable(
                name: "CourseLessons");

            migrationBuilder.DropTable(
                name: "ExamAttempts");

            migrationBuilder.DropTable(
                name: "PollOptions");

            migrationBuilder.DropTable(
                name: "StudyRooms");

            migrationBuilder.DropTable(
                name: "StudySessionSegments");

            migrationBuilder.DropTable(
                name: "LibraryItems");

            migrationBuilder.DropTable(
                name: "BadgeRequests");

            migrationBuilder.DropTable(
                name: "Courses");

            migrationBuilder.DropTable(
                name: "Polls");

            migrationBuilder.DropTable(
                name: "StudySessions");

            migrationBuilder.DropTable(
                name: "MediaFiles");

            migrationBuilder.DropTable(
                name: "Posts");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Communities");

            migrationBuilder.DropTable(
                name: "Branches");

            migrationBuilder.DropTable(
                name: "ExamQuestionOptions");

            migrationBuilder.DropTable(
                name: "ExamQuestions");

            migrationBuilder.DropTable(
                name: "ExamVersions");

            migrationBuilder.DropTable(
                name: "Exams");
        }
    }
}
