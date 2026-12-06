using System.Text.Json;
using graduation_project_backend.DTOs.Exam;
using graduation_project_backend.Models.Exam;
using graduation_project_backend.Services;
using graduation_project_backend.Services.Interfaces;
using graduation_project_backend.Tests.Helpers;

namespace graduation_project_backend.Tests;

public sealed class ExamSecurityTests
{
    [Fact]
    public async Task Exam_HidesCorrectAnswersBeforeSubmit_AndBlocksOtherUsersAttempts()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var author = TestDbFactory.CreateUser("author");
        var studentA = TestDbFactory.CreateUser("studentA");
        var studentB = TestDbFactory.CreateUser("studentB");
        db.Users.AddRange(author, studentA, studentB);

        var community = TestDbFactory.CreateCommunity("CS");
        db.Communities.Add(community);

        var examId = Guid.NewGuid();
        var versionId = Guid.NewGuid();
        var q1Id = Guid.NewGuid();
        var opt1Id = Guid.NewGuid();
        var opt2Id = Guid.NewGuid();

        var question = new ExamQuestion
        {
            Id = q1Id,
            ExamVersionId = versionId,
            DisplayOrder = 1,
            Text = "2 + 2 = ?",
            CorrectOptionId = null,
            Explanation = "Secret explanation",
            Options =
            [
                new ExamQuestionOption { Id = opt1Id, ExamQuestionId = q1Id, DisplayOrder = 1, Text = "3" },
                new ExamQuestionOption { Id = opt2Id, ExamQuestionId = q1Id, DisplayOrder = 2, Text = "4" }
            ]
        };

        db.Exams.Add(new Exam
        {
            Id = examId,
            AuthorId = author.Id,
            CommunityId = community.Id,
            CreatedAtUtc = DateTime.UtcNow,
            Versions =
            [
                new ExamVersion
                {
                    Id = versionId,
                    ExamId = examId,
                    VersionNumber = 1,
                    Title = "Midterm",
                    Description = "Test",
                    DurationMinutes = 30,
                    CreatedAtUtc = DateTime.UtcNow,
                    Questions = [question]
                }
            ]
        });
        await db.SaveChangesAsync();

        question.CorrectOptionId = opt2Id;
        await db.SaveChangesAsync();

        var examService = new ExamService(db);

        // Exam preview hides CorrectOptionId and Explanation
        var examDetail = await examService.GetExamByIdAsync(examId);
        Assert.NotNull(examDetail);
        var examJson = JsonSerializer.Serialize(examDetail);
        Assert.DoesNotContain("Secret explanation", examJson);
        Assert.DoesNotContain(opt2Id.ToString(), JsonSerializer.Serialize(examDetail!.Questions.Select(q => new { q.Id, q.Text })));
        Assert.Null(typeof(ExamQuestionResponse).GetProperty("CorrectOptionId"));
        Assert.Null(typeof(ExamQuestionResponse).GetProperty("Explanation"));

        // Student A starts attempt
        var attempt = await examService.StartAttemptAsync(studentA.Id, examId);
        Assert.NotNull(attempt);
        var attemptJson = JsonSerializer.Serialize(attempt);
        Assert.DoesNotContain("Secret explanation", attemptJson);

        // Student B cannot read, submit, or view result of Student A's attempt
        Assert.Equal(ExamAttemptAccessStatus.Forbidden, (await examService.GetAttemptByIdAsync(studentB.Id, attempt!.AttemptId)).Status);
        Assert.Equal(ExamSubmitStatus.Forbidden, (await examService.SubmitAttemptAsync(studentB.Id, attempt.AttemptId, new SubmitExamAttemptRequest())).Status);
        Assert.Equal(ExamResultReadStatus.Forbidden, (await examService.GetAttemptResultAsync(studentB.Id, attempt.AttemptId)).Status);

        // Student A cannot view result before submitting
        Assert.Equal(ExamResultReadStatus.NotSubmittedYet, (await examService.GetAttemptResultAsync(studentA.Id, attempt.AttemptId)).Status);

        // Student A submits correct answer and gets full result
        var submit = await examService.SubmitAttemptAsync(studentA.Id, attempt.AttemptId, new SubmitExamAttemptRequest
        {
            Answers = [new SubmitExamAnswerItem { QuestionId = q1Id, SelectedOptionId = opt2Id }]
        });
        Assert.Equal(ExamSubmitStatus.Succeeded, submit.Status);
        Assert.Equal(1, submit.Result!.Score);
        Assert.Equal(opt2Id, submit.Result.Questions[0].CorrectOptionId);
        Assert.Equal("Secret explanation", submit.Result.Questions[0].Explanation);
    }
}
