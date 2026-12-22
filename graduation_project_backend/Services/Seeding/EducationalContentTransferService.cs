using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using graduation_project_backend.Data;
using graduation_project_backend.Models.Community;
using graduation_project_backend.Models.Course;
using graduation_project_backend.Models.Exam;
using graduation_project_backend.Models.User;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace graduation_project_backend.Services.Seeding;

public sealed class EducationalContentBundle
{
    public int SchemaVersion { get; set; } = 1;
    public DateTime ExportedAtUtc { get; set; }
    public List<ExportCommunity> Communities { get; set; } = [];
    public List<ExportBranch> Branches { get; set; } = [];
    public List<ExportCourse> Courses { get; set; } = [];
    public List<ExportExam> Exams { get; set; } = [];
}

public sealed class ExportCommunity
{
    public string Key { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string DescriptionAr { get; set; } = string.Empty;
    public string DescriptionEn { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public bool IsGeneral { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class ExportBranch
{
    public string Key { get; set; } = string.Empty;
    public string CommunityKey { get; set; } = string.Empty;
    public string CommunityNameAr { get; set; } = string.Empty;
    public string CommunityNameEn { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string DescriptionAr { get; set; } = string.Empty;
    public string DescriptionEn { get; set; } = string.Empty;
    public string TagsJson { get; set; } = "[]";
    public bool IsSystemDefined { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

public sealed class ExportCourse
{
    public string Key { get; set; } = string.Empty;
    public string CommunityKey { get; set; } = string.Empty;
    public string CommunityNameAr { get; set; } = string.Empty;
    public string CommunityNameEn { get; set; } = string.Empty;
    public string? BranchKey { get; set; }
    public string? BranchNameAr { get; set; }
    public string? BranchNameEn { get; set; }
    public CourseLevel Level { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public CourseStatus Status { get; set; } = CourseStatus.Published;
    public List<ExportCourseLesson> Lessons { get; set; } = [];
}

public sealed class ExportCourseLesson
{
    public string Title { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public string Notes { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

public sealed class ExportExam
{
    public string Key { get; set; } = string.Empty;
    public string CommunityKey { get; set; } = string.Empty;
    public string CommunityNameAr { get; set; } = string.Empty;
    public string CommunityNameEn { get; set; } = string.Empty;
    public string? BranchKey { get; set; }
    public string? BranchNameAr { get; set; }
    public string? BranchNameEn { get; set; }
    public string? CourseKey { get; set; }
    public string? CourseTitle { get; set; }
    public ExamStatus Status { get; set; } = ExamStatus.Published;
    public int? MaxAttempts { get; set; }
    public bool ShowResultsImmediately { get; set; } = true;
    public bool ShowCorrectAnswers { get; set; } = true;
    public List<ExportExamVersion> Versions { get; set; } = [];
}

public sealed class ExportExamVersion
{
    public int VersionNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public int TotalPoints { get; set; }
    public int? PassingScore { get; set; }
    public List<ExportExamQuestion> Questions { get; set; } = [];
}

public sealed class ExportExamQuestion
{
    public int DisplayOrder { get; set; }
    public ExamQuestionType Type { get; set; }
    public int Points { get; set; }
    public string Text { get; set; } = string.Empty;
    public string? AcceptedAnswersJson { get; set; }
    public bool IsCaseSensitive { get; set; }
    public string? TableJson { get; set; }
    public string? Code { get; set; }
    public string? Explanation { get; set; }
    public int? CorrectOptionOrder { get; set; }
    public List<ExportExamQuestionOption> Options { get; set; } = [];
}

public sealed class ExportExamQuestionOption
{
    public int DisplayOrder { get; set; }
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}

public sealed record ContentExportSummary(
    string OutputPath,
    int CommunitiesExported,
    int BranchesExported,
    int CoursesExported,
    int LessonsExported,
    int ExamsExported,
    int ExamVersionsExported,
    int QuestionsExported,
    int OptionsExported);

public sealed record ContentImportSummary(
    bool DryRun,
    string AuthorUserName,
    int CommunitiesCreated,
    int CommunitiesSkipped,
    int BranchesCreated,
    int BranchesSkipped,
    int CoursesCreated,
    int CoursesSkipped,
    int LessonsCreated,
    int LessonsSkipped,
    int ExamsCreated,
    int ExamsSkipped,
    int ExamVersionsCreated,
    int QuestionsCreated,
    int OptionsCreated);

public static class EducationalContentTransferService
{
    private const string ExistingTechCommunityNameAr = "التقنية والبرمجة";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly HashSet<string> SeededCommunityNamesEn = new(StringComparer.OrdinalIgnoreCase)
    {
        "Backend Development",
        "Frontend Development"
    };

    private static readonly HashSet<string> SeededTechBranchNamesEn = new(StringComparer.OrdinalIgnoreCase)
    {
        "Software Engineering",
        "Software Testing & QA",
        "Application Security",
        "Git & Version Control"
    };

    private static readonly HashSet<string> SeededCourseTitles = new(StringComparer.Ordinal)
    {
        "أساسيات C# والبرمجة الكائنية (OOP)",
        "بناء RESTful Web APIs باستخدام ASP.NET Core",
        "تصميم قواعد البيانات وتحسين الأداء في SQL Server",
        "إتقان Entity Framework Core في المشاريع الحقيقية",
        "المصادقة والتفويض وحماية APIs بـ JWT وIdentity",
        "تعبئة ونشر تطبيقات .NET باستخدام Docker",
        "تطوير واجهات متجاوبة باستخدام HTML وCSS",
        "JavaScript الحديثة من الصفر إلى التطبيق العملي",
        "TypeScript لتطوير واجهات موثوقة",
        "بناء تطبيقات React احترافية باستخدام Hooks",
        "أسس تصميم UI/UX وإمكانية الوصول",
        "إعداد Vite وLint واختبارات الوحدة للواجهات"
    };

    private static readonly HashSet<string> SeededExamTitles = new(StringComparer.Ordinal)
    {
        "اختبار شامل: أساسيات C# والبرمجة الكائنية",
        "اختبار ASP.NET Core وWeb API",
        "اختبار SQL Server وتصميم قواعد البيانات",
        "اختبار المصادقة وأمن JWT وDocker",
        "اختبار HTML وCSS والتصميم المتجاوب",
        "اختبار JavaScript الحديثة (ES6+)",
        "اختبار React وHooks وTypeScript",
        "اختبار Vite والاختبارات وإمكانية الوصول"
    };

    public static async Task<ContentExportSummary> ExportAsync(
        ApplicationDbContext dbContext,
        string outputPath,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(outputPath))
        {
            throw new ArgumentException("Export output path is required.", nameof(outputPath));
        }

        // Load only the seeded communities (plus lookup of existing "التقنية والبرمجة" for its seeded branches).
        var allTargetCommunities = await dbContext.Communities
            .AsNoTracking()
            .Where(c => SeededCommunityNamesEn.Contains(c.NameEn) || c.NameAr == ExistingTechCommunityNameAr)
            .OrderBy(c => c.NameEn)
            .ToListAsync(cancellationToken);

        var exportedCommunities = allTargetCommunities
            .Where(c => SeededCommunityNamesEn.Contains(c.NameEn))
            .ToList();

        var communityKeyById = new Dictionary<Guid, string>();
        var communityById = allTargetCommunities.ToDictionary(c => c.Id);

        foreach (var c in allTargetCommunities)
        {
            var key = c.NameEn.Equals("Backend Development", StringComparison.OrdinalIgnoreCase)
                ? "backend"
                : c.NameEn.Equals("Frontend Development", StringComparison.OrdinalIgnoreCase)
                    ? "frontend"
                    : "tech";
            communityKeyById[c.Id] = key;
        }

        var exportedCommunityIds = exportedCommunities.Select(c => c.Id).ToHashSet();
        var allTargetCommunityIds = allTargetCommunities.Select(c => c.Id).ToList();

        var rawBranches = await dbContext.Branches
            .AsNoTracking()
            .Where(b => allTargetCommunityIds.Contains(b.CommunityId))
            .OrderBy(b => b.CommunityId)
            .ThenBy(b => b.NameEn)
            .ToListAsync(cancellationToken);

        var branchesToExport = rawBranches
            .Where(b =>
                exportedCommunityIds.Contains(b.CommunityId) ||
                SeededTechBranchNamesEn.Contains(b.NameEn))
            .ToList();

        var branchKeyById = new Dictionary<Guid, string>();
        var branchById = branchesToExport.ToDictionary(b => b.Id);
        foreach (var b in branchesToExport)
        {
            branchKeyById[b.Id] = $"{communityKeyById[b.CommunityId]}::{b.NameEn}";
        }

        var coursesToExport = await dbContext.Courses
            .AsNoTracking()
            .Include(c => c.Lessons)
            .Where(c =>
                c.DeletedAtUtc == null &&
                exportedCommunityIds.Contains(c.CommunityId) &&
                SeededCourseTitles.Contains(c.Title))
            .OrderBy(c => c.CommunityId)
            .ThenBy(c => c.Title)
            .ToListAsync(cancellationToken);

        var courseKeyById = new Dictionary<Guid, string>();
        for (int i = 0; i < coursesToExport.Count; i++)
        {
            courseKeyById[coursesToExport[i].Id] = $"{communityKeyById[coursesToExport[i].CommunityId]}::course::{coursesToExport[i].Title}";
        }

        var examVersions = await dbContext.ExamVersions
            .AsNoTracking()
            .Include(v => v.Exam)
            .Include(v => v.Questions)
                .ThenInclude(q => q.Options)
            .Where(v =>
                v.VersionNumber == 1 &&
                v.Exam.DeletedAtUtc == null &&
                exportedCommunityIds.Contains(v.Exam.CommunityId) &&
                SeededExamTitles.Contains(v.Title))
            .OrderBy(v => v.Title)
            .ToListAsync(cancellationToken);

        var bundle = new EducationalContentBundle
        {
            SchemaVersion = 1,
            ExportedAtUtc = DateTime.UtcNow,
            Communities = exportedCommunities.Select(c => new ExportCommunity
            {
                Key = communityKeyById[c.Id],
                NameAr = c.NameAr,
                NameEn = c.NameEn,
                DescriptionAr = c.DescriptionAr,
                DescriptionEn = c.DescriptionEn,
                Color = c.Color,
                IsGeneral = c.IsGeneral,
                IsActive = c.IsActive
            }).ToList(),
            Branches = branchesToExport.Select(b =>
            {
                var parent = communityById[b.CommunityId];
                return new ExportBranch
                {
                    Key = branchKeyById[b.Id],
                    CommunityKey = communityKeyById[b.CommunityId],
                    CommunityNameAr = parent.NameAr,
                    CommunityNameEn = parent.NameEn,
                    NameAr = b.NameAr,
                    NameEn = b.NameEn,
                    DescriptionAr = b.DescriptionAr,
                    DescriptionEn = b.DescriptionEn,
                    TagsJson = b.TagsJson,
                    IsSystemDefined = b.IsSystemDefined,
                    IsActive = b.IsActive
                };
            }).ToList(),
            Courses = coursesToExport.Select(c =>
            {
                var parent = communityById[c.CommunityId];
                Branch? branch = c.BranchId.HasValue && branchById.TryGetValue(c.BranchId.Value, out var foundBranch)
                    ? foundBranch
                    : null;

                return new ExportCourse
                {
                    Key = courseKeyById[c.Id],
                    CommunityKey = communityKeyById[c.CommunityId],
                    CommunityNameAr = parent.NameAr,
                    CommunityNameEn = parent.NameEn,
                    BranchKey = branch is not null ? branchKeyById[branch.Id] : null,
                    BranchNameAr = branch?.NameAr,
                    BranchNameEn = branch?.NameEn,
                    Level = c.Level,
                    Title = c.Title,
                    Description = c.Description,
                    Status = c.Status,
                    Lessons = c.Lessons
                        .OrderBy(l => l.SortOrder)
                        .Select(l => new ExportCourseLesson
                        {
                            Title = l.Title,
                            DurationMinutes = l.DurationMinutes,
                            Notes = l.Notes,
                            SortOrder = l.SortOrder
                        })
                        .ToList()
                };
            }).ToList(),
            Exams = examVersions.Select(v =>
            {
                var e = v.Exam;
                var parent = communityById[e.CommunityId];
                Branch? branch = e.BranchId.HasValue && branchById.TryGetValue(e.BranchId.Value, out var foundBranch)
                    ? foundBranch
                    : null;
                var course = e.CourseId.HasValue
                    ? coursesToExport.FirstOrDefault(c => c.Id == e.CourseId.Value)
                    : null;

                return new ExportExam
                {
                    Key = $"{communityKeyById[e.CommunityId]}::exam::{v.Title}",
                    CommunityKey = communityKeyById[e.CommunityId],
                    CommunityNameAr = parent.NameAr,
                    CommunityNameEn = parent.NameEn,
                    BranchKey = branch is not null ? branchKeyById[branch.Id] : null,
                    BranchNameAr = branch?.NameAr,
                    BranchNameEn = branch?.NameEn,
                    CourseKey = course is not null ? courseKeyById[course.Id] : null,
                    CourseTitle = course?.Title,
                    Status = e.Status,
                    MaxAttempts = e.MaxAttempts,
                    ShowResultsImmediately = e.ShowResultsImmediately,
                    ShowCorrectAnswers = e.ShowCorrectAnswers,
                    Versions =
                    [
                        new ExportExamVersion
                        {
                            VersionNumber = v.VersionNumber,
                            Title = v.Title,
                            Description = v.Description,
                            DurationMinutes = v.DurationMinutes,
                            TotalPoints = v.TotalPoints,
                            PassingScore = v.PassingScore,
                            Questions = v.Questions
                                .OrderBy(q => q.DisplayOrder)
                                .Select(q =>
                                {
                                    var orderedOptions = q.Options.OrderBy(o => o.DisplayOrder).ToList();
                                    var correctOption = q.CorrectOptionId.HasValue
                                        ? orderedOptions.FirstOrDefault(o => o.Id == q.CorrectOptionId.Value)
                                        : null;

                                    return new ExportExamQuestion
                                    {
                                        DisplayOrder = q.DisplayOrder,
                                        Type = q.Type,
                                        Points = q.Points,
                                        Text = q.Text,
                                        AcceptedAnswersJson = q.AcceptedAnswersJson,
                                        IsCaseSensitive = q.IsCaseSensitive,
                                        TableJson = q.TableJson,
                                        Code = q.Code,
                                        Explanation = q.Explanation,
                                        CorrectOptionOrder = correctOption?.DisplayOrder,
                                        Options = orderedOptions.Select(o => new ExportExamQuestionOption
                                        {
                                            DisplayOrder = o.DisplayOrder,
                                            Text = o.Text,
                                            IsCorrect = o.IsCorrect
                                        }).ToList()
                                    };
                                })
                                .ToList()
                        }
                    ]
                };
            }).ToList()
        };

        ValidateBundle(bundle);

        var fullPath = Path.GetFullPath(outputPath);
        var dir = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        await File.WriteAllTextAsync(fullPath, JsonSerializer.Serialize(bundle, JsonOptions), cancellationToken);

        var summary = new ContentExportSummary(
            OutputPath: fullPath,
            CommunitiesExported: bundle.Communities.Count,
            BranchesExported: bundle.Branches.Count,
            CoursesExported: bundle.Courses.Count,
            LessonsExported: bundle.Courses.Sum(c => c.Lessons.Count),
            ExamsExported: bundle.Exams.Count,
            ExamVersionsExported: bundle.Exams.Sum(e => e.Versions.Count),
            QuestionsExported: bundle.Exams.Sum(e => e.Versions.Sum(v => v.Questions.Count)),
            OptionsExported: bundle.Exams.Sum(e => e.Versions.Sum(v => v.Questions.Sum(q => q.Options.Count))));

        logger.LogInformation(
            "Exported educational content bundle to '{Path}': Communities={CC}, Branches={BC}, Courses={CoC}, Lessons={LC}, Exams={EC}, Questions={QC}, Options={OC}",
            summary.OutputPath, summary.CommunitiesExported, summary.BranchesExported,
            summary.CoursesExported, summary.LessonsExported, summary.ExamsExported,
            summary.QuestionsExported, summary.OptionsExported);

        return summary;
    }

    public static void ValidateBundle(EducationalContentBundle bundle)
    {
        if (bundle.SchemaVersion != 1)
        {
            throw new InvalidOperationException($"Unsupported bundle schema version: {bundle.SchemaVersion}.");
        }

        foreach (var branch in bundle.Branches)
        {
            if (string.IsNullOrWhiteSpace(branch.CommunityNameEn) && string.IsNullOrWhiteSpace(branch.CommunityNameAr))
            {
                throw new InvalidOperationException($"Branch '{branch.NameEn}' is missing parent community identifiers.");
            }
        }

        foreach (var course in bundle.Courses)
        {
            if (string.IsNullOrWhiteSpace(course.Title))
            {
                throw new InvalidOperationException("Course title cannot be empty.");
            }

            if (course.Lessons.Select(l => l.SortOrder).Distinct().Count() != course.Lessons.Count)
            {
                throw new InvalidOperationException($"Course '{course.Title}' contains duplicate lesson SortOrder values.");
            }
        }

        foreach (var exam in bundle.Exams)
        {
            foreach (var version in exam.Versions)
            {
                if (version.TotalPoints != version.Questions.Sum(q => q.Points))
                {
                    throw new InvalidOperationException(
                        $"Exam '{version.Title}' v{version.VersionNumber} TotalPoints does not match sum of question points.");
                }

                foreach (var question in version.Questions)
                {
                    if (question.Type is ExamQuestionType.MultipleChoice or ExamQuestionType.TrueFalse)
                    {
                        if (!question.CorrectOptionOrder.HasValue ||
                            !question.Options.Any(o => o.DisplayOrder == question.CorrectOptionOrder.Value && o.IsCorrect))
                        {
                            throw new InvalidOperationException(
                                $"Exam '{version.Title}' question #{question.DisplayOrder} is missing a valid CorrectOptionOrder.");
                        }
                    }
                }
            }
        }
    }

    public static async Task<ContentImportSummary> ImportFromFileAsync(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        IHostEnvironment environment,
        string inputPath,
        bool dryRun,
        bool confirmProduction,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        if (environment.IsProduction() && !dryRun && !confirmProduction)
        {
            throw new InvalidOperationException(
                "Importing content into Production requires the explicit --confirm-production flag (or use --dry-run first).");
        }

        if (string.IsNullOrWhiteSpace(inputPath) || !File.Exists(inputPath))
        {
            throw new FileNotFoundException("Content bundle JSON file was not found.", inputPath);
        }

        var json = await File.ReadAllTextAsync(inputPath, cancellationToken);
        var bundle = JsonSerializer.Deserialize<EducationalContentBundle>(json, JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize educational content bundle.");

        return await ImportAsync(
            dbContext, userManager, roleManager, environment, bundle, dryRun, confirmProduction, logger, cancellationToken);
    }

    public static async Task<ContentImportSummary> ImportAsync(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        IHostEnvironment environment,
        EducationalContentBundle bundle,
        bool dryRun,
        bool confirmProduction,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        if (environment.IsProduction() && !dryRun && !confirmProduction)
        {
            throw new InvalidOperationException(
                "Importing content into Production requires the explicit --confirm-production flag (or use --dry-run first).");
        }

        ValidateBundle(bundle);

        // Resolve author dynamically from destination DB; never copy AuthorId from source JSON.
        var author = await ResolveExistingAuthorAsync(userManager, roleManager);
        var now = DateTime.UtcNow;

        int commCreated = 0, commSkipped = 0;
        int branchCreated = 0, branchSkipped = 0;
        int courseCreated = 0, courseSkipped = 0;
        int lessonCreated = 0, lessonSkipped = 0;
        int examCreated = 0, examSkipped = 0;
        int versionCreated = 0, questionCreated = 0, optionCreated = 0;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var resolvedCommunities = new Dictionary<string, Community>(StringComparer.OrdinalIgnoreCase);

            // 1. Communities
            foreach (var spec in bundle.Communities)
            {
                var existing = await dbContext.Communities.FirstOrDefaultAsync(
                    c => c.NameEn == spec.NameEn || c.NameAr == spec.NameAr, cancellationToken);

                if (existing is not null)
                {
                    resolvedCommunities[spec.Key] = existing;
                    commSkipped++;
                    continue;
                }

                var created = new Community
                {
                    Id = Guid.NewGuid(),
                    NameAr = spec.NameAr,
                    NameEn = spec.NameEn,
                    DescriptionAr = spec.DescriptionAr,
                    DescriptionEn = spec.DescriptionEn,
                    Color = spec.Color,
                    IsGeneral = spec.IsGeneral,
                    IsActive = spec.IsActive,
                    CreatedAtUtc = now
                };

                resolvedCommunities[spec.Key] = created;
                if (!dryRun)
                {
                    dbContext.Communities.Add(created);
                    await dbContext.SaveChangesAsync(cancellationToken);
                }
                commCreated++;
            }

            async Task<Community?> FindCommunityAsync(string key, string nameAr, string nameEn)
            {
                if (!string.IsNullOrWhiteSpace(key) && resolvedCommunities.TryGetValue(key, out var cached))
                {
                    return cached;
                }

                var found = await dbContext.Communities.FirstOrDefaultAsync(
                    c => c.NameEn == nameEn || c.NameAr == nameAr, cancellationToken);
                if (found is not null && !string.IsNullOrWhiteSpace(key))
                {
                    resolvedCommunities[key] = found;
                }
                return found;
            }

            // 2. Branches
            var resolvedBranches = new Dictionary<string, Branch>(StringComparer.OrdinalIgnoreCase);
            foreach (var spec in bundle.Branches)
            {
                var community = await FindCommunityAsync(spec.CommunityKey, spec.CommunityNameAr, spec.CommunityNameEn);
                if (community is null)
                {
                    throw new InvalidOperationException(
                        $"Parent community '{spec.CommunityNameEn}' ('{spec.CommunityNameAr}') was not found for branch '{spec.NameEn}'.");
                }

                var existing = await dbContext.Branches.FirstOrDefaultAsync(
                    b => b.CommunityId == community.Id && (b.NameEn == spec.NameEn || b.NameAr == spec.NameAr),
                    cancellationToken);

                if (existing is not null)
                {
                    resolvedBranches[spec.Key] = existing;
                    branchSkipped++;
                    continue;
                }

                var created = new Branch
                {
                    Id = Guid.NewGuid(),
                    CommunityId = community.Id,
                    NameAr = spec.NameAr,
                    NameEn = spec.NameEn,
                    DescriptionAr = spec.DescriptionAr,
                    DescriptionEn = spec.DescriptionEn,
                    TagsJson = spec.TagsJson,
                    IsSystemDefined = spec.IsSystemDefined,
                    IsActive = spec.IsActive,
                    CreatedAtUtc = now
                };

                resolvedBranches[spec.Key] = created;
                if (!dryRun)
                {
                    dbContext.Branches.Add(created);
                    await dbContext.SaveChangesAsync(cancellationToken);
                }
                branchCreated++;
            }

            // 3. Courses & 4. Lessons
            var resolvedCourses = new Dictionary<string, Course>(StringComparer.OrdinalIgnoreCase);
            foreach (var spec in bundle.Courses)
            {
                var community = await FindCommunityAsync(spec.CommunityKey, spec.CommunityNameAr, spec.CommunityNameEn)
                    ?? throw new InvalidOperationException($"Parent community '{spec.CommunityNameEn}' was not found for course '{spec.Title}'.");

                Branch? branch = null;
                if (!string.IsNullOrWhiteSpace(spec.BranchKey) && resolvedBranches.TryGetValue(spec.BranchKey, out var cachedBranch))
                {
                    branch = cachedBranch;
                }
                else if (!string.IsNullOrWhiteSpace(spec.BranchNameEn) || !string.IsNullOrWhiteSpace(spec.BranchNameAr))
                {
                    branch = await dbContext.Branches.FirstOrDefaultAsync(
                        b => b.CommunityId == community.Id && (b.NameEn == spec.BranchNameEn || b.NameAr == spec.BranchNameAr),
                        cancellationToken);
                }

                var existingCourse = await dbContext.Courses.FirstOrDefaultAsync(
                    c => c.CommunityId == community.Id && c.Title == spec.Title && c.DeletedAtUtc == null,
                    cancellationToken);

                Course course;
                bool courseIsNew = existingCourse is null;
                if (courseIsNew)
                {
                    course = new Course
                    {
                        Id = Guid.NewGuid(),
                        AuthorId = author.Id,
                        CommunityId = community.Id,
                        BranchId = branch?.Id,
                        Level = spec.Level,
                        Title = spec.Title,
                        Description = spec.Description,
                        Status = spec.Status,
                        CreatedAtUtc = now,
                        PublishedAtUtc = spec.Status == CourseStatus.Published ? now : null
                    };
                    if (!dryRun)
                    {
                        dbContext.Courses.Add(course);
                        await dbContext.SaveChangesAsync(cancellationToken);
                    }
                    courseCreated++;
                }
                else
                {
                    course = existingCourse!;
                    courseSkipped++;
                }

                resolvedCourses[spec.Key] = course;

                foreach (var lessonSpec in spec.Lessons.OrderBy(l => l.SortOrder))
                {
                    var lessonExists = !courseIsNew && await dbContext.CourseLessons.AnyAsync(
                        l => l.CourseId == course.Id && l.SortOrder == lessonSpec.SortOrder,
                        cancellationToken);

                    if (lessonExists)
                    {
                        lessonSkipped++;
                        continue;
                    }

                    if (!dryRun)
                    {
                        dbContext.CourseLessons.Add(new CourseLesson
                        {
                            Id = Guid.NewGuid(),
                            CourseId = course.Id,
                            Title = lessonSpec.Title,
                            DurationMinutes = lessonSpec.DurationMinutes,
                            Notes = lessonSpec.Notes,
                            SortOrder = lessonSpec.SortOrder,
                            CreatedAtUtc = now
                        });
                    }
                    lessonCreated++;
                }

                if (!dryRun)
                {
                    await dbContext.SaveChangesAsync(cancellationToken);
                }
            }

            // 5. Exams, 6. Versions, 7. Questions (CorrectOptionId = NULL), 8. Options, 9. Link CorrectOptionId
            foreach (var spec in bundle.Exams)
            {
                var community = await FindCommunityAsync(spec.CommunityKey, spec.CommunityNameAr, spec.CommunityNameEn)
                    ?? throw new InvalidOperationException($"Parent community '{spec.CommunityNameEn}' was not found for exam '{spec.Key}'.");

                var firstVersionSpec = spec.Versions.FirstOrDefault()
                    ?? throw new InvalidOperationException($"Exam '{spec.Key}' has no versions.");

                var existingVersion = await dbContext.ExamVersions
                    .Include(v => v.Exam)
                    .FirstOrDefaultAsync(v =>
                        v.Title == firstVersionSpec.Title &&
                        v.VersionNumber == firstVersionSpec.VersionNumber &&
                        v.Exam.CommunityId == community.Id &&
                        v.Exam.DeletedAtUtc == null,
                        cancellationToken);

                if (existingVersion is not null)
                {
                    examSkipped++;
                    continue;
                }

                Branch? branch = null;
                if (!string.IsNullOrWhiteSpace(spec.BranchKey) && resolvedBranches.TryGetValue(spec.BranchKey, out var cachedBranch))
                {
                    branch = cachedBranch;
                }
                else if (!string.IsNullOrWhiteSpace(spec.BranchNameEn) || !string.IsNullOrWhiteSpace(spec.BranchNameAr))
                {
                    branch = await dbContext.Branches.FirstOrDefaultAsync(
                        b => b.CommunityId == community.Id && (b.NameEn == spec.BranchNameEn || b.NameAr == spec.BranchNameAr),
                        cancellationToken);
                }

                Course? course = null;
                if (!string.IsNullOrWhiteSpace(spec.CourseKey) && resolvedCourses.TryGetValue(spec.CourseKey, out var cachedCourse))
                {
                    course = cachedCourse;
                }
                else if (!string.IsNullOrWhiteSpace(spec.CourseTitle))
                {
                    course = await dbContext.Courses.FirstOrDefaultAsync(
                        c => c.CommunityId == community.Id && c.Title == spec.CourseTitle && c.DeletedAtUtc == null,
                        cancellationToken);
                }

                var exam = new Exam
                {
                    Id = Guid.NewGuid(),
                    AuthorId = author.Id,
                    CommunityId = community.Id,
                    BranchId = branch?.Id,
                    CourseId = course?.Id,
                    Status = spec.Status,
                    MaxAttempts = spec.MaxAttempts,
                    ShowResultsImmediately = spec.ShowResultsImmediately,
                    ShowCorrectAnswers = spec.ShowCorrectAnswers,
                    CreatedAtUtc = now,
                    PublishedAtUtc = spec.Status == ExamStatus.Published ? now : null
                };

                if (!dryRun)
                {
                    dbContext.Exams.Add(exam);
                    await dbContext.SaveChangesAsync(cancellationToken);
                }
                examCreated++;

                foreach (var versionSpec in spec.Versions.OrderBy(v => v.VersionNumber))
                {
                    var version = new ExamVersion
                    {
                        Id = Guid.NewGuid(),
                        ExamId = exam.Id,
                        VersionNumber = versionSpec.VersionNumber,
                        Title = versionSpec.Title,
                        Description = versionSpec.Description,
                        DurationMinutes = versionSpec.DurationMinutes,
                        TotalPoints = versionSpec.TotalPoints,
                        PassingScore = versionSpec.PassingScore,
                        CreatedAtUtc = now
                    };

                    if (!dryRun)
                    {
                        dbContext.ExamVersions.Add(version);
                        await dbContext.SaveChangesAsync(cancellationToken);
                    }
                    versionCreated++;

                    foreach (var qSpec in versionSpec.Questions.OrderBy(q => q.DisplayOrder))
                    {
                        // Step A: insert question with CorrectOptionId = NULL to satisfy circular FK.
                        var question = new ExamQuestion
                        {
                            Id = Guid.NewGuid(),
                            ExamVersionId = version.Id,
                            DisplayOrder = qSpec.DisplayOrder,
                            Type = qSpec.Type,
                            Points = qSpec.Points,
                            Text = qSpec.Text,
                            AcceptedAnswersJson = qSpec.AcceptedAnswersJson,
                            IsCaseSensitive = qSpec.IsCaseSensitive,
                            TableJson = qSpec.TableJson,
                            Code = qSpec.Code,
                            Explanation = qSpec.Explanation,
                            CorrectOptionId = null
                        };

                        if (!dryRun)
                        {
                            dbContext.ExamQuestions.Add(question);
                            await dbContext.SaveChangesAsync(cancellationToken);
                        }
                        questionCreated++;

                        // Step B: insert all options for this newly inserted question.
                        Guid? correctOptionId = null;
                        foreach (var oSpec in qSpec.Options.OrderBy(o => o.DisplayOrder))
                        {
                            var option = new ExamQuestionOption
                            {
                                Id = Guid.NewGuid(),
                                ExamQuestionId = question.Id,
                                DisplayOrder = oSpec.DisplayOrder,
                                Text = oSpec.Text,
                                IsCorrect = oSpec.IsCorrect
                            };

                            if (!dryRun)
                            {
                                dbContext.ExamQuestionOptions.Add(option);
                            }
                            optionCreated++;

                            if (qSpec.CorrectOptionOrder.HasValue && oSpec.DisplayOrder == qSpec.CorrectOptionOrder.Value)
                            {
                                correctOptionId = option.Id;
                            }
                        }

                        if (!dryRun)
                        {
                            await dbContext.SaveChangesAsync(cancellationToken);

                            // Step C: update CorrectOptionId ONLY on this newly inserted question.
                            if (correctOptionId.HasValue)
                            {
                                question.CorrectOptionId = correctOptionId.Value;
                                await dbContext.SaveChangesAsync(cancellationToken);
                            }
                        }
                    }
                }
            }

            if (dryRun)
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            else
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        var summary = new ContentImportSummary(
            DryRun: dryRun,
            AuthorUserName: author.UserName ?? author.Id.ToString(),
            CommunitiesCreated: commCreated,
            CommunitiesSkipped: commSkipped,
            BranchesCreated: branchCreated,
            BranchesSkipped: branchSkipped,
            CoursesCreated: courseCreated,
            CoursesSkipped: courseSkipped,
            LessonsCreated: lessonCreated,
            LessonsSkipped: lessonSkipped,
            ExamsCreated: examCreated,
            ExamsSkipped: examSkipped,
            ExamVersionsCreated: versionCreated,
            QuestionsCreated: questionCreated,
            OptionsCreated: optionCreated);

        logger.LogInformation(
            "Content import finished (DryRun={DryRun}, Author='{Author}'): Communities=+{CC}/{CS}, Branches=+{BC}/{BS}, Courses=+{CoC}/{CoS}, Lessons=+{LC}/{LS}, Exams=+{EC}/{ES}, Versions=+{VC}, Questions=+{QC}, Options=+{OC}",
            summary.DryRun, summary.AuthorUserName,
            summary.CommunitiesCreated, summary.CommunitiesSkipped,
            summary.BranchesCreated, summary.BranchesSkipped,
            summary.CoursesCreated, summary.CoursesSkipped,
            summary.LessonsCreated, summary.LessonsSkipped,
            summary.ExamsCreated, summary.ExamsSkipped,
            summary.ExamVersionsCreated, summary.QuestionsCreated, summary.OptionsCreated);

        return summary;
    }

    private static async Task<ApplicationUser> ResolveExistingAuthorAsync(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager)
    {
        if (await roleManager.RoleExistsAsync(IdentityRoleInitializer.InstructorRole))
        {
            var instructors = await userManager.GetUsersInRoleAsync(IdentityRoleInitializer.InstructorRole);
            var activeInstructor = instructors
                .Where(u => u.IsActive && !u.IsDeleted)
                .OrderBy(u => u.CreatedAtUtc)
                .FirstOrDefault();

            if (activeInstructor is not null)
            {
                return activeInstructor;
            }
        }

        if (await roleManager.RoleExistsAsync(IdentityRoleInitializer.AdminRole))
        {
            var admins = await userManager.GetUsersInRoleAsync(IdentityRoleInitializer.AdminRole);
            var activeAdmin = admins
                .Where(u => u.IsActive && !u.IsDeleted)
                .OrderBy(u => u.CreatedAtUtc)
                .FirstOrDefault();

            if (activeAdmin is not null)
            {
                return activeAdmin;
            }
        }

        throw new InvalidOperationException(
            "Content import requires an existing active Instructor or Admin account in the destination database.");
    }
}
