using System.Text.Json;
using System.Text.RegularExpressions;
using graduation_project_backend.Data;
using graduation_project_backend.Models.Badge;
using graduation_project_backend.Models.Community;
using graduation_project_backend.Models.Course;
using graduation_project_backend.Models.Exam;
using graduation_project_backend.Models.Profile;
using graduation_project_backend.Models.User;
using graduation_project_backend.Services;
using graduation_project_backend.Services.Seeding;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace graduation_project_backend.Tests;

public sealed class DemoEngagementSeederTests
{
    private const string LocalConn = "Data Source=:memory:";

    private static (ServiceProvider Provider, SqliteConnection Connection) CreateSqliteServices()
    {
        var connection = new SqliteConnection(LocalConn);
        connection.Open();
        connection.CreateFunction<string?, int>("LEN", value => value?.Length ?? 0);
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
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        var provider = services.BuildServiceProvider();
        using (var scope = provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Database.EnsureCreated();
        }

        return (provider, connection);
    }

    private static async Task SeedMinimalEducationalContentAsync(ApplicationDbContext db, Guid authorId)
    {
        var now = DateTime.UtcNow;
        var backend = new Community
        {
            Id = Guid.NewGuid(),
            NameAr = "تطوير الخلفية",
            NameEn = "Backend Development",
            DescriptionAr = "desc",
            DescriptionEn = "desc",
            Color = "#0EA5E9",
            IsActive = true,
            CreatedAtUtc = now
        };
        var frontend = new Community
        {
            Id = Guid.NewGuid(),
            NameAr = "تطوير الواجهات",
            NameEn = "Frontend Development",
            DescriptionAr = "desc",
            DescriptionEn = "desc",
            Color = "#8B5CF6",
            IsActive = true,
            CreatedAtUtc = now
        };
        var b1 = new Branch
        {
            Id = Guid.NewGuid(),
            CommunityId = backend.Id,
            NameAr = "أساسيات ASP.NET Core",
            NameEn = "ASP.NET Core Basics",
            DescriptionAr = "desc",
            DescriptionEn = "desc",
            TagsJson = "[]",
            IsActive = true,
            CreatedAtUtc = now
        };
        var b2 = new Branch
        {
            Id = Guid.NewGuid(),
            CommunityId = frontend.Id,
            NameAr = "أساسيات React",
            NameEn = "React Basics",
            DescriptionAr = "desc",
            DescriptionEn = "desc",
            TagsJson = "[]",
            IsActive = true,
            CreatedAtUtc = now
        };
        db.Communities.AddRange(backend, frontend);
        db.Branches.AddRange(b1, b2);

        var course = new Course
        {
            Id = Guid.NewGuid(),
            CommunityId = backend.Id,
            BranchId = b1.Id,
            AuthorId = authorId,
            Title = "دورة أساسيات ASP.NET Core",
            Description = "Course desc",
            Level = CourseLevel.Beginner,
            Status = CourseStatus.Published,
            CreatedAtUtc = now
        };
        course.Lessons.Add(new CourseLesson
        {
            Id = Guid.NewGuid(),
            CourseId = course.Id,
            Title = "الدرس الأول",
            DurationMinutes = 15,
            Notes = "",
            SortOrder = 1
        });
        course.Lessons.Add(new CourseLesson
        {
            Id = Guid.NewGuid(),
            CourseId = course.Id,
            Title = "الدرس الثاني",
            DurationMinutes = 20,
            Notes = "",
            SortOrder = 2
        });
        db.Courses.Add(course);

        var exam = new Exam
        {
            Id = Guid.NewGuid(),
            CommunityId = backend.Id,
            BranchId = b1.Id,
            AuthorId = authorId,
            Status = ExamStatus.Published,
            CreatedAtUtc = now
        };
        var version = new ExamVersion
        {
            Id = Guid.NewGuid(),
            ExamId = exam.Id,
            VersionNumber = 1,
            Title = "اختبار أساسيات Backend",
            Description = "Exam desc",
            DurationMinutes = 15,
            TotalPoints = 1,
            PassingScore = 1,
            CreatedAtUtc = now
        };
        var q = new ExamQuestion
        {
            Id = Guid.NewGuid(),
            ExamVersionId = version.Id,
            DisplayOrder = 1,
            Type = ExamQuestionType.MultipleChoice,
            Points = 1,
            Text = "ما هو ASP.NET Core؟"
        };
        var opt1 = new ExamQuestionOption
        {
            Id = Guid.NewGuid(),
            ExamQuestionId = q.Id,
            DisplayOrder = 1,
            Text = "إطار عمل ويب",
            IsCorrect = true
        };
        var opt2 = new ExamQuestionOption
        {
            Id = Guid.NewGuid(),
            ExamQuestionId = q.Id,
            DisplayOrder = 2,
            Text = "نظام تشغيل",
            IsCorrect = false
        };
        q.Options.Add(opt1);
        q.Options.Add(opt2);
        version.Questions.Add(q);
        exam.Versions.Add(version);
        db.Exams.Add(exam);

        await db.SaveChangesAsync();
    }

