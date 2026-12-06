using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace graduation_project_backend.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationsSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecipientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Section = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    I18nKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    Link = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    PostId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CommentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StudyRoomId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReadAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.CheckConstraint("CK_Notifications_ContextTarget", "([StudyRoomId] IS NULL OR ([PostId] IS NULL AND [CommentId] IS NULL)) AND ([CommentId] IS NULL OR [PostId] IS NOT NULL)");
                    table.CheckConstraint("CK_Notifications_NonEmptyTextFields", "([Title] IS NULL OR LEN(LTRIM(RTRIM([Title]))) > 0) AND ([I18nKey] IS NULL OR LEN(LTRIM(RTRIM([I18nKey]))) > 0) AND ([Link] IS NULL OR LEN(LTRIM(RTRIM([Link]))) > 0)");
                    table.CheckConstraint("CK_Notifications_ReadAtUtc", "[ReadAtUtc] IS NULL OR [ReadAtUtc] >= [CreatedAtUtc]");
                    table.CheckConstraint("CK_Notifications_Section", "[Section] IN ('Study', 'Social')");
                    table.CheckConstraint("CK_Notifications_Type", "[Type] IN ('PostLike', 'PostComment', 'CommentReply', 'CommentLike', 'PollVote')");
                    table.ForeignKey(
                        name: "FK_Notifications_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Notifications_AspNetUsers_RecipientId",
                        column: x => x.RecipientId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Notifications_Comments_CommentId",
                        column: x => x.CommentId,
                        principalTable: "Comments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Notifications_Posts_PostId",
                        column: x => x.PostId,
                        principalTable: "Posts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Notifications_StudyRooms_StudyRoomId",
                        column: x => x.StudyRoomId,
                        principalTable: "StudyRooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_ActorId",
                table: "Notifications",
                column: "ActorId",
                filter: "[ActorId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_CommentId",
                table: "Notifications",
                column: "CommentId",
                filter: "[CommentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_PostId",
                table: "Notifications",
                column: "PostId",
                filter: "[PostId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_RecipientId_ActorId_Type_CommentId",
                table: "Notifications",
                columns: new[] { "RecipientId", "ActorId", "Type", "CommentId" },
                unique: true,
                filter: "[ActorId] IS NOT NULL AND [CommentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_RecipientId_ActorId_Type_PostId",
                table: "Notifications",
                columns: new[] { "RecipientId", "ActorId", "Type", "PostId" },
                unique: true,
                filter: "[ActorId] IS NOT NULL AND [PostId] IS NOT NULL AND [CommentId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_RecipientId_CreatedAtUtc",
                table: "Notifications",
                columns: new[] { "RecipientId", "CreatedAtUtc" },
                filter: "[ReadAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_RecipientId_CreatedAtUtc_Id",
                table: "Notifications",
                columns: new[] { "RecipientId", "CreatedAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_StudyRoomId",
                table: "Notifications",
                column: "StudyRoomId",
                filter: "[StudyRoomId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Notifications");
        }
    }
}
