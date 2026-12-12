using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace graduation_project_backend.Migrations
{
    /// <inheritdoc />
    public partial class AddExamAuthoringSystem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ExamVersions_DurationMinutes",
                table: "ExamVersions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ExamAttempts_Score",
                table: "ExamAttempts");

            migrationBuilder.AddColumn<int>(
                name: "PassingScore",
                table: "ExamVersions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TotalPoints",
                table: "ExamVersions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "CourseId",
                table: "Exams",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EndsAtUtc",
                table: "Exams",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxAttempts",
                table: "Exams",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PublishedAtUtc",
                table: "Exams",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ShowCorrectAnswers",
                table: "Exams",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "ShowResultsImmediately",
                table: "Exams",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StartsAtUtc",
                table: "Exams",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Exams",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Published");

            migrationBuilder.AddColumn<string>(
                name: "AcceptedAnswersJson",
                table: "ExamQuestions",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsCaseSensitive",
                table: "ExamQuestions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Points",
                table: "ExamQuestions",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "ExamQuestions",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "MultipleChoice");

            migrationBuilder.AddColumn<bool>(
                name: "IsCorrect",
                table: "ExamQuestionOptions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MaxScore",
                table: "ExamAttempts",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "PassingScore",
                table: "ExamAttempts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EarnedPoints",
                table: "ExamAnswers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "SelectedOptionIdsJson",
                table: "ExamAnswers",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TextAnswer",
                table: "ExamAnswers",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE [Exams]
                SET [PublishedAtUtc] = [CreatedAtUtc]
                WHERE [Status] = 'Published' AND [PublishedAtUtc] IS NULL;

                UPDATE [ExamQuestionOptions]
                SET [IsCorrect] = 1
                WHERE EXISTS (
                    SELECT 1
                    FROM [ExamQuestions] q
                    WHERE q.[Id] = [ExamQuestionOptions].[ExamQuestionId]
                      AND q.[CorrectOptionId] = [ExamQuestionOptions].[Id]
                );

                UPDATE v
                SET [TotalPoints] = ISNULL((
                    SELECT SUM(q.[Points])
                    FROM [ExamQuestions] q
                    WHERE q.[ExamVersionId] = v.[Id]
                ), 0)
                FROM [ExamVersions] v;

                UPDATE [ExamAttempts]
                SET [MaxScore] = CASE WHEN [TotalQuestions] > 0 THEN [TotalQuestions] ELSE 1 END;

                UPDATE a
                SET [EarnedPoints] = CASE WHEN a.[IsCorrect] = 1 THEN ISNULL(q.[Points], 1) ELSE 0 END
                FROM [ExamAnswers] a
                LEFT JOIN [ExamQuestions] q ON q.[Id] = a.[ExamQuestionId];
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ExamVersions_DurationMinutes",
                table: "ExamVersions",
                sql: "[DurationMinutes] >= 1 AND [DurationMinutes] <= 300");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ExamVersions_PassingScore",
                table: "ExamVersions",
                sql: "[PassingScore] IS NULL OR [PassingScore] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ExamVersions_TotalPoints",
                table: "ExamVersions",
                sql: "[TotalPoints] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_Exams_CourseId",
                table: "Exams",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_Exams_Status_DeletedAtUtc_CreatedAtUtc",
                table: "Exams",
                columns: new[] { "Status", "DeletedAtUtc", "CreatedAtUtc" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Exams_MaxAttempts",
                table: "Exams",
                sql: "[MaxAttempts] IS NULL OR [MaxAttempts] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Exams_Schedule",
                table: "Exams",
                sql: "[StartsAtUtc] IS NULL OR [EndsAtUtc] IS NULL OR [EndsAtUtc] > [StartsAtUtc]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Exams_Status",
                table: "Exams",
                sql: "[Status] IN ('Draft', 'Published')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ExamQuestions_Points",
                table: "ExamQuestions",
                sql: "[Points] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ExamQuestions_Type",
                table: "ExamQuestions",
                sql: "[Type] IN ('MultipleChoice', 'MultipleSelect', 'TrueFalse', 'ShortAnswer')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ExamAttempts_MaxScore",
                table: "ExamAttempts",
                sql: "[MaxScore] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ExamAttempts_Score",
                table: "ExamAttempts",
                sql: "[Score] IS NULL OR ([Score] >= 0 AND [Score] <= [MaxScore])");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ExamAnswers_EarnedPoints",
                table: "ExamAnswers",
                sql: "[EarnedPoints] >= 0");

            migrationBuilder.AddForeignKey(
                name: "FK_Exams_Courses_CourseId",
                table: "Exams",
                column: "CourseId",
                principalTable: "Courses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Exams_Courses_CourseId",
                table: "Exams");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ExamVersions_DurationMinutes",
                table: "ExamVersions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ExamVersions_PassingScore",
                table: "ExamVersions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ExamVersions_TotalPoints",
                table: "ExamVersions");

            migrationBuilder.DropIndex(
                name: "IX_Exams_CourseId",
                table: "Exams");

            migrationBuilder.DropIndex(
                name: "IX_Exams_Status_DeletedAtUtc_CreatedAtUtc",
                table: "Exams");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Exams_MaxAttempts",
                table: "Exams");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Exams_Schedule",
                table: "Exams");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Exams_Status",
                table: "Exams");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ExamQuestions_Points",
                table: "ExamQuestions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ExamQuestions_Type",
                table: "ExamQuestions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ExamAttempts_MaxScore",
                table: "ExamAttempts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ExamAttempts_Score",
                table: "ExamAttempts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ExamAnswers_EarnedPoints",
                table: "ExamAnswers");

            migrationBuilder.DropColumn(
                name: "PassingScore",
                table: "ExamVersions");

            migrationBuilder.DropColumn(
                name: "TotalPoints",
                table: "ExamVersions");

            migrationBuilder.DropColumn(
                name: "CourseId",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "EndsAtUtc",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "MaxAttempts",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "PublishedAtUtc",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "ShowCorrectAnswers",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "ShowResultsImmediately",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "StartsAtUtc",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "AcceptedAnswersJson",
                table: "ExamQuestions");

            migrationBuilder.DropColumn(
                name: "IsCaseSensitive",
                table: "ExamQuestions");

            migrationBuilder.DropColumn(
                name: "Points",
                table: "ExamQuestions");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "ExamQuestions");

            migrationBuilder.DropColumn(
                name: "IsCorrect",
                table: "ExamQuestionOptions");

            migrationBuilder.DropColumn(
                name: "MaxScore",
                table: "ExamAttempts");

            migrationBuilder.DropColumn(
                name: "PassingScore",
                table: "ExamAttempts");

            migrationBuilder.DropColumn(
                name: "EarnedPoints",
                table: "ExamAnswers");

            migrationBuilder.DropColumn(
                name: "SelectedOptionIdsJson",
                table: "ExamAnswers");

            migrationBuilder.DropColumn(
                name: "TextAnswer",
                table: "ExamAnswers");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ExamVersions_DurationMinutes",
                table: "ExamVersions",
                sql: "[DurationMinutes] IN (3, 5, 10, 15, 20, 30, 45, 60, 90, 120)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ExamAttempts_Score",
                table: "ExamAttempts",
                sql: "[Score] IS NULL OR ([Score] >= 0 AND [Score] <= [TotalQuestions])");
        }
    }
}