    private static string CreateTempFilePath(string name) =>
        Path.Combine(Path.GetTempPath(), $"areatk-test-{Guid.NewGuid():N}-{name}");

    [Fact]
    public void UserSpecs_Contain10Students_3Instructors_ZeroAdmins_AndNaturalArabicNames()
    {
        Assert.Equal(13, DemoEngagementSeeder.Users.Count);
        Assert.Equal(10, DemoEngagementSeeder.Users.Count(u => u.Role == IdentityRoleInitializer.StudentRole));
        Assert.Equal(3, DemoEngagementSeeder.Users.Count(u => u.Role == IdentityRoleInitializer.InstructorRole));
        Assert.Equal(0, DemoEngagementSeeder.Users.Count(u => u.Role == IdentityRoleInitializer.AdminRole));

        foreach (var spec in DemoEngagementSeeder.Users)
        {
            Assert.DoesNotContain("Demo Student", spec.DisplayName, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Demo Instructor", spec.DisplayName, StringComparison.OrdinalIgnoreCase);
            Assert.False(string.IsNullOrWhiteSpace(spec.DisplayName));
        }

        Assert.Equal(13, DemoEngagementSeeder.Users.Select(u => u.UserName).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(13, DemoEngagementSeeder.Users.Select(u => u.Email).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public async Task SeedAsync_DryRun_DoesNotWriteUsersOrCredentials()
    {
        var (provider, connection) = CreateSqliteServices();
        await using var _conn = connection;
        await using var _prov = provider;

        var credsPath = CreateTempFilePath("creds.json");
        try
        {
            using var scope = provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var rm = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

            var owner = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = "catalog.owner",
                Email = "catalog.owner@example.com",
                DisplayName = "Catalog Owner",
                CreatedAtUtc = DateTime.UtcNow,
                IsActive = true
            };
            Assert.True((await um.CreateAsync(owner, "StrongPass!2026")).Succeeded);
            await SeedMinimalEducationalContentAsync(db, owner.Id);

            var summary = await DemoEngagementSeeder.SeedAsync(
                db, um, rm,
                new FakeHostEnvironment(Environments.Development),
                LocalConn,
                dryRun: true,
                credsPath,
                NullLogger.Instance);

            Assert.True(summary.DryRun);
            Assert.Equal(13, summary.UsersCreated.Count);
            Assert.Equal(26, summary.ProfilesCreated);
            Assert.True(summary.CommunityMembershipsCreated > 0);
            Assert.True(summary.BranchMembershipsCreated > 0);
            Assert.Equal(5, summary.BadgeGrantsCreated);
            Assert.Equal(3, summary.BadgeExperiencesCreated);
            Assert.Equal(22, summary.PostsCreated);
            Assert.Equal(40, summary.CommentsCreated);
            Assert.Equal(75, summary.PostLikesCreated);
            Assert.Equal(20, summary.PostSavesCreated);
            Assert.Equal(25, summary.CommentLikesCreated);
            Assert.True(summary.CourseEnrollmentsCreated > 0);
            Assert.True(summary.LessonProgressCreated > 0);
            Assert.True(summary.ExamAttemptsCreated > 0);
            Assert.Equal(summary.ExamAttemptsCreated, summary.ExamAnswersCreated);
            Assert.Equal(1, await db.Users.CountAsync()); // Only the pre-existing owner
            Assert.False(File.Exists(credsPath));
        }
        finally
        {
            if (File.Exists(credsPath)) File.Delete(credsPath);
        }
    }

    [Fact]
    public async Task SeedAsync_IsIdempotent_GeneratesUniqueStrongPasswords_AndNeverModifiesExistingUsers()
    {
        var (provider, connection) = CreateSqliteServices();
        await using var _conn = connection;
        await using var _prov = provider;

        var credsPath = CreateTempFilePath("creds.json");
        try
        {
            using var scope = provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var rm = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

            await IdentityRoleInitializer.InitializeAsync(rm);

            // Existing real Admin user that must never be touched.
            var existingAdmin = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = "real.admin",
                Email = "real.admin@example.com",
                DisplayName = "Real Admin",
                CreatedAtUtc = DateTime.UtcNow,
                IsActive = true
            };
            Assert.True((await um.CreateAsync(existingAdmin, "StrongPass!2026")).Succeeded);
            Assert.True((await um.AddToRoleAsync(existingAdmin, IdentityRoleInitializer.AdminRole)).Succeeded);
            var originalHash = existingAdmin.PasswordHash;

            await SeedMinimalEducationalContentAsync(db, existingAdmin.Id);

            // First run
            var first = await DemoEngagementSeeder.SeedAsync(
                db, um, rm,
                new FakeHostEnvironment(Environments.Development),
                LocalConn,
                dryRun: false,
                credsPath,
                NullLogger.Instance);

            Assert.Equal(13, first.UsersCreated.Count);
            Assert.Empty(first.UsersSkipped);
            Assert.Equal(26, first.ProfilesCreated);
            Assert.Equal(5, first.BadgeGrantsCreated);
            Assert.Equal(3, first.BadgeExperiencesCreated);
            Assert.Equal(22, first.PostsCreated);
            Assert.Equal(40, first.CommentsCreated);
            Assert.Equal(75, first.PostLikesCreated);
            Assert.Equal(20, first.PostSavesCreated);
            Assert.Equal(25, first.CommentLikesCreated);
            Assert.True(first.CourseEnrollmentsCreated > 0);
            Assert.True(first.LessonProgressCreated > 0);
            Assert.True(first.ExamAttemptsCreated > 0);
            Assert.Equal(first.ExamAttemptsCreated, first.ExamAnswersCreated);

            // Verify ExamAttempt scores are within [0, MaxScore] and answers match ExamVersion
            var attempts = await db.ExamAttempts.Include(a => a.Answers).ToListAsync();
            Assert.All(attempts, a =>
            {
                Assert.True(a.Score.HasValue && a.Score.Value >= 0 && a.Score.Value <= a.MaxScore);
                Assert.Equal(a.TotalQuestions, a.Answers.Count);
                Assert.All(a.Answers, ans => Assert.Equal(a.ExamVersionId, ans.ExamVersionId));
            });

            // Verify credentials file contains 13 unique strong passwords
            Assert.True(File.Exists(credsPath));
            var creds = JsonSerializer.Deserialize<List<GeneratedCredentialEntry>>(
                await File.ReadAllTextAsync(credsPath),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
            Assert.Equal(13, creds.Count);
            Assert.Equal(13, creds.Select(c => c.Password).Distinct(StringComparer.Ordinal).Count());
            Assert.All(creds, c => Assert.True(c.Password.Length >= 20));

            // DryRun after seeding reports 0 created and skips everything
            var dryAfter = await DemoEngagementSeeder.SeedAsync(
                db, um, rm,
                new FakeHostEnvironment(Environments.Development),
                LocalConn,
                dryRun: true,
                credsPath,
                NullLogger.Instance);
            Assert.Empty(dryAfter.UsersCreated);
            Assert.Equal(13, dryAfter.UsersSkipped.Count);
            Assert.Equal(0, dryAfter.PostsCreated);
            Assert.Equal(22, dryAfter.PostsSkipped);
            Assert.Equal(0, dryAfter.CommentsCreated);
            Assert.Equal(40, dryAfter.CommentsSkipped);
            Assert.Equal(0, dryAfter.BadgeGrantsCreated);
            Assert.Equal(5, dryAfter.BadgeGrantsSkipped);
            Assert.Equal(0, dryAfter.ExamAttemptsCreated);
            Assert.Equal(0, dryAfter.ExamAnswersCreated);

            // Second run (idempotency)
            var second = await DemoEngagementSeeder.SeedAsync(
                db, um, rm,
                new FakeHostEnvironment(Environments.Development),
                LocalConn,
                dryRun: false,
                credsPath,
                NullLogger.Instance);

            Assert.Empty(second.UsersCreated);
            Assert.Equal(13, second.UsersSkipped.Count);
            Assert.Equal(0, second.CommunityMembershipsCreated);
            Assert.Equal(0, second.BranchMembershipsCreated);
            Assert.Equal(0, second.BadgeGrantsCreated);
            Assert.Equal(0, second.PostsCreated);
            Assert.Equal(0, second.CommentsCreated);
            Assert.Equal(0, second.PostLikesCreated);
            Assert.Equal(0, second.PostSavesCreated);
            Assert.Equal(0, second.CommentLikesCreated);
            Assert.Equal(0, second.CourseEnrollmentsCreated);
            Assert.Equal(0, second.LessonProgressCreated);
            Assert.Equal(0, second.ExamAttemptsCreated);

            // Existing admin untouched & still the only admin
            var reloadedAdmin = await um.FindByNameAsync("real.admin");
            Assert.NotNull(reloadedAdmin);
            Assert.Equal(originalHash, reloadedAdmin!.PasswordHash);
            Assert.Equal("Real Admin", reloadedAdmin.DisplayName);
            var admins = await um.GetUsersInRoleAsync(IdentityRoleInitializer.AdminRole);
            Assert.Single(admins);
            Assert.Equal("real.admin", admins[0].UserName);
        }
        finally
        {
            if (File.Exists(credsPath)) File.Delete(credsPath);
        }
    }

    [Fact]
    public async Task ExportAndImport_ExcludesPasswordsAndGuids_RefusesProductionWithoutConfirm_AndRejectsAdminRole()
    {
        var (srcProvider, srcConn) = CreateSqliteServices();
        var (dstProvider, dstConn) = CreateSqliteServices();
        await using var _sc = srcConn;
        await using var _sp = srcProvider;
        await using var _dc = dstConn;
        await using var _dp = dstProvider;

        var credsSrc = CreateTempFilePath("creds-src.json");
        var credsDst = CreateTempFilePath("creds-dst.json");
        var bundlePath = CreateTempFilePath("bundle.json");

        try
        {
            Guid srcAuthorId;
            using (var scope = srcProvider.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var rm = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
                await IdentityRoleInitializer.InitializeAsync(rm);

                var author = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = "src.owner",
                    Email = "src.owner@example.com",
                    DisplayName = "Source Owner",
                    CreatedAtUtc = DateTime.UtcNow,
                    IsActive = true
                };
                Assert.True((await um.CreateAsync(author, "StrongPass!2026")).Succeeded);
                srcAuthorId = author.Id;
                await SeedMinimalEducationalContentAsync(db, srcAuthorId);

                await DemoEngagementSeeder.SeedAsync(
                    db, um, rm,
                    new FakeHostEnvironment(Environments.Development),
                    LocalConn, dryRun: false, credsSrc, NullLogger.Instance);

                await DemoEngagementTransferService.ExportAsync(db, um, bundlePath, NullLogger.Instance);
            }

            var rawBundle = await File.ReadAllTextAsync(bundlePath);
            // Must NOT contain any GUIDs or password field/values
            Assert.DoesNotMatch(new Regex(@"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}"), rawBundle);
            Assert.DoesNotContain("password", rawBundle, StringComparison.OrdinalIgnoreCase);

            var creds = JsonSerializer.Deserialize<List<GeneratedCredentialEntry>>(
                await File.ReadAllTextAsync(credsSrc),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
            foreach (var c in creds)
            {
                Assert.DoesNotContain(c.Password, rawBundle, StringComparison.Ordinal);
            }

            using (var dstScope = dstProvider.CreateScope())
            {
                var db = dstScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var um = dstScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var rm = dstScope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
                await IdentityRoleInitializer.InitializeAsync(rm);

                var dstOwner = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = "dst.owner",
                    Email = "dst.owner@example.com",
                    DisplayName = "Dest Owner",
                    CreatedAtUtc = DateTime.UtcNow,
                    IsActive = true
                };
                Assert.True((await um.CreateAsync(dstOwner, "StrongPass!2026")).Succeeded);
                await SeedMinimalEducationalContentAsync(db, dstOwner.Id);

                // Production import without --confirm-production must fail
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    DemoEngagementTransferService.ImportFromFileAsync(
                        db, um, rm,
                        new FakeHostEnvironment(Environments.Production),
                        bundlePath,
                        dryRun: false,
                        confirmProduction: false,
                        credsDst,
                        NullLogger.Instance));

                // Import DryRun in Production is allowed without --confirm-production and writes nothing
                var dryImport = await DemoEngagementTransferService.ImportFromFileAsync(
                    db, um, rm,
                    new FakeHostEnvironment(Environments.Production),
                    bundlePath,
                    dryRun: true,
                    confirmProduction: false,
                    credsDst,
                    NullLogger.Instance);
                Assert.Equal(13, dryImport.UsersCreated.Count);
                Assert.Equal(5, dryImport.BadgeGrantsCreated);
                Assert.Equal(3, dryImport.BadgeExperiencesCreated);
                Assert.Equal(22, dryImport.PostsCreated);
                Assert.Equal(40, dryImport.CommentsCreated);
                Assert.True(dryImport.LessonProgressCreated > 0);
                Assert.True(dryImport.ExamAnswersCreated > 0);
                Assert.Equal(1, await db.Users.CountAsync()); // Still only dstOwner

                // Production import WITH confirm works and is idempotent
                var imported = await DemoEngagementTransferService.ImportFromFileAsync(
                    db, um, rm,
                    new FakeHostEnvironment(Environments.Production),
                    bundlePath,
                    dryRun: false,
                    confirmProduction: true,
                    credsDst,
                    NullLogger.Instance);

                Assert.Equal(13, imported.UsersCreated.Count);
                Assert.True(imported.PostsCreated > 0);
                Assert.True(imported.BadgeGrantsCreated > 0);
                Assert.True(imported.ExamAttemptsCreated > 0);

                var reimported = await DemoEngagementTransferService.ImportFromFileAsync(
                    db, um, rm,
                    new FakeHostEnvironment(Environments.Production),
                    bundlePath,
                    dryRun: false,
                    confirmProduction: true,
                    credsDst,
                    NullLogger.Instance);

                Assert.Empty(reimported.UsersCreated);
                Assert.Equal(13, reimported.UsersSkipped.Count);
                Assert.Equal(0, reimported.PostsCreated);
                Assert.Equal(0, reimported.BadgeGrantsCreated);
                Assert.Equal(0, reimported.ExamAttemptsCreated);
            }

            // Tampered bundle containing Admin role must be rejected
            var tamperedPath = CreateTempFilePath("tampered.json");
            try
            {
                var tamperedJson = rawBundle.Replace("\"Student\"", "\"Admin\"", StringComparison.Ordinal);
                await File.WriteAllTextAsync(tamperedPath, tamperedJson);

                using var checkScope = dstProvider.CreateScope();
                var db = checkScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var um = checkScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var rm = checkScope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    DemoEngagementTransferService.ImportFromFileAsync(
                        db, um, rm,
                        new FakeHostEnvironment(Environments.Development),
                        tamperedPath,
                        dryRun: false,
                        confirmProduction: false,
                        credsDst,
                        NullLogger.Instance));
            }
            finally
            {
                if (File.Exists(tamperedPath)) File.Delete(tamperedPath);
            }
        }
        finally
        {
            if (File.Exists(credsSrc)) File.Delete(credsSrc);
            if (File.Exists(credsDst)) File.Delete(credsDst);
            if (File.Exists(bundlePath)) File.Delete(bundlePath);
        }
    }

    private sealed class FakeHostEnvironment : IHostEnvironment
    {
        public FakeHostEnvironment(string environmentName) => EnvironmentName = environmentName;
        public string EnvironmentName { get; set; }
        public string ApplicationName { get; set; } = "AreaTk.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
