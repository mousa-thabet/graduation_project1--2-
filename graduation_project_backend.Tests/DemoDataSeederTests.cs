using System.Text.Json;
using graduation_project_backend.Data;
using graduation_project_backend.DTOs.Exam;
using graduation_project_backend.Models.Community;
using graduation_project_backend.Models.Course;
using graduation_project_backend.Models.Exam;
using graduation_project_backend.Models.User;
using graduation_project_backend.Services;
using graduation_project_backend.Services.Interfaces;
using graduation_project_backend.Services.Seeding;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace graduation_project_backend.Tests;

public sealed class DemoDataSeederTests
{
    [Theory]
    [InlineData(new[] { "--seed-demo" }, true)]
    [InlineData(new[] { "--SEED-DEMO" }, true)]
    [InlineData(new[] { "--urls", "http://localhost:5190", "--seed-demo" }, true)]
    [InlineData(new[] { " --seed-demo " }, true)]
    [InlineData(new[] { "--healthcheck" }, false)]
    [InlineData(new[] { "seed-demo" }, false)]
    [InlineData(new string[0], false)]
    public void ShouldRunSeedDemo_DetectsExplicitSeedFlag(string[] args, bool expected)
    {
        Assert.Equal(expected, DemoDataSeeder.ShouldRunSeedDemo(args));
    }

    [Fact]
    public void Program_ChecksSeedDemoFlag_BeforeInitializersAndHttpPipeline()
    {
        var programPath = Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..",
            "graduation_project_backend",
            "Program.cs");

        Assert.True(File.Exists(programPath), $"Expected Program.cs at {programPath}");
        var content = File.ReadAllText(programPath);

        var buildIndex = content.IndexOf("var app = builder.Build();", StringComparison.Ordinal);
        var seedCheckIndex = content.IndexOf("DemoDataSeeder.ShouldRunSeedDemo", StringComparison.Ordinal);
        var seedGuardIndex = content.IndexOf("DemoDataSeeder.EnsureSafeEnvironmentAndConnection", StringComparison.Ordinal);
        var roleInitIndex = content.IndexOf("IdentityRoleInitializer.InitializeAsync", StringComparison.Ordinal);
        var bootstrapAdminIndex = content.IndexOf("BootstrapAdminInitializer.InitializeAsync", StringComparison.Ordinal);
        var appRunIndex = content.IndexOf("app.Run();", StringComparison.Ordinal);

