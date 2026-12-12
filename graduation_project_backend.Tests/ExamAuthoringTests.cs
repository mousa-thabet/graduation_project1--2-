using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using graduation_project_backend.DTOs.Exam;
using graduation_project_backend.Models.Course;
using graduation_project_backend.Models.Exam;
using graduation_project_backend.Services;
using graduation_project_backend.Tests.Helpers;
using Microsoft.IdentityModel.Tokens;

namespace graduation_project_backend.Tests;

public sealed class ExamAuthoringTests
{
    private const string TestJwtKey = "integration-test-signing-key-at-least-32-bytes-long!";
    private const string TestIssuer = "AreaTk.Tests";
    private const string TestAudience = "AreaTk.Tests.Clients";

    private static string CreateTestJwt(Guid userId, string userName, params string[] roles)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestJwtKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Name, userName)
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var token = new JwtSecurityToken(
            issuer: TestIssuer,
            audience: TestAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static SaveExamRequest BuildValidExamRequest(
        Guid communityId,
        Guid? branchId = null,
        Guid? courseId = null,
        string title = "Midterm Exam",
        string? status = "Draft",
        int durationMinutes = 30,
        int? passingScore = 6,
        int? maxAttempts = null,
        DateTime? startsAtUtc = null,
        DateTime? endsAtUtc = null,
        bool showResultsImmediately = true,
        bool showCorrectAnswers = true)
    {
        return new SaveExamRequest
        {
            CommunityId = communityId,
            BranchId = branchId,
            CourseId = courseId,
            Title = title,
            Description = "Comprehensive exam covering core concepts.",
            DurationMinutes = durationMinutes,
            PassingScore = passingScore,
            MaxAttempts = maxAttempts,
            StartsAtUtc = startsAtUtc,
            EndsAtUtc = endsAtUtc,
            ShowResultsImmediately = showResultsImmediately,
            ShowCorrectAnswers = showCorrectAnswers,
            Status = status,
            Questions =
            [
                new SaveExamQuestionRequest
                {
                    Type = "MultipleChoice",
                    Points = 2,
                    Text = "Which keyword defines a class in C#?",
                    Explanation = "The 'class' keyword declares a reference type.",
                    Options =
                    [
                        new SaveExamQuestionOptionRequest { Text = "struct", IsCorrect = false },
                        new SaveExamQuestionOptionRequest { Text = "class", IsCorrect = true },
                        new SaveExamQuestionOptionRequest { Text = "enum", IsCorrect = false }
                    ]
                },
                new SaveExamQuestionRequest
                {
                    Type = "MultipleSelect",
                    Points = 3,
                    Text = "Select all value types in C#.",
                    Explanation = "int and bool are value types; string is a reference type.",
                    Options =
                    [
                        new SaveExamQuestionOptionRequest { Text = "int", IsCorrect = true },
                        new SaveExamQuestionOptionRequest { Text = "string", IsCorrect = false },
                        new SaveExamQuestionOptionRequest { Text = "bool", IsCorrect = true }
                    ]
                },
                new SaveExamQuestionRequest
                {
                    Type = "TrueFalse",
                    Points = 1,
                    Text = "ASP.NET Core runs cross-platform.",
                    Explanation = "ASP.NET Core runs on Windows, Linux, and macOS.",
                    Options =
                    [
                        new SaveExamQuestionOptionRequest { Text = "True", IsCorrect = true },
                        new SaveExamQuestionOptionRequest { Text = "False", IsCorrect = false }
                    ]
                },
                new SaveExamQuestionRequest
                {
                    Type = "ShortAnswer",
                    Points = 4,
                    Text = "What protocol does HTTPS use for transport security?",
                    Explanation = "HTTPS runs HTTP over TLS.",
                    AcceptedAnswers = ["TLS", "Transport Layer Security"],
                    IsCaseSensitive = false
                }
            ]
        };
    }

    [Fact]
    public async Task ExamAuthoring_EnforcesRolePermissionsOwnershipAndPublishingRules()
    {
        using var factory = new TestWebApplicationFactory();

        var instructorA = TestDbFactory.CreateUser("inst_a");
        var instructorB = TestDbFactory.CreateUser("inst_b");
        var admin = TestDbFactory.CreateUser("exam_admin");
        var student = TestDbFactory.CreateUser("exam_student");
        var community = TestDbFactory.CreateCommunity("Computer Science");
        var branch = TestDbFactory.CreateBranch(community.Id, "Backend");
        var course = new Course
        {
            Id = Guid.NewGuid(),
            AuthorId = instructorA.Id,
            CommunityId = community.Id,
            BranchId = branch.Id,
            Level = CourseLevel.Intermediate,
            Title = "ASP.NET Core APIs",
            Description = "Web API course",
            Status = CourseStatus.Published,
            CreatedAtUtc = DateTime.UtcNow
        };

        await factory.SeedAsync(async db =>
        {
            db.Users.AddRange(instructorA, instructorB, admin, student);
            db.Communities.Add(community);
            db.Branches.Add(branch);
            db.Courses.Add(course);
            await db.SaveChangesAsync();
        });

        using var client = factory.CreateClient();

        // 1. Guest cannot create, list my exams, or start attempts -> 401
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/exams", BuildValidExamRequest(community.Id))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/exams/my")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync($"/api/exams/{Guid.NewGuid()}/start", null)).StatusCode);

        // 2. Student cannot create or access authoring endpoints -> 403
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(student.Id, student.UserName!, IdentityRoleInitializer.StudentRole));
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.PostAsJsonAsync("/api/exams", BuildValidExamRequest(community.Id))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/exams/my")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/exams/manage")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/exams/attempts/all")).StatusCode);

        // 3. Instructor A creates a Draft exam (even if someone tries to pass forged fields, AuthorId = instructorA.Id)
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(instructorA.Id, instructorA.UserName!, IdentityRoleInitializer.InstructorRole));

        var createDraftResponse = await client.PostAsJsonAsync("/api/exams", new SaveExamRequest
        {
            CommunityId = community.Id,
            BranchId = branch.Id,
            CourseId = course.Id,
            Title = "Empty Draft Exam",
            Description = "Will add questions next",
            DurationMinutes = 25,
            Status = "Draft"
        });
        Assert.Equal(HttpStatusCode.Created, createDraftResponse.StatusCode);
        var draftExam = await createDraftResponse.Content.ReadFromJsonAsync<AuthorExamDetailResponse>();
        Assert.NotNull(draftExam);
        Assert.Equal(instructorA.Id, draftExam!.AuthorId);
        Assert.Equal("Draft", draftExam.Status);
        Assert.Equal(course.Id, draftExam.CourseId);

        // 4. Publishing an exam with 0 questions is rejected -> 400 BadRequest
        var invalidPublish = await client.PostAsync($"/api/exams/{draftExam.Id}/publish", null);
        Assert.Equal(HttpStatusCode.BadRequest, invalidPublish.StatusCode);

        // Cannot publish directly on create if invalid (PassingScore > TotalPoints)
        var invalidCreate = await client.PostAsJsonAsync(
            "/api/exams",
            BuildValidExamRequest(community.Id, status: "Published", passingScore: 999));
        Assert.Equal(HttpStatusCode.BadRequest, invalidCreate.StatusCode);

        // 5. Instructor A adds questions, updates a question, deletes an extra question, and publishes
        var q1Resp = await client.PostAsJsonAsync($"/api/exams/{draftExam.Id}/questions", new SaveExamQuestionRequest
        {
            Type = "TrueFalse",
            Points = 2,
            Text = "EF Core supports SQL Server.",
            Explanation = "EF Core has an official SqlServer provider.",
            Options =
            [
                new SaveExamQuestionOptionRequest { Text = "True", IsCorrect = true },
                new SaveExamQuestionOptionRequest { Text = "False", IsCorrect = false }
            ]
        });
        Assert.Equal(HttpStatusCode.Created, q1Resp.StatusCode);
        var q1 = await q1Resp.Content.ReadFromJsonAsync<AuthorExamQuestionResponse>();
        Assert.NotNull(q1);

        var q2Resp = await client.PostAsJsonAsync($"/api/exams/{draftExam.Id}/questions", new SaveExamQuestionRequest
        {
            Type = "ShortAnswer",
            Points = 3,
            Text = "Temporary question",
            AcceptedAnswers = ["temp"]
        });
        Assert.Equal(HttpStatusCode.Created, q2Resp.StatusCode);
        var q2 = await q2Resp.Content.ReadFromJsonAsync<AuthorExamQuestionResponse>();

        var updateQ1Resp = await client.PutAsJsonAsync($"/api/exams/{draftExam.Id}/questions/{q1!.Id}", new SaveExamQuestionRequest
        {
            Type = "TrueFalse",
            Points = 5,
            Text = "EF Core supports SQL Server and SQLite.",
            Explanation = "Updated explanation.",
            Options =
            [
                new SaveExamQuestionOptionRequest { Text = "True", IsCorrect = true },
                new SaveExamQuestionOptionRequest { Text = "False", IsCorrect = false }
            ]
        });
        Assert.Equal(HttpStatusCode.OK, updateQ1Resp.StatusCode);

        var deleteQ2Resp = await client.DeleteAsync($"/api/exams/{draftExam.Id}/questions/{q2!.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteQ2Resp.StatusCode);

        // Draft exam is NOT visible to Guest or Student yet
        client.DefaultRequestHeaders.Authorization = null;
        Assert.Empty((await client.GetFromJsonAsync<List<ExamSummaryResponse>>("/api/exams"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/exams/{draftExam.Id}")).StatusCode);

        // Instructor A sees it in /api/exams/my and publishes it
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(instructorA.Id, instructorA.UserName!, IdentityRoleInitializer.InstructorRole));
        var myExams = await client.GetFromJsonAsync<List<ExamSummaryResponse>>("/api/exams/my");
        Assert.Single(myExams!);
        Assert.Equal("Draft", myExams![0].Status);

        var publishResp = await client.PostAsync($"/api/exams/{draftExam.Id}/publish", null);
        Assert.Equal(HttpStatusCode.OK, publishResp.StatusCode);
        var published = await publishResp.Content.ReadFromJsonAsync<AuthorExamDetailResponse>();
        Assert.Equal("Published", published!.Status);
        Assert.Equal(5, published.TotalPoints);

        // 6. Instructor B CANNOT edit, delete, unpublish, add questions, or view attempts of Instructor A's exam -> 403
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(instructorB.Id, instructorB.UserName!, IdentityRoleInitializer.InstructorRole));

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/exams/{draftExam.Id}/manage")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.PutAsJsonAsync($"/api/exams/{draftExam.Id}", BuildValidExamRequest(community.Id))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync($"/api/exams/{draftExam.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/api/exams/{draftExam.Id}/unpublish", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/exams/{draftExam.Id}/attempts")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.PostAsJsonAsync($"/api/exams/{draftExam.Id}/questions", new SaveExamQuestionRequest
            {
                Type = "ShortAnswer",
                Points = 1,
                Text = "Unauthorized",
                AcceptedAnswers = ["x"]
            })).StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<List<ExamSummaryResponse>>("/api/exams/my"))!);

        // 7. Admin CAN create exams, view all exams (/manage), edit/unpublish/publish/delete any exam
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(admin.Id, admin.UserName!, IdentityRoleInitializer.AdminRole));

        var adminCreateResp = await client.PostAsJsonAsync(
            "/api/exams",
            BuildValidExamRequest(community.Id, title: "Admin Exam", status: "Published"));
        Assert.Equal(HttpStatusCode.Created, adminCreateResp.StatusCode);
        var adminExam = await adminCreateResp.Content.ReadFromJsonAsync<AuthorExamDetailResponse>();
        Assert.Equal(10, adminExam!.TotalPoints);

        var allManaged = await client.GetFromJsonAsync<List<ExamSummaryResponse>>("/api/exams/manage");
        Assert.Equal(2, allManaged!.Count);

        var adminEditInstructorExam = await client.PutAsJsonAsync(
            $"/api/exams/{draftExam.Id}",
            BuildValidExamRequest(community.Id, title: "Admin Edited Title", status: "Published"));
        Assert.Equal(HttpStatusCode.OK, adminEditInstructorExam.StatusCode);

        var adminUnpublish = await client.PostAsync($"/api/exams/{draftExam.Id}/unpublish", null);
        Assert.Equal(HttpStatusCode.OK, adminUnpublish.StatusCode);

        var adminDelete = await client.DeleteAsync($"/api/exams/{draftExam.Id}");
        Assert.Equal(HttpStatusCode.NoContent, adminDelete.StatusCode);

        // Deleted exam no longer appears in /api/exams or /api/exams/manage
        Assert.Single((await client.GetFromJsonAsync<List<ExamSummaryResponse>>("/api/exams/manage"))!);
        Assert.Single((await client.GetFromJsonAsync<List<ExamSummaryResponse>>("/api/exams"))!);
    }

    [Fact]
    public async Task QuestionGradingAnswerPrivacyVersioningAndAttemptLimits_WorkEndToEnd()
    {
        using var factory = new TestWebApplicationFactory();

        var instructor = TestDbFactory.CreateUser("grading_inst");
        var admin = TestDbFactory.CreateUser("grading_admin");
        var student = TestDbFactory.CreateUser("grading_student");
        var community = TestDbFactory.CreateCommunity("Engineering");

        await factory.SeedAsync(async db =>
        {
            db.Users.AddRange(instructor, admin, student);
            db.Communities.Add(community);
            await db.SaveChangesAsync();
        });

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(instructor.Id, instructor.UserName!, IdentityRoleInitializer.InstructorRole));

        // Exam 1: All 4 question types, MaxAttempts = 2, ShowCorrectAnswers = false
        var createResp = await client.PostAsJsonAsync(
            "/api/exams",
            BuildValidExamRequest(
                community.Id,
                title: "Mixed Types Exam",
                status: "Published",
                passingScore: 7,
                maxAttempts: 2,
                showResultsImmediately: true,
                showCorrectAnswers: false));
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var authoredExam = await createResp.Content.ReadFromJsonAsync<AuthorExamDetailResponse>();
        Assert.NotNull(authoredExam);
        Assert.Equal(10, authoredExam!.TotalPoints); // 2 + 3 + 1 + 4

        // Guest reads published exam -> NO answers or explanations leaked
        client.DefaultRequestHeaders.Authorization = null;
        var publicDetailRaw = await client.GetStringAsync($"/api/exams/{authoredExam.Id}");
        Assert.DoesNotContain("Transport Layer Security", publicDetailRaw);
        Assert.DoesNotContain("The 'class' keyword", publicDetailRaw);

        // Student starts attempt 1
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(student.Id, student.UserName!, IdentityRoleInitializer.StudentRole));

        var start1Resp = await client.PostAsync($"/api/exams/{authoredExam.Id}/start", null);
        Assert.Equal(HttpStatusCode.Created, start1Resp.StatusCode);
        var attempt1 = await start1Resp.Content.ReadFromJsonAsync<ExamAttemptDetailResponse>();
        Assert.NotNull(attempt1);
        Assert.Equal(10, attempt1!.MaxScore);

        var qMc = attempt1.Questions[0];
        var qMs = attempt1.Questions[1];
        var qTf = attempt1.Questions[2];
        var qSa = attempt1.Questions[3];

        // Student answers MC (+2), MS (+3), TF (wrong -> 0), SA ("tls" case-insensitive -> +4) = 9/10 -> Passed = true!
        var submit1Resp = await client.PostAsJsonAsync(
            $"/api/exams/attempts/{attempt1.AttemptId}/submit",
            new SubmitExamAttemptRequest
            {
                Answers =
                [
                    new SubmitExamAnswerItem
                    {
                        QuestionId = qMc.Id,
                        SelectedOptionId = qMc.Options.Single(o => o.Text == "class").Id
                    },
                    new SubmitExamAnswerItem
                    {
                        QuestionId = qMs.Id,
                        SelectedOptionIds = qMs.Options.Where(o => o.Text is "int" or "bool").Select(o => o.Id).ToList()
                    },
                    new SubmitExamAnswerItem
                    {
                        QuestionId = qTf.Id,
                        SelectedOptionId = qTf.Options.Single(o => o.Text == "False").Id
                    },
                    new SubmitExamAnswerItem
                    {
                        QuestionId = qSa.Id,
                        TextAnswer = "tls"
                    }
                ]
            });
        Assert.Equal(HttpStatusCode.OK, submit1Resp.StatusCode);
        var result1 = await submit1Resp.Content.ReadFromJsonAsync<ExamAttemptResultResponse>();
        Assert.NotNull(result1);
        Assert.Equal(9, result1!.Score);
        Assert.Equal(10, result1.MaxScore);
        Assert.Equal(90m, result1.Percentage);
        Assert.True(result1.Passed);
        Assert.True(result1.ResultsVisible);
        Assert.False(result1.CorrectAnswersVisible);

        // Correct answers & explanations are NOT leaked to student when ShowCorrectAnswers = false
        Assert.All(result1.Questions, q =>
        {
            Assert.Null(q.CorrectOptionId);
            Assert.Empty(q.CorrectOptionIds);
            Assert.Empty(q.AcceptedAnswers);
            Assert.Null(q.Explanation);
        });

        // Authoring user CAN inspect student's attempt result with full correct answers & explanations, and overview stats
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(instructor.Id, instructor.UserName!, IdentityRoleInitializer.InstructorRole));

        var authorViewResult = await client.GetFromJsonAsync<ExamAttemptResultResponse>(
            $"/api/exams/attempts/{attempt1.AttemptId}/result");
        Assert.True(authorViewResult!.CorrectAnswersVisible);
        Assert.NotNull(authorViewResult.Questions[0].CorrectOptionId);
        Assert.Contains("TLS", authorViewResult.Questions[3].AcceptedAnswers);
        Assert.NotNull(authorViewResult.Questions[0].Explanation);

        var overview = await client.GetFromJsonAsync<ExamAttemptsOverviewResponse>($"/api/exams/{authoredExam.Id}/attempts");
        Assert.Equal(1, overview!.SubmittedAttempts);
        Assert.Equal(9m, overview.AverageScore);
        Assert.Equal(100m, overview.PassRate);

        // Direct in-place question mutation is blocked once attempts exist -> 409 Conflict
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.PostAsJsonAsync($"/api/exams/{authoredExam.Id}/questions", new SaveExamQuestionRequest
            {
                Type = "ShortAnswer",
                Points = 1,
                Text = "Blocked?",
                AcceptedAnswers = ["yes"]
            })).StatusCode);

        // Updating via PUT /api/exams/{id} creates Version 2 while preserving Version 1 attempt & result
        var v2Request = BuildValidExamRequest(
            community.Id,
            title: "Mixed Types Exam v2",
            status: "Published",
            passingScore: 5,
            maxAttempts: 2,
            showResultsImmediately: true,
            showCorrectAnswers: true);
        var updateResp = await client.PutAsJsonAsync($"/api/exams/{authoredExam.Id}", v2Request);
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        var updatedExam = await updateResp.Content.ReadFromJsonAsync<AuthorExamDetailResponse>();
        Assert.Equal(2, updatedExam!.VersionNumber);

        // Create a second exam with ShowResultsImmediately = false to verify hidden results behavior
        var hiddenResultsCreateResp = await client.PostAsJsonAsync(
            "/api/exams",
            BuildValidExamRequest(
                community.Id,
                title: "Deferred Results Exam",
                status: "Published",
                passingScore: 5,
                maxAttempts: 2,
                showResultsImmediately: false,
                showCorrectAnswers: false));
        Assert.Equal(HttpStatusCode.Created, hiddenResultsCreateResp.StatusCode);
        var hiddenExam = await hiddenResultsCreateResp.Content.ReadFromJsonAsync<AuthorExamDetailResponse>();

        // Student's second attempt on authoredExam uses v2
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(student.Id, student.UserName!, IdentityRoleInitializer.StudentRole));

        var start2Resp = await client.PostAsync($"/api/exams/{authoredExam.Id}/start", null);
        Assert.Equal(HttpStatusCode.Created, start2Resp.StatusCode);
        var attempt2 = await start2Resp.Content.ReadFromJsonAsync<ExamAttemptDetailResponse>();
        Assert.Equal(2, attempt2!.VersionNumber);

        // Starting a 3rd attempt exceeds MaxAttempts = 2 -> 409 Conflict
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.PostAsync($"/api/exams/{authoredExam.Id}/start", null)).StatusCode);

        // Submit attempt on hiddenExam -> ResultsVisible = false hides score & answers from student
        var hiddenStartResp = await client.PostAsync($"/api/exams/{hiddenExam!.Id}/start", null);
        Assert.Equal(HttpStatusCode.Created, hiddenStartResp.StatusCode);
        var hiddenAttempt = await hiddenStartResp.Content.ReadFromJsonAsync<ExamAttemptDetailResponse>();

        var hiddenSubmitResp = await client.PostAsJsonAsync(
            $"/api/exams/attempts/{hiddenAttempt!.AttemptId}/submit",
            new SubmitExamAttemptRequest());
        Assert.Equal(HttpStatusCode.OK, hiddenSubmitResp.StatusCode);
        var hiddenSubmitResult = await hiddenSubmitResp.Content.ReadFromJsonAsync<ExamAttemptResultResponse>();
        Assert.False(hiddenSubmitResult!.ResultsVisible);
        Assert.Equal(0, hiddenSubmitResult.Score);
        Assert.Empty(hiddenSubmitResult.Questions);

        // Student reading hiddenAttempt result gets 403 ResultsHidden
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.GetAsync($"/api/exams/attempts/{hiddenAttempt.AttemptId}/result")).StatusCode);

        // Submit attempt2 on authoredExam v2 as well
        var submit2Resp = await client.PostAsJsonAsync(
            $"/api/exams/attempts/{attempt2.AttemptId}/submit",
            new SubmitExamAttemptRequest());
        Assert.Equal(HttpStatusCode.OK, submit2Resp.StatusCode);

        // Soft-deleting authoredExam preserves Student's attempt history!
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(admin.Id, admin.UserName!, IdentityRoleInitializer.AdminRole));
        var adminAttempts = await client.GetFromJsonAsync<List<ExamAuthorAttemptItemResponse>>("/api/exams/attempts/all");
        Assert.Equal(3, adminAttempts!.Count);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/exams/{authoredExam.Id}")).StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(student.Id, student.UserName!, IdentityRoleInitializer.StudentRole));
        var myAttemptsAfterDelete = await client.GetFromJsonAsync<List<MyExamAttemptResponse>>("/api/exams/attempts/my");
        Assert.Equal(3, myAttemptsAfterDelete!.Count);
        var attempt1History = myAttemptsAfterDelete.Single(a => a.AttemptId == attempt1.AttemptId);
        Assert.Equal(1, attempt1History.VersionNumber);
        Assert.Equal(9, attempt1History.Score);

        // hiddenAttempt in myAttempts has Score = null while ResultsVisible = false
        var hiddenAttemptHistory = myAttemptsAfterDelete.Single(a => a.AttemptId == hiddenAttempt.AttemptId);
        Assert.False(hiddenAttemptHistory.ResultsVisible);
        Assert.Null(hiddenAttemptHistory.Score);
    }

    [Fact]
    public async Task ScheduledExam_BlocksStartBeforeStartsAtAndAfterEndsAt()
    {
        using var factory = new TestWebApplicationFactory();

        var instructor = TestDbFactory.CreateUser("sched_inst");
        var student = TestDbFactory.CreateUser("sched_student");
        var community = TestDbFactory.CreateCommunity("Physics");

        await factory.SeedAsync(async db =>
        {
            db.Users.AddRange(instructor, student);
            db.Communities.Add(community);
            await db.SaveChangesAsync();
        });

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(instructor.Id, instructor.UserName!, IdentityRoleInitializer.InstructorRole));

        var futureExamResp = await client.PostAsJsonAsync(
            "/api/exams",
            BuildValidExamRequest(
                community.Id,
                title: "Future Exam",
                status: "Published",
                startsAtUtc: DateTime.UtcNow.AddHours(2),
                endsAtUtc: DateTime.UtcNow.AddHours(4)));
        Assert.Equal(HttpStatusCode.Created, futureExamResp.StatusCode);
        var futureExam = await futureExamResp.Content.ReadFromJsonAsync<AuthorExamDetailResponse>();

        var endedExamResp = await client.PostAsJsonAsync(
            "/api/exams",
            BuildValidExamRequest(
                community.Id,
                title: "Ended Exam",
                status: "Published",
                startsAtUtc: DateTime.UtcNow.AddHours(-4),
                endsAtUtc: DateTime.UtcNow.AddHours(-1)));
        Assert.Equal(HttpStatusCode.Created, endedExamResp.StatusCode);
        var endedExam = await endedExamResp.Content.ReadFromJsonAsync<AuthorExamDetailResponse>();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(student.Id, student.UserName!, IdentityRoleInitializer.StudentRole));

        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.PostAsync($"/api/exams/{futureExam!.Id}/start", null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.PostAsync($"/api/exams/{endedExam!.Id}/start", null)).StatusCode);
    }
}
