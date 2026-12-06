using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace graduation_project_backend.Migrations
{
    /// <inheritdoc />
    public partial class AddMediaFileOwnershipAndClassification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OwnerUserId",
                table: "MediaFiles",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Purpose",
                table: "MediaFiles",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "General");

            migrationBuilder.AddColumn<string>(
                name: "Visibility",
                table: "MediaFiles",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Private");

            migrationBuilder.Sql(
                """
                ;WITH AllMediaRefs AS (
                    SELECT AvatarMediaId AS MediaId, Id AS RefUserId, CAST(0 AS bit) AS IsOfficial,
                           N'Avatar' AS Purpose, N'Public' AS SuggestedVisibility
                    FROM AspNetUsers WHERE AvatarMediaId IS NOT NULL

                    UNION ALL
                    SELECT CoverMediaId, UserId, CAST(0 AS bit), N'ProfileCover', N'Public'
                    FROM UserStudyProfiles WHERE CoverMediaId IS NOT NULL

                    UNION ALL
                    SELECT CoverMediaId, UserId, CAST(0 AS bit), N'ProfileCover', N'Public'
                    FROM UserCommunityProfiles WHERE CoverMediaId IS NOT NULL

                    UNION ALL
                    SELECT ProofMediaId, ApplicantId, CAST(0 AS bit), N'BadgeProof', N'Private'
                    FROM BadgeRequests WHERE ProofMediaId IS NOT NULL

                    UNION ALL
                    SELECT pm.MediaId, p.AuthorId, CAST(0 AS bit), N'PostAttachment',
                           CASE WHEN p.DeletedAtUtc IS NULL AND p.ModeratedAtUtc IS NULL THEN N'Public' ELSE N'Private' END
                    FROM PostMedia pm
                    INNER JOIN Posts p ON p.Id = pm.PostId

                    UNION ALL
                    SELECT LiveThumbnailMediaId, AuthorId, CAST(0 AS bit), N'LiveThumbnail',
                           CASE WHEN DeletedAtUtc IS NULL AND ModeratedAtUtc IS NULL THEN N'Public' ELSE N'Private' END
                    FROM Posts WHERE LiveThumbnailMediaId IS NOT NULL

                    UNION ALL
                    SELECT cl.VideoMediaId, c.AuthorId, CAST(0 AS bit), N'CourseLessonVideo',
                           CASE WHEN c.Status = N'Published' AND c.DeletedAtUtc IS NULL THEN N'Public' ELSE N'Private' END
                    FROM CourseLessons cl
                    INNER JOIN Courses c ON c.Id = cl.CourseId
                    WHERE cl.VideoMediaId IS NOT NULL

                    UNION ALL
                    SELECT eq.ImageMediaId, e.AuthorId, CAST(0 AS bit), N'ExamQuestionImage',
                           CASE WHEN e.DeletedAtUtc IS NULL THEN N'Public' ELSE N'Private' END
                    FROM ExamQuestions eq
                    INNER JOIN ExamVersions ev ON ev.Id = eq.ExamVersionId
                    INNER JOIN Exams e ON e.Id = ev.ExamId
                    WHERE eq.ImageMediaId IS NOT NULL

                    UNION ALL
                    SELECT li.MediaFileId, li.OwnerUserId,
                           CASE WHEN li.Source = N'Official' THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END,
                           N'LibraryAsset',
                           CASE WHEN li.ReviewStatus = N'Approved' THEN N'Public' ELSE N'Private' END
                    FROM LibraryItems li
                    WHERE li.MediaFileId IS NOT NULL

                    UNION ALL
                    SELECT ssm.MediaFileId, ss.UserId, CAST(0 AS bit), N'LibraryAsset', N'Private'
                    FROM StudySessionMediaSnapshots ssm
                    INNER JOIN StudySessions ss ON ss.Id = ssm.StudySessionId
                    WHERE ssm.MediaFileId IS NOT NULL
                ),
                MediaSummary AS (
                    SELECT
                        MediaId,
                        COUNT(DISTINCT CASE WHEN RefUserId IS NOT NULL THEN RefUserId END) AS DistinctUserCount,
                        MAX(CASE WHEN RefUserId IS NOT NULL THEN CAST(RefUserId AS varchar(36)) END) AS SingleUserIdText,
                        MAX(CAST(IsOfficial AS int)) AS HasOfficialRef,
                        SUM(CASE WHEN RefUserId IS NULL AND IsOfficial = 0 THEN 1 ELSE 0 END) AS UnknownUserRefCount,
                        COUNT(DISTINCT Purpose) AS DistinctPurposeCount,
                        MAX(Purpose) AS SinglePurpose,
                        SUM(CASE WHEN Purpose = N'BadgeProof' THEN 1 ELSE 0 END) AS BadgeProofCount,
                        SUM(CASE WHEN SuggestedVisibility = N'Public' THEN 1 ELSE 0 END) AS PublicRefCount,
                        SUM(CASE WHEN SuggestedVisibility = N'Private' THEN 1 ELSE 0 END) AS PrivateRefCount
                    FROM AllMediaRefs
                    GROUP BY MediaId
                )
                UPDATE mf
                SET
                    mf.OwnerUserId = CASE
                        WHEN ms.HasOfficialRef = 0
                         AND ms.UnknownUserRefCount = 0
                         AND ms.DistinctUserCount = 1
                        THEN TRY_CAST(ms.SingleUserIdText AS uniqueidentifier)
                        ELSE NULL
                    END,
                    mf.Purpose = CASE
                        WHEN ms.DistinctPurposeCount = 1 THEN ms.SinglePurpose
                        ELSE N'General'
                    END,
                    mf.Visibility = CASE
                        WHEN ms.BadgeProofCount > 0 THEN N'Private'
                        WHEN ms.PublicRefCount > 0 AND ms.PrivateRefCount = 0 THEN N'Public'
                        ELSE N'Private'
                    END
                FROM MediaFiles mf
                INNER JOIN MediaSummary ms ON ms.MediaId = mf.Id;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_MediaFiles_OwnerUserId_CreatedAtUtc",
                table: "MediaFiles",
                columns: new[] { "OwnerUserId", "CreatedAtUtc" },
                filter: "[DeletedAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MediaFiles_OwnerUserId_Purpose_CreatedAtUtc",
                table: "MediaFiles",
                columns: new[] { "OwnerUserId", "Purpose", "CreatedAtUtc" },
                filter: "[DeletedAtUtc] IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MediaFiles_BadgeProofPrivate",
                table: "MediaFiles",
                sql: "[Purpose] <> 'BadgeProof' OR [Visibility] = 'Private'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MediaFiles_Purpose",
                table: "MediaFiles",
                sql: "[Purpose] IN ('General', 'Avatar', 'ProfileCover', 'PostAttachment', 'LiveThumbnail', 'BadgeProof', 'ExamQuestionImage', 'CourseLessonVideo', 'LibraryAsset')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MediaFiles_Visibility",
                table: "MediaFiles",
                sql: "[Visibility] IN ('Private', 'Public')");

            migrationBuilder.AddForeignKey(
                name: "FK_MediaFiles_AspNetUsers_OwnerUserId",
                table: "MediaFiles",
                column: "OwnerUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MediaFiles_AspNetUsers_OwnerUserId",
                table: "MediaFiles");

            migrationBuilder.DropIndex(
                name: "IX_MediaFiles_OwnerUserId_CreatedAtUtc",
                table: "MediaFiles");

            migrationBuilder.DropIndex(
                name: "IX_MediaFiles_OwnerUserId_Purpose_CreatedAtUtc",
                table: "MediaFiles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MediaFiles_BadgeProofPrivate",
                table: "MediaFiles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MediaFiles_Purpose",
                table: "MediaFiles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MediaFiles_Visibility",
                table: "MediaFiles");

            migrationBuilder.DropColumn(
                name: "OwnerUserId",
                table: "MediaFiles");

            migrationBuilder.DropColumn(
                name: "Purpose",
                table: "MediaFiles");

            migrationBuilder.DropColumn(
                name: "Visibility",
                table: "MediaFiles");
        }
    }
}