        Assert.True(buildIndex > 0);
        Assert.True(seedCheckIndex > buildIndex);
        Assert.True(seedGuardIndex > seedCheckIndex);
        Assert.True(seedGuardIndex < roleInitIndex);
        Assert.True(seedGuardIndex < bootstrapAdminIndex);
        Assert.True(seedCheckIndex < appRunIndex);
    }

    [Fact]
    public async Task SeedAsync_Throws_InProductionEnvironment()
    {
        await using var harness = CreateHarness(Environments.Production);
        var env = harness.Provider.GetRequiredService<IHostEnvironment>();
        using var scope = harness.Provider.CreateScope();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DemoDataSeeder.SeedAsync(
                scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(),
                scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
                scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>(),
                env,
                "Server=(localdb)\\MSSQLLocalDB;Database=AreaTkDb;Trusted_Connection=True;",
                new DemoDataOptions { SeedEnabled = true },
                NullLogger.Instance));
    }

    [Theory]
    [InlineData("Server=db12345.public.databaseasp.net;Database=db;User Id=u;Password=p;")]
    [InlineData("Server=site115774.siteasp.net;Database=db;User Id=u;Password=p;")]
    [InlineData("Server=areatk-api.runasp.net;Database=db;User Id=u;Password=p;")]
    [InlineData("Server=myserver.database.windows.net;Database=db;User Id=u;Password=p;")]
    [InlineData("Server=46.4.165.213,1433;Database=db;User Id=u;Password=p;")]
    [InlineData("Server=prod-sql.monsterasp.net;Database=db;User Id=u;Password=p;")]
    [InlineData("")]
    public async Task SeedAsync_Throws_ForNonLocalOrBlockedConnectionStrings(string connectionString)
    {
        await using var harness = CreateHarness(Environments.Development);
        var env = harness.Provider.GetRequiredService<IHostEnvironment>();
        using var scope = harness.Provider.CreateScope();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DemoDataSeeder.SeedAsync(
                scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(),
                scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
                scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>(),
                env,
                connectionString,
                new DemoDataOptions { SeedEnabled = true },
                NullLogger.Instance));
    }

    [Theory]
    [InlineData("Server=(localdb)\\MSSQLLocalDB;Database=AreaTkDb;Trusted_Connection=True;")]
    [InlineData("Server=localhost;Database=AreaTkDb;Trusted_Connection=True;")]
    [InlineData("Server=127.0.0.1,1433;Database=AreaTkDb;Trusted_Connection=True;")]
    [InlineData("DataSource=:memory:")]
    public void IsAllowedLocalConnectionString_AllowsLocalHosts(string connectionString)
    {
        Assert.True(DemoDataSeeder.IsAllowedLocalConnectionString(connectionString));
    }

    [Fact]
    public async Task SeedAsync_Throws_WhenNoExistingInstructorOrAdminExists()
    {
        await using var harness = CreateHarness(Environments.Development);
        var env = harness.Provider.GetRequiredService<IHostEnvironment>();
        using var scope = harness.Provider.CreateScope();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DemoDataSeeder.SeedAsync(
                scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(),
                scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
                scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>(),
                env,
                "DataSource=:memory:",
                new DemoDataOptions { SeedEnabled = true },
                NullLogger.Instance));
    }

    [Fact]
    public async Task SeedAsync_AddsEducationalContent_IsIdempotent_PreservesExistingData_AndWorksWithExamApi()
    {
        await using var harness = CreateHarness(Environments.Development);
        var env = harness.Provider.GetRequiredService<IHostEnvironment>();
        const string testPassword = "TestOnlyPassword1!";

        Guid instructorId;
        Guid studentId;
        Guid existingTechCommunityId;
        Guid existingBranchId;
        Guid existingCourseId;
        Guid existingEnrollmentId;
        Guid existingExamId;
        Guid existingAttemptId;
        int initialUsersCount;

        using (var setupScope = harness.Provider.CreateScope())
        {
            var db = setupScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var roleManager = setupScope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            var userManager = setupScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            await IdentityRoleInitializer.InitializeAsync(roleManager);

            var existingInstructor = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = "existing_instructor",
                Email = "existing_instructor@example.local",
                DisplayName = "Existing Instructor",
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow.AddDays(-80)
            };
            var existingStudent = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = "existing_student",
                Email = "existing_student@example.local",
                DisplayName = "Existing Student",
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow.AddDays(-60)
            };

            Assert.True((await userManager.CreateAsync(existingInstructor, testPassword)).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(existingInstructor, IdentityRoleInitializer.InstructorRole)).Succeeded);
            Assert.True((await userManager.CreateAsync(existingStudent, testPassword)).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(existingStudent, IdentityRoleInitializer.StudentRole)).Succeeded);

            instructorId = existingInstructor.Id;
            studentId = existingStudent.Id;
            initialUsersCount = await db.Users.CountAsync();

            var techCommunity = new Community
            {
                Id = Guid.NewGuid(),
                NameAr = "التقنية والبرمجة",
                NameEn = "Tech & Programming",
                DescriptionAr = "مجتمع قائم يجب عدم تعديله.",
                DescriptionEn = "Existing community that must stay untouched.",
                Color = "#2563EB",
                IsGeneral = false,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow.AddDays(-50)
            };
            var existingBranch = new Branch
            {
                Id = Guid.NewGuid(),
                CommunityId = techCommunity.Id,
                NameAr = "هندسة البرمجيات", // Intentionally overlaps with a seeder branch to test non-duplication
                NameEn = "Software Engineering",
                DescriptionAr = "وصف أصلي يجب أن يبقى كما هو.",
                DescriptionEn = "Original description that must stay unchanged.",
                TagsJson = "[\"Original\"]",
                IsSystemDefined = true,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow.AddDays(-49)
            };
            var existingCourse = new Course
            {
                Id = Guid.NewGuid(),
                AuthorId = instructorId,
                CommunityId = techCommunity.Id,
                BranchId = existingBranch.Id,
                Level = CourseLevel.Beginner,
                Title = "Existing Course",
                Description = "Must not be touched",
                Status = CourseStatus.Published,
                CreatedAtUtc = DateTime.UtcNow.AddDays(-40),
                PublishedAtUtc = DateTime.UtcNow.AddDays(-39)
            };
            var existingEnrollment = new CourseEnrollment
            {
                Id = Guid.NewGuid(),
                CourseId = existingCourse.Id,
                UserId = studentId,
                EnrolledAtUtc = DateTime.UtcNow.AddDays(-30)
            };
            var existingExam = new Exam
            {
                Id = Guid.NewGuid(),
                AuthorId = instructorId,
                CommunityId = techCommunity.Id,
                BranchId = existingBranch.Id,
                CourseId = existingCourse.Id,
                Status = ExamStatus.Published,
                ShowResultsImmediately = true,
                ShowCorrectAnswers = true,
                CreatedAtUtc = DateTime.UtcNow.AddDays(-25),
                PublishedAtUtc = DateTime.UtcNow.AddDays(-24)
            };
            var existingVersion = new ExamVersion
            {
                Id = Guid.NewGuid(),
                ExamId = existingExam.Id,
                VersionNumber = 1,
                Title = "Existing Exam",
                Description = "Existing exam description",
                DurationMinutes = 15,
                TotalPoints = 1,
                PassingScore = 1,
                CreatedAtUtc = DateTime.UtcNow.AddDays(-25)
            };
            var existingAttempt = new ExamAttempt
            {
                Id = Guid.NewGuid(),
                ExamId = existingExam.Id,
                ExamVersionId = existingVersion.Id,
                UserId = studentId,
                StartedAtUtc = DateTime.UtcNow.AddDays(-10),
                SubmittedAtUtc = DateTime.UtcNow.AddDays(-10).AddMinutes(10),
                Score = 1,
                MaxScore = 1,
                PassingScore = 1,
                TotalQuestions = 1
            };

            db.Communities.Add(techCommunity);
            db.Branches.Add(existingBranch);
            db.Courses.Add(existingCourse);
            db.CourseEnrollments.Add(existingEnrollment);
            db.Exams.Add(existingExam);
            db.ExamVersions.Add(existingVersion);
            db.ExamAttempts.Add(existingAttempt);
            await db.SaveChangesAsync();

            existingTechCommunityId = techCommunity.Id;
            existingBranchId = existingBranch.Id;
            existingCourseId = existingCourse.Id;
            existingEnrollmentId = existingEnrollment.Id;
            existingExamId = existingExam.Id;
            existingAttemptId = existingAttempt.Id;
        }

        // First run
        DemoSeedSummary firstRun;
        using (var run1 = harness.Provider.CreateScope())
        {
            firstRun = await DemoDataSeeder.SeedAsync(
                run1.ServiceProvider.GetRequiredService<ApplicationDbContext>(),
                run1.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
                run1.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>(),
                env,
                "DataSource=:memory:",
                new DemoDataOptions { SeedEnabled = true },
                NullLogger.Instance);
        }

        Assert.Equal("existing_instructor", firstRun.AuthorUserName);
        Assert.True(firstRun.TechCommunityFound);
        Assert.Equal(2, firstRun.CommunitiesCreated);
        Assert.Equal(15, firstRun.BranchesCreated); // 6 Backend + 6 Frontend + 3 new on Tech ("هندسة البرمجيات" skipped)
        Assert.Equal(1, firstRun.BranchesSkipped);
        Assert.Equal(12, firstRun.CoursesCreated);
        Assert.True(firstRun.LessonsCreated >= 48);
        Assert.Equal(8, firstRun.ExamsCreated);
        Assert.Equal(80, firstRun.QuestionsCreated);

        // Second run -> strictly idempotent
        DemoSeedSummary secondRun;
        using (var run2 = harness.Provider.CreateScope())
        {
            secondRun = await DemoDataSeeder.SeedAsync(
                run2.ServiceProvider.GetRequiredService<ApplicationDbContext>(),
                run2.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
                run2.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>(),
                env,
                "DataSource=:memory:",
                new DemoDataOptions { SeedEnabled = true },
                NullLogger.Instance);
        }

        Assert.Equal(0, secondRun.CommunitiesCreated);
        Assert.Equal(2, secondRun.CommunitiesSkipped);
        Assert.Equal(0, secondRun.BranchesCreated);
        Assert.Equal(16, secondRun.BranchesSkipped);
        Assert.Equal(0, secondRun.CoursesCreated);
        Assert.Equal(12, secondRun.CoursesSkipped);
        Assert.Equal(0, secondRun.LessonsCreated);
        Assert.Equal(firstRun.LessonsCreated, secondRun.LessonsSkipped);
        Assert.Equal(0, secondRun.ExamsCreated);
        Assert.Equal(8, secondRun.ExamsSkipped);
        Assert.Equal(0, secondRun.QuestionsCreated);
        Assert.Equal(0, secondRun.OptionsCreated);

        // Verify preservation, relations, and real ExamService start/submit grading compatibility.
        using (var verify = harness.Provider.CreateScope())
        {
            var db = verify.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.Equal(initialUsersCount, await db.Users.CountAsync());

            var techAfter = await db.Communities.AsNoTracking().SingleAsync(c => c.Id == existingTechCommunityId);
            Assert.Equal("التقنية والبرمجة", techAfter.NameAr);
            Assert.Equal("مجتمع قائم يجب عدم تعديله.", techAfter.DescriptionAr);

            var branchAfter = await db.Branches.AsNoTracking().SingleAsync(b => b.Id == existingBranchId);
            Assert.Equal("وصف أصلي يجب أن يبقى كما هو.", branchAfter.DescriptionAr);

            Assert.True(await db.Courses.AnyAsync(c => c.Id == existingCourseId && c.Title == "Existing Course"));
            Assert.True(await db.CourseEnrollments.AnyAsync(e => e.Id == existingEnrollmentId));
            Assert.True(await db.Exams.AnyAsync(e => e.Id == existingExamId));
            Assert.True(await db.ExamAttempts.AnyAsync(a => a.Id == existingAttemptId && a.Score == 1));

            // Every seeded exam must have >= 10 questions (MCQ + TrueFalse) with valid CorrectOptionId.
            var seededVersions = await db.ExamVersions
                .Include(v => v.Exam)
                .Include(v => v.Questions)
                    .ThenInclude(q => q.Options)
                .Where(v => v.ExamId != existingExamId)
                .ToListAsync();

            Assert.Equal(8, seededVersions.Count);
            foreach (var version in seededVersions)
            {
                Assert.Equal(ExamStatus.Published, version.Exam.Status);
                Assert.NotNull(version.Exam.CourseId);
                Assert.NotNull(version.Exam.BranchId);
                Assert.Equal(instructorId, version.Exam.AuthorId);
                Assert.True(version.Questions.Count >= 10);
                Assert.Contains(version.Questions, q => q.Type == ExamQuestionType.MultipleChoice);
                Assert.Contains(version.Questions, q => q.Type == ExamQuestionType.TrueFalse);
                Assert.Equal(version.Questions.Sum(q => q.Points), version.TotalPoints);

                foreach (var q in version.Questions)
                {
                    Assert.NotNull(q.CorrectOptionId);
                    Assert.Contains(q.Options, o => o.Id == q.CorrectOptionId && o.IsCorrect);
                }
            }

            // Start & submit a seeded exam through the real ExamService API logic.
            var examService = new ExamService(db);
            var targetVersion = seededVersions.First();
            var startResult = await examService.StartExamAttemptAsync(studentId, targetVersion.ExamId);
            Assert.Equal(ExamStartStatus.Succeeded, startResult.Status);
            Assert.NotNull(startResult.Attempt);

            var answers = targetVersion.Questions
                .Select(q => new SubmitExamAnswerItem
                {
                    QuestionId = q.Id,
                    SelectedOptionId = q.CorrectOptionId
                })
                .ToList();

            var submitResult = await examService.SubmitAttemptAsync(
                studentId,
                startResult.Attempt!.AttemptId,
                new SubmitExamAttemptRequest { Answers = answers });

            Assert.Equal(ExamSubmitStatus.Succeeded, submitResult.Status);
            Assert.Equal(targetVersion.TotalPoints, submitResult.Result!.Score);
            Assert.Equal(targetVersion.TotalPoints, submitResult.Result.MaxScore);
        }
    }

    private static SeederTestHarness CreateHarness(string environmentName)
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        connection.CreateFunction<string?, int?>("LEN", value => value?.Length, isDeterministic: true);
        connection.CreateFunction<string?, int>("ISJSON", value =>
        {
            if (string.IsNullOrWhiteSpace(value)) return 0;
            try
            {
                using var _ = JsonDocument.Parse(value);
                return 1;
            }
            catch (JsonException)
            {
                return 0;
            }
        }, isDeterministic: true);

        var services = new ServiceCollection();
        services.AddSingleton<IHostEnvironment>(new FakeHostEnvironment(environmentName));
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
        services
            .AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        var provider = services.BuildServiceProvider();
        using (var scope = provider.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureCreated();
        }

        return new SeederTestHarness(connection, provider);
    }

    private sealed class SeederTestHarness(SqliteConnection connection, ServiceProvider provider) : IAsyncDisposable
    {
        public ServiceProvider Provider { get; } = provider;

        public async ValueTask DisposeAsync()
        {
            await Provider.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    private sealed class FakeHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "AreaTk.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
