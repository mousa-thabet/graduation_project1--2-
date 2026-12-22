using System.Text.Json;
using graduation_project_backend.Data;
using graduation_project_backend.DTOs.Exam;
using graduation_project_backend.Models.Community;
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

public sealed class EducationalContentTransferTests
{
    [Fact]
    public async Task ExportAndImport_AcrossSeparateDatabasesWithDifferentGuids_WorksDryRunIdempotentAndWithExamApi()
    {
        var tempJsonPath = Path.Combine(Path.GetTempPath(), $"areatk-content-test-{Guid.NewGuid():N}.json");
        try
        {
            await using var sourceHarness = CreateHarness(Environments.Development);
            await using var targetHarness = CreateHarness(Environments.Production);
            const string testPassword = "TestOnlyPassword1!";

            // Seed source DB (with its own GUIDs)
            Guid sourceInstructorId;
            using (var scope = sourceHarness.Provider.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var rm = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
                var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                await IdentityRoleInitializer.InitializeAsync(rm);

                var srcInstructor = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = "src_instructor",
                    Email = "src_instructor@example.local",
                    DisplayName = "Source Instructor",
                    IsActive = true,
                    CreatedAtUtc = DateTime.UtcNow.AddDays(-60)
                };
                Assert.True((await um.CreateAsync(srcInstructor, testPassword)).Succeeded);
                Assert.True((await um.AddToRoleAsync(srcInstructor, IdentityRoleInitializer.InstructorRole)).Succeeded);
                sourceInstructorId = srcInstructor.Id;

                db.Communities.Add(new Community
                {
                    Id = Guid.NewGuid(),
                    NameAr = "التقنية والبرمجة",
                    NameEn = "Tech & Programming",
                    DescriptionAr = "مجتمع محلي",
                    DescriptionEn = "Local tech",
                    Color = "#2563EB",
                    IsGeneral = false,
                    IsActive = true,
                    CreatedAtUtc = DateTime.UtcNow.AddDays(-40)
                });
                await db.SaveChangesAsync();

                await DemoDataSeeder.SeedAsync(
                    db, um, rm,
                    scope.ServiceProvider.GetRequiredService<IHostEnvironment>(),
                    "DataSource=:memory:",
                    new DemoDataOptions { SeedEnabled = true },
                    NullLogger.Instance);
            }

            // Export from source DB -> JSON file
            ContentExportSummary exportSummary;
            using (var scope = sourceHarness.Provider.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                exportSummary = await EducationalContentTransferService.ExportAsync(db, tempJsonPath, NullLogger.Instance);
            }

            Assert.Equal(2, exportSummary.CommunitiesExported);
            Assert.Equal(16, exportSummary.BranchesExported);
            Assert.Equal(12, exportSummary.CoursesExported);
            Assert.Equal(52, exportSummary.LessonsExported);
            Assert.Equal(8, exportSummary.ExamsExported);
            Assert.Equal(8, exportSummary.ExamVersionsExported);
            Assert.Equal(80, exportSummary.QuestionsExported);
            Assert.True(exportSummary.OptionsExported > 0);

            // Ensure no user GUID, email, or credential property leaked into JSON
            var exportedJson = await File.ReadAllTextAsync(tempJsonPath);
            Assert.DoesNotContain(sourceInstructorId.ToString(), exportedJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("src_instructor", exportedJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("\"PasswordHash\"", exportedJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("\"AuthorId\"", exportedJson, StringComparison.OrdinalIgnoreCase);

            // Setup target "Production" DB with completely DIFFERENT GUIDs and an existing Tech community + overlapping branch
            Guid targetInstructorId;
            Guid targetStudentId;
            Guid targetTechCommunityId;
            Guid targetExistingBranchId;
            using (var scope = targetHarness.Provider.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var rm = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
                var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                await IdentityRoleInitializer.InitializeAsync(rm);

                var prodInstructor = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = "prod_instructor",
                    Email = "prod_instructor@example.local",
                    DisplayName = "Prod Instructor",
                    IsActive = true,
                    CreatedAtUtc = DateTime.UtcNow.AddDays(-90)
                };
                var prodStudent = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = "prod_student",
                    Email = "prod_student@example.local",
                    DisplayName = "Prod Student",
                    IsActive = true,
                    CreatedAtUtc = DateTime.UtcNow.AddDays(-50)
                };
                Assert.True((await um.CreateAsync(prodInstructor, testPassword)).Succeeded);
                Assert.True((await um.AddToRoleAsync(prodInstructor, IdentityRoleInitializer.InstructorRole)).Succeeded);
                Assert.True((await um.CreateAsync(prodStudent, testPassword)).Succeeded);
                Assert.True((await um.AddToRoleAsync(prodStudent, IdentityRoleInitializer.StudentRole)).Succeeded);

                targetInstructorId = prodInstructor.Id;
                targetStudentId = prodStudent.Id;

                var tech = new Community
                {
                    Id = Guid.NewGuid(),
                    NameAr = "التقنية والبرمجة",
                    NameEn = "Tech & Programming",
                    DescriptionAr = "وصف الإنتاج الأصلي",
                    DescriptionEn = "Original prod tech description",
                    Color = "#111827",
                    IsGeneral = false,
                    IsActive = true,
                    CreatedAtUtc = DateTime.UtcNow.AddDays(-80)
                };
                var existingBranch = new Branch
                {
                    Id = Guid.NewGuid(),
                    CommunityId = tech.Id,
                    NameAr = "هندسة البرمجيات",
                    NameEn = "Software Engineering",
                    DescriptionAr = "فرع إنتاجي قائم",
                    DescriptionEn = "Existing prod branch",
                    TagsJson = "[\"Prod\"]",
                    IsSystemDefined = true,
                    IsActive = true,
                    CreatedAtUtc = DateTime.UtcNow.AddDays(-70)
                };
                db.Communities.Add(tech);
                db.Branches.Add(existingBranch);
                await db.SaveChangesAsync();

                targetTechCommunityId = tech.Id;
                targetExistingBranchId = existingBranch.Id;
            }

            // 1. Production guard: non-dry-run without --confirm-production must throw
            using (var scope = targetHarness.Provider.CreateScope())
            {
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    EducationalContentTransferService.ImportFromFileAsync(
                        scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(),
                        scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
                        scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>(),
                        scope.ServiceProvider.GetRequiredService<IHostEnvironment>(),
                        tempJsonPath,
                        dryRun: false,
                        confirmProduction: false,
                        NullLogger.Instance));
            }

            // 2. Dry Run -> preview counts, ZERO writes
            using (var scope = targetHarness.Provider.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var drySummary = await EducationalContentTransferService.ImportFromFileAsync(
                    db,
                    scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
                    scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>(),
                    scope.ServiceProvider.GetRequiredService<IHostEnvironment>(),
                    tempJsonPath,
                    dryRun: true,
                    confirmProduction: false,
                    NullLogger.Instance);

                Assert.True(drySummary.DryRun);
                Assert.Equal(2, drySummary.CommunitiesCreated);
                Assert.Equal(15, drySummary.BranchesCreated);
                Assert.Equal(1, drySummary.BranchesSkipped);
                Assert.Equal(12, drySummary.CoursesCreated);
                Assert.Equal(52, drySummary.LessonsCreated);
                Assert.Equal(8, drySummary.ExamsCreated);
                Assert.Equal(80, drySummary.QuestionsCreated);

                Assert.Equal(1, await db.Communities.CountAsync());
                Assert.Equal(1, await db.Branches.CountAsync());
                Assert.Equal(0, await db.Courses.CountAsync());
                Assert.Equal(0, await db.Exams.CountAsync());
            }

            // 3. Real import with confirmProduction: true
            using (var scope = targetHarness.Provider.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var summary = await EducationalContentTransferService.ImportFromFileAsync(
                    db,
                    scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
                    scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>(),
                    scope.ServiceProvider.GetRequiredService<IHostEnvironment>(),
                    tempJsonPath,
                    dryRun: false,
                    confirmProduction: true,
                    NullLogger.Instance);

                Assert.Equal("prod_instructor", summary.AuthorUserName);
                Assert.Equal(2, summary.CommunitiesCreated);
                Assert.Equal(15, summary.BranchesCreated);
                Assert.Equal(1, summary.BranchesSkipped);
                Assert.Equal(12, summary.CoursesCreated);
                Assert.Equal(52, summary.LessonsCreated);
                Assert.Equal(8, summary.ExamsCreated);
                Assert.Equal(80, summary.QuestionsCreated);
            }

            // 4. Re-import -> strictly idempotent (0 new rows)
            using (var scope = targetHarness.Provider.CreateScope())
            {
                var second = await EducationalContentTransferService.ImportFromFileAsync(
                    scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(),
                    scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
                    scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>(),
                    scope.ServiceProvider.GetRequiredService<IHostEnvironment>(),
                    tempJsonPath,
                    dryRun: false,
                    confirmProduction: true,
                    NullLogger.Instance);

                Assert.Equal(0, second.CommunitiesCreated);
                Assert.Equal(2, second.CommunitiesSkipped);
                Assert.Equal(0, second.BranchesCreated);
                Assert.Equal(16, second.BranchesSkipped);
                Assert.Equal(0, second.CoursesCreated);
                Assert.Equal(12, second.CoursesSkipped);
                Assert.Equal(0, second.LessonsCreated);
                Assert.Equal(52, second.LessonsSkipped);
                Assert.Equal(0, second.ExamsCreated);
                Assert.Equal(8, second.ExamsSkipped);
                Assert.Equal(0, second.QuestionsCreated);
                Assert.Equal(0, second.OptionsCreated);
            }

            // 5. Verify existing data untouched, AuthorId mapped to targetInstructorId, and Exam API works end-to-end
            using (var scope = targetHarness.Provider.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var techAfter = await db.Communities.AsNoTracking().SingleAsync(c => c.Id == targetTechCommunityId);
                Assert.Equal("وصف الإنتاج الأصلي", techAfter.DescriptionAr);

                var branchAfter = await db.Branches.AsNoTracking().SingleAsync(b => b.Id == targetExistingBranchId);
                Assert.Equal("فرع إنتاجي قائم", branchAfter.DescriptionAr);

                Assert.All(await db.Courses.AsNoTracking().ToListAsync(), c => Assert.Equal(targetInstructorId, c.AuthorId));
                Assert.All(await db.Exams.AsNoTracking().ToListAsync(), e => Assert.Equal(targetInstructorId, e.AuthorId));

                var firstVersion = await db.ExamVersions
                    .Include(v => v.Questions)
                    .FirstAsync();

                var examService = new ExamService(db);
                var start = await examService.StartExamAttemptAsync(targetStudentId, firstVersion.ExamId);
                Assert.Equal(ExamStartStatus.Succeeded, start.Status);

                var submit = await examService.SubmitAttemptAsync(
                    targetStudentId,
                    start.Attempt!.AttemptId,
                    new SubmitExamAttemptRequest
                    {
                        Answers = firstVersion.Questions
                            .Select(q => new SubmitExamAnswerItem { QuestionId = q.Id, SelectedOptionId = q.CorrectOptionId })
                            .ToList()
                    });
                Assert.Equal(ExamSubmitStatus.Succeeded, submit.Status);
                Assert.Equal(firstVersion.TotalPoints, submit.Result!.Score);
            }
        }
        finally
        {
            if (File.Exists(tempJsonPath))
            {
                File.Delete(tempJsonPath);
            }
        }
    }

    [Fact]
    public async Task ImportAsync_RollsBackEntireTransaction_WhenParentCommunityMissing()
    {
        await using var harness = CreateHarness(Environments.Development);

        using (var setup = harness.Provider.CreateScope())
        {
            var rm = setup.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            var um = setup.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            await IdentityRoleInitializer.InitializeAsync(rm);

            var instructor = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = "rollback_instructor",
                Email = "rollback_instructor@example.local",
                DisplayName = "Rollback Instructor",
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };
            Assert.True((await um.CreateAsync(instructor, "TestOnlyPassword1!")).Succeeded);
            Assert.True((await um.AddToRoleAsync(instructor, IdentityRoleInitializer.InstructorRole)).Succeeded);
        }

        var brokenBundle = new EducationalContentBundle
        {
            SchemaVersion = 1,
            ExportedAtUtc = DateTime.UtcNow,
            Communities =
            [
                new ExportCommunity
                {
                    Key = "ok_comm",
                    NameAr = "مجتمع تجريبي",
                    NameEn = "Temp Community",
                    DescriptionAr = "وصف",
                    DescriptionEn = "Desc",
                    Color = "#000000"
                }
            ],
            Branches =
            [
                new ExportBranch
                {
                    Key = "broken_branch",
                    CommunityKey = "missing",
                    CommunityNameAr = "غير موجود",
                    CommunityNameEn = "Missing Community",
                    NameAr = "فرع فاشل",
                    NameEn = "Failing Branch",
                    DescriptionAr = "وصف",
                    DescriptionEn = "Desc"
                }
            ]
        };

        using (var run = harness.Provider.CreateScope())
        {
            var db = run.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                EducationalContentTransferService.ImportAsync(
                    db,
                    run.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
                    run.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>(),
                    run.ServiceProvider.GetRequiredService<IHostEnvironment>(),
                    brokenBundle,
                    dryRun: false,
                    confirmProduction: false,
                    NullLogger.Instance));

            // Transaction rolled back -> the community created earlier in the same import MUST NOT exist.
            Assert.Equal(0, await db.Communities.CountAsync());
            Assert.Equal(0, await db.Branches.CountAsync());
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
