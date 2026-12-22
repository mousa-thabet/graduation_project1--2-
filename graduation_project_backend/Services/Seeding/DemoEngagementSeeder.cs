using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using graduation_project_backend.Data;
using graduation_project_backend.Models.Badge;
using graduation_project_backend.Models.Community;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Models.Course;
using graduation_project_backend.Models.Exam;
using graduation_project_backend.Models.Profile;
using graduation_project_backend.Models.User;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace graduation_project_backend.Services.Seeding;

public sealed record DemoEngagementUserSpec(
    string UserName,
    string Email,
    string DisplayName,
    string Role,
    string University,
    string Location,
    string StudyBio,
    string CommunityHeadline,
    string CommunityBio,
    string Website);

public sealed record GeneratedCredentialEntry(
    string UserName,
    string Email,
    string DisplayName,
    string Role,
    string Password,
    DateTime GeneratedAtUtc);

public sealed class DemoEngagementSeedSummary
{
    public bool DryRun { get; set; }
    public List<string> UsersCreated { get; set; } = [];
    public List<string> UsersSkipped { get; set; } = [];
    public int ProfilesCreated { get; set; }
    public int ProfilesSkipped { get; set; }
    public int CommunityMembershipsCreated { get; set; }
    public int CommunityMembershipsSkipped { get; set; }
    public int BranchMembershipsCreated { get; set; }
    public int BranchMembershipsSkipped { get; set; }
    public int BadgeGrantsCreated { get; set; }
    public int BadgeGrantsSkipped { get; set; }
    public int BadgeExperiencesCreated { get; set; }
    public int PostsCreated { get; set; }
    public int PostsSkipped { get; set; }
    public int CommentsCreated { get; set; }
    public int CommentsSkipped { get; set; }
    public int PostLikesCreated { get; set; }
    public int PostLikesSkipped { get; set; }
    public int CommentLikesCreated { get; set; }
    public int CommentLikesSkipped { get; set; }
    public int PostSavesCreated { get; set; }
    public int PostSavesSkipped { get; set; }
    public int CourseEnrollmentsCreated { get; set; }
    public int CourseEnrollmentsSkipped { get; set; }
    public int LessonProgressCreated { get; set; }
    public int LessonProgressSkipped { get; set; }
    public int ExamAttemptsCreated { get; set; }
    public int ExamAttemptsSkipped { get; set; }
    public int ExamAnswersCreated { get; set; }
    public string? CredentialsOutputPath { get; set; }
}

public static class DemoEngagementSeeder
{
    public const string DefaultCredentialsFileName = "demo-engagement-credentials.local.json";

    private const int TargetCommunityMemberships = 33;
    private const int TargetBranchMemberships = 40;
    private const int TargetPostLikes = 75;
    private const int TargetPostSaves = 20;
    private const int TargetCommentLikes = 25;
    private const int TargetCourseEnrollments = 20;
    private const int TargetLessonProgress = 50;
    private const int TargetExamAttempts = 14;

    private const string PasswordUpper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string PasswordLower = "abcdefghijkmnopqrstuvwxyz";
    private const string PasswordDigits = "23456789";
    private const string PasswordSymbols = "!@#$%^&*-_=+";
    private const string PasswordAll = PasswordUpper + PasswordLower + PasswordDigits + PasswordSymbols;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// Exactly 10 Student accounts and 3 Instructor accounts with natural Arabic display names.
    /// Zero Admin accounts are ever defined or created here.
    /// </summary>
    public static readonly IReadOnlyList<DemoEngagementUserSpec> Users =
    [
        // 3 Instructors
        new("omar.hassan.inst", "omar.hassan.inst@areatk.local", "عمر حسن", IdentityRoleInitializer.InstructorRole,
            "جامعة الزرقاء", "الزرقاء، الأردن",
            "مهندس برمجيات مهتم بتطوير الأنظمة الخلفية وتبسيط مفاهيم هندسة البرمجيات للطلبة.",
            "مدرّس تطوير الخلفية وASP.NET Core",
            "أشارك شروحات عملية حول بناء واجهات البرمجة وقواعد البيانات وأفضل الممارسات الأمنية.",
            "https://areatk.local/omar-hassan"),
        new("nadia.salem.inst", "nadia.salem.inst@areatk.local", "نادية سالم", IdentityRoleInitializer.InstructorRole,
            "الجامعة الأردنية", "عمّان، الأردن",
            "مطوّرة واجهات أمامية أركز على تجربة المستخدم وبناء تطبيقات ويب سريعة ومتجاوبة.",
            "مدرّسة تطوير الواجهات وReact",
            "أساعد الطلبة على إتقان أساسيات الويب وبناء واجهات حديثة قابلة للتوسع.",
            "https://areatk.local/nadia-salem"),
        new("karim.mansour.inst", "karim.mansour.inst@areatk.local", "كريم منصور", IdentityRoleInitializer.InstructorRole,
            "جامعة العلوم والتكنولوجيا", "إربد، الأردن",
            "مختص في قواعد البيانات وتحليل الأنظمة التعليمية والاختبارات العملية.",
            "مدرّس قواعد البيانات وتصميم الأنظمة",
            "مهتم بمساعدة الطلبة في تصميم المخططات وتحسين استعلامات SQL وبناء المشاريع المتكاملة.",
            "https://areatk.local/karim-mansour"),

        // 10 Students
        new("ahmad.ali.std", "ahmad.ali.std@areatk.local", "أحمد علي", IdentityRoleInitializer.StudentRole,
            "جامعة الزرقاء", "الزرقاء، الأردن",
            "طالب علوم حاسوب أتعلم تطوير الويب وأوثق تقدمي الدراسي يوميًا.",
            "طالب تطوير برمجيات",
            "شغوف ببناء المشاريع العملية وتعلم ASP.NET Core وReact.",
            ""),
        new("mohammad.khaled.std", "mohammad.khaled.std@areatk.local", "محمد خالد", IdentityRoleInitializer.StudentRole,
            "الجامعة الأردنية", "عمّان، الأردن",
            "أدرس هندسة البرمجيات وأركز حاليًا على قواعد البيانات وهياكل البيانات.",
            "مهتم بالخلفية وقواعد البيانات",
            "أشارك ملخصات الدروس وأسئلة المراجعة مع الزملاء.",
            ""),
        new("sara.ahmad.std", "sara.ahmad.std@areatk.local", "سارة أحمد", IdentityRoleInitializer.StudentRole,
            "جامعة اليرموك", "إربد، الأردن",
            "طالبة نظم معلومات حاسوبية أهتم بتصميم الواجهات وتجربة المستخدم.",
            "طالبة تطوير واجهات أمامية",
            "أحب تحويل الأفكار البسيطة إلى واجهات نظيفة وسهلة الاستخدام.",
            ""),
        new("lina.youssef.std", "lina.youssef.std@areatk.local", "لينا يوسف", IdentityRoleInitializer.StudentRole,
            "جامعة الأميرة سمية", "عمّان، الأردن",
            "أدرس علم البيانات والذكاء الاصطناعي وأتابع دورات البرمجة بانتظام.",
            "مهتمة بتحليل البيانات والبرمجة",
            "أستمتع بحل الاختبارات التدريبية ومناقشة الحلول مع المجتمع.",
            ""),
        new("yazan.nasser.std", "yazan.nasser.std@areatk.local", "يزن ناصر", IdentityRoleInitializer.StudentRole,
            "الجامعة الهاشمية", "الزرقاء، الأردن",
            "طالب هندسة حاسوب أعمل على تطوير مهاراتي في الشبكات وأمن التطبيقات.",
            "طالب مهتم بالأمن والأنظمة",
            "أبحث دائمًا عن أمثلة عملية لتثبيت المفاهيم النظرية.",
            ""),
        new("rania.farouk.std", "rania.farouk.std@areatk.local", "رانية فاروق", IdentityRoleInitializer.StudentRole,
            "جامعة الزرقاء", "الزرقاء، الأردن",
            "طالبة برمجيات أنظم وقتي الدراسي بجلسات مركزة وأشارك تجربتي هنا.",
            "متعلمة مستمرة في تطوير الويب",
            "أحب التعاون في المجموعات الدراسية ومراجعة مشاريع التخرج.",
            ""),
        new("tareq.saeed.std", "tareq.saeed.std@areatk.local", "طارق سعيد", IdentityRoleInitializer.StudentRole,
            "الجامعة الأردنية", "عمّان، الأردن",
            "أطور مهاراتي في JavaScript وTypeScript وأسعى لبناء محفظة مشاريع قوية.",
            "طالب تطوير Full-Stack",
            "أركز على الجمع بين أساسيات الواجهة الأمامية والخلفية.",
            ""),
        new("hala.ibrahim.std", "hala.ibrahim.std@areatk.local", "هالة إبراهيم", IdentityRoleInitializer.StudentRole,
            "جامعة العلوم والتكنولوجيا", "إربد، الأردن",
            "طالبة علوم حاسوب مهتمة بالخوارزميات وحل المشكلات البرمجية.",
            "شغوفة بالتعلم التعاوني",
            "أشارك أسئلة برمجية وملخصات قصيرة تساعد على الفهم السريع.",
            ""),
        new("zaid.mahmoud.std", "zaid.mahmoud.std@areatk.local", "زيد محمود", IdentityRoleInitializer.StudentRole,
            "الجامعة الهاشمية", "الزرقاء، الأردن",
            "طالب سنة ثالثة أستعد لمشروع التخرج وأتعلم Docker والنشر السحابي.",
            "مهتم بـ DevOps والنشر",
            "أتدرب على تجهيز البيئات وتشغيل التطبيقات الحديثة.",
            ""),
        new("maya.hamdan.std", "maya.hamdan.std@areatk.local", "مايا حمدان", IdentityRoleInitializer.StudentRole,
            "جامعة اليرموك", "إربد، الأردن",
            "أدرس هندسة البرمجيات وأركز على كتابة كود واضح واختبارات موثوقة.",
            "مهتمة بجودة البرمجيات",
            "أشارك ملاحظات عملية حول الاختبار وتنظيم الكود.",
            "")
    ];

    private sealed record PostSeedSpec(
        string Author,
        PostSection Section,
        PostType Type,
        string Text,
        string[] Tags,
        int? Minutes,
        string? Task,
        int? Streak);

    private static readonly IReadOnlyList<PostSeedSpec> PostSpecs =
    [
        new("ahmad.ali.std", PostSection.Study, PostType.Post, "أنهيت اليوم جلسة تركيز مدتها 50 دقيقة في مراجعة ASP.NET Core وEntity Framework Core.", ["aspnet", "study"], 50, "مراجعة EF Core", 5),
        new("sara.ahmad.std", PostSection.Study, PostType.Question, "ما أفضل طريقة لتنظيم مكونات React الكبيرة عند نمو المشروع؟", ["react", "frontend"], null, null, null),
        new("mohammad.khaled.std", PostSection.Community, PostType.Post, "ملخص سريع: استخدام الفهارس المركبة في SQL Server يحسن سرعة الاستعلامات المتكررة بشكل ملحوظ.", ["sql", "database"], null, null, null),
        new("omar.hassan.inst", PostSection.Community, PostType.Post, "نصيحة للمبتدئين: لا تبدأوا بتحسين الأداء قبل قياس الاستعلامات الفعلية وفهم نقاط الاختناق.", ["backend", "performance"], null, null, null),
        new("nadia.salem.inst", PostSection.Study, PostType.Post, "فصل منطق جلب البيانات داخل Custom Hooks يجعل مكونات الواجهة أبسط وأسهل للاختبار.", ["react", "hooks"], null, null, null),
        new("lina.youssef.std", PostSection.Study, PostType.Post, "أكملت اختبار أساسيات قواعد البيانات بدرجة ممتازة، التركيز على العلاقات والقيود صنع الفارق.", ["exam", "databases"], 35, "تحضير اختبار SQL", 3),
        new("yazan.nasser.std", PostSection.Community, PostType.Question, "هل تفضلون JWT قصير العمر مع Refresh Token أم الاعتماد على جلسات الخادم؟", ["auth", "security"], null, null, null),
        new("rania.farouk.std", PostSection.Study, PostType.Post, "طبقت اليوم تقنية بومودورو لثلاث جلسات متتالية وأنهيت كامل ملخص الشبكات.", ["focus", "study"], 75, "ملخص الشبكات", 7),
        new("tareq.saeed.std", PostSection.Community, PostType.Post, "الانتقال من JavaScript إلى TypeScript قلل عدد الأخطاء البسيطة أثناء التطوير بشكل واضح.", ["typescript", "web"], null, null, null),
        new("hala.ibrahim.std", PostSection.Study, PostType.Question, "كيف أوازن بين فهم النظريات وحل المسائل البرمجية يوميًا؟", ["algorithms", "tips"], null, null, null),
        new("zaid.mahmoud.std", PostSection.Community, PostType.Post, "تجهيز بيئة المشروع عبر Docker Compose وفّر ساعات طويلة من مشاكل إعداد الأجهزة.", ["docker", "devops"], null, null, null),
        new("maya.hamdan.std", PostSection.Study, PostType.Post, "كتابة اختبارات وحدة واضحة قبل إعادة هيكلة الكود تعطي ثقة كبيرة أثناء التعديل.", ["testing", "quality"], 40, "كتابة اختبارات الوحدة", 4),
        new("karim.mansour.inst", PostSection.Community, PostType.Post, "احرصوا دائمًا على إضافة قيود Unique وCheck في قاعدة البيانات بدلًا من الاعتماد على الواجهة فقط.", ["database", "design"], null, null, null),
        new("omar.hassan.inst", PostSection.Study, PostType.Post, "فهم دورة حياة الطلب في ASP.NET Core Middleware يسهّل تشخيص معظم مشاكل الأداء والصلاحيات.", ["aspnet", "middleware"], null, null, null),
        new("nadia.salem.inst", PostSection.Community, PostType.Post, "إضافة حالات التحميل والخطأ والحالة الفارغة لكل شاشة ترفع جودة تجربة المستخدم كثيرًا.", ["ux", "frontend"], null, null, null),
        new("ahmad.ali.std", PostSection.Community, PostType.Question, "ما أفضل الممارسات لتسمية Endpoints في REST APIs عندما تتداخل الموارد؟", ["api", "rest"], null, null, null),
        new("mohammad.khaled.std", PostSection.Study, PostType.Post, "مراجعة التطبيع (Normalization) حتى 3NF ساعدتني في إزالة التكرار من مخطط مشروع التخرج.", ["sql", "erd"], 45, "مراجعة Normalization", 2),
        new("sara.ahmad.std", PostSection.Community, PostType.Post, "استخدام CSS Grid لتخطيط البطاقات مع Flexbox داخل كل بطاقة يجعل التصميم مرنًا جدًا.", ["css", "layout"], null, null, null),
        new("lina.youssef.std", PostSection.Community, PostType.Question, "ما أفضل مصادر عربية عملية لتعلم SQL المتقدم وWindow Functions؟", ["sql", "learning"], null, null, null),
        new("tareq.saeed.std", PostSection.Study, PostType.Post, "أتممت اليوم بناء صفحة عرض الدورات مع تتبع التقدم لكل درس بنجاح.", ["react", "project"], 60, "تطوير صفحة الدورات", 6),
        new("zaid.mahmoud.std", PostSection.Study, PostType.Post, "تعلمت اليوم أهمية Proxy Buffering وترويسة Range عند بث الفيديو من الخادم.", ["nginx", "streaming"], 30, "إعداد Nginx للبث", 2),
        new("karim.mansour.inst", PostSection.Study, PostType.Post, "اختبروا دائمًا حالات الحافة في استعلاماتكم: القيم الفارغة، التكرارات، والصلاحيات غير الكافية.", ["testing", "sql"], null, null, null)
    ];

    private static readonly string[] CommentPool =
    [
        "مشاركة مفيدة جدًا، شكرًا لك!",
        "أتفق تمامًا، هذه الطريقة اختصرت عليّ وقتًا كبيرًا.",
        "تجربة موفقة، بالتوفيق في الخطوة القادمة.",
        "نقطة ممتازة ومهمة لكل من يتعلم هذا الموضوع.",
        "جربت نفس الفكرة الأسبوع الماضي وكانت النتيجة رائعة.",
        "سؤال مهم، أتابع الردود للاستفادة أيضًا.",
        "شكرًا على التلخيص الواضح والعملي.",
        "إضافة قيّمة فعلًا، سأطبقها في مشروعي القادم."
    ];

    public static bool IsAllowedEngagementRole(string role)
    {
        return string.Equals(role, IdentityRoleInitializer.StudentRole, StringComparison.Ordinal)
            || string.Equals(role, IdentityRoleInitializer.InstructorRole, StringComparison.Ordinal);
    }

    public static string GenerateStrongUniquePassword(int length = 20)
    {
        if (length < 16)
        {
            throw new ArgumentOutOfRangeException(nameof(length), "Password length must be at least 16.");
        }

        var chars = new char[length];
        chars[0] = PasswordUpper[RandomNumberGenerator.GetInt32(PasswordUpper.Length)];
        chars[1] = PasswordLower[RandomNumberGenerator.GetInt32(PasswordLower.Length)];
        chars[2] = PasswordDigits[RandomNumberGenerator.GetInt32(PasswordDigits.Length)];
        chars[3] = PasswordSymbols[RandomNumberGenerator.GetInt32(PasswordSymbols.Length)];

        for (var i = 4; i < length; i++)
        {
            chars[i] = PasswordAll[RandomNumberGenerator.GetInt32(PasswordAll.Length)];
        }

        for (var i = chars.Length - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }

        return new string(chars);
    }

    public static async Task<DemoEngagementSeedSummary> SeedAsync(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        IHostEnvironment environment,
        string? connectionString,
        bool dryRun,
        string? credentialsOutputPath,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        DemoDataSeeder.EnsureSafeEnvironmentAndConnection(environment, connectionString);

        var summary = new DemoEngagementSeedSummary { DryRun = dryRun };
        var createdCredentials = new List<GeneratedCredentialEntry>();
        var now = DateTime.UtcNow;

        if (!dryRun)
        {
            await EnsureAllowedRolesExistAsync(roleManager);
        }

        await using var transaction = (!dryRun && dbContext.Database.IsRelational())
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        try
        {
            var managedUsersByName = new Dictionary<string, ApplicationUser>(StringComparer.OrdinalIgnoreCase);

            // 1. Create only the 13 configured accounts if neither username nor email exists.
            //    NEVER modify any existing user, password, role, or profile.
            foreach (var spec in Users)
            {
                if (!IsAllowedEngagementRole(spec.Role))
                {
                    throw new InvalidOperationException(
                        $"Forbidden role '{spec.Role}' in DemoEngagementSeeder. Only Student and Instructor are allowed.");
                }

                var existingByName = await userManager.FindByNameAsync(spec.UserName);
                var existingByEmail = await userManager.FindByEmailAsync(spec.Email);

                if (existingByName is not null || existingByEmail is not null)
                {
                    summary.UsersSkipped.Add(spec.UserName);
                    if (existingByName is not null &&
                        string.Equals(existingByName.Email, spec.Email, StringComparison.OrdinalIgnoreCase))
                    {
                        managedUsersByName[spec.UserName] = existingByName;
                    }
                    continue;
                }

                if (dryRun)
                {
                    summary.UsersCreated.Add(spec.UserName);
                    summary.ProfilesCreated += 2;
                    continue;
                }

                var password = GenerateStrongUniquePassword();
                var user = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = spec.UserName,
                    Email = spec.Email,
                    DisplayName = spec.DisplayName,
                    CreatedAtUtc = now,
                    IsActive = true,
                    IsDeleted = false,
                    EmailConfirmed = false
                };

                var createResult = await userManager.CreateAsync(user, password);
                if (!createResult.Succeeded)
                {
                    var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Failed to create user '{spec.UserName}': {errors}");
                }

                var roleResult = await userManager.AddToRoleAsync(user, spec.Role);
                if (!roleResult.Succeeded)
                {
                    var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Failed to assign role '{spec.Role}' to '{spec.UserName}': {errors}");
                }

                createdCredentials.Add(new GeneratedCredentialEntry(
                    user.UserName!,
                    user.Email!,
                    user.DisplayName,
                    spec.Role,
                    password,
                    now));

                managedUsersByName[spec.UserName] = user;
                summary.UsersCreated.Add(spec.UserName);

                if (!await dbContext.UserStudyProfiles.AnyAsync(p => p.UserId == user.Id, cancellationToken))
                {
                    dbContext.UserStudyProfiles.Add(new UserStudyProfile
                    {
                        UserId = user.Id,
                        Bio = spec.StudyBio,
                        University = spec.University,
                        Location = spec.Location,
                        Website = spec.Website,
                        JoinedAtUtc = now
                    });
                    summary.ProfilesCreated++;
                }
                else
                {
                    summary.ProfilesSkipped++;
                }

                if (!await dbContext.UserCommunityProfiles.AnyAsync(p => p.UserId == user.Id, cancellationToken))
                {
                    dbContext.UserCommunityProfiles.Add(new UserCommunityProfile
                    {
                        UserId = user.Id,
                        Headline = spec.CommunityHeadline,
                        Bio = spec.CommunityBio,
                        University = spec.University,
                        Website = spec.Website,
                        JoinedAtUtc = now
                    });
                    summary.ProfilesCreated++;
                }
                else
                {
                    summary.ProfilesSkipped++;
                }
            }

            if (dryRun)
            {
                await EstimateRelatedDataForDryRunAsync(dbContext, managedUsersByName, summary, cancellationToken);
                logger.LogInformation(
                    "DemoEngagementSeeder DryRun completed: +{Users} users ({Skipped} skipped), Posts=+{Posts}, Comments=+{Comments}, Badges=+{Badges}, Attempts=+{Attempts}.",
                    summary.UsersCreated.Count, summary.UsersSkipped.Count,
                    summary.PostsCreated, summary.CommentsCreated, summary.BadgeGrantsCreated, summary.ExamAttemptsCreated);
                return summary;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            // Load active educational catalog (read-only)
            var activeCommunities = await dbContext.Communities
                .Where(c => c.IsActive)
                .OrderBy(c => c.NameEn)
                .ToListAsync(cancellationToken);

            var activeBranches = await dbContext.Branches
                .Where(b => b.IsActive)
                .OrderBy(b => b.NameEn)
                .ToListAsync(cancellationToken);

            var orderedManagedUsers = Users
                .Where(s => managedUsersByName.ContainsKey(s.UserName))
                .Select(s => managedUsersByName[s.UserName])
                .ToList();

            // 2. CommunityMemberships (~33) and BranchMemberships (~40)
            var plannedCommPairs = BuildRoundRobinUserItemPairs(
                orderedManagedUsers.Select(u => u.Id).ToList(),
                activeCommunities.Select(c => c.Id).ToList(),
                TargetCommunityMemberships);

            foreach (var (userId, communityId) in plannedCommPairs)
            {
                if (await dbContext.CommunityMemberships.AnyAsync(
                    m => m.UserId == userId && m.CommunityId == communityId && m.LeftAtUtc == null,
                    cancellationToken))
                {
                    summary.CommunityMembershipsSkipped++;
                    continue;
                }

                dbContext.CommunityMemberships.Add(new CommunityMembership
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    CommunityId = communityId,
                    JoinedAtUtc = now
                });
                summary.CommunityMembershipsCreated++;
            }

            var plannedBranchPairs = BuildRoundRobinUserItemPairs(
                orderedManagedUsers.Select(u => u.Id).ToList(),
                activeBranches.Select(b => b.Id).ToList(),
                TargetBranchMemberships);

            foreach (var (userId, branchId) in plannedBranchPairs)
            {
                if (await dbContext.BranchMemberships.AnyAsync(
                    m => m.UserId == userId && m.BranchId == branchId && m.LeftAtUtc == null,
                    cancellationToken))
                {
                    summary.BranchMembershipsSkipped++;
                    continue;
                }

                dbContext.BranchMemberships.Add(new BranchMembership
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    BranchId = branchId,
                    JoinedAtUtc = now
                });
                summary.BranchMembershipsCreated++;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            // 3. BadgeGrants (5: 3 Expert + 2 Scholar) respecting CK_BadgeGrants_TypeCommunity
            var badgeSpecs = BuildBadgeSpecs(activeCommunities);
            foreach (var b in badgeSpecs)
            {
                if (!managedUsersByName.TryGetValue(b.UserName, out var user))
                {
                    continue;
                }

                if (b.Type == BadgeType.Expert && !b.CommunityId.HasValue)
                {
                    continue;
                }

                var exists = await dbContext.BadgeGrants.AnyAsync(
                    g => g.UserId == user.Id
                        && g.Type == b.Type
                        && g.CommunityId == b.CommunityId
                        && g.RevokedAtUtc == null,
                    cancellationToken);

                if (exists)
                {
                    summary.BadgeGrantsSkipped++;
                    continue;
                }

                var grant = new BadgeGrant
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    Type = b.Type,
                    CommunityId = b.Type == BadgeType.Expert ? b.CommunityId : null,
                    GrantedAtUtc = now
                };
                dbContext.BadgeGrants.Add(grant);
                summary.BadgeGrantsCreated++;

                if (!string.IsNullOrWhiteSpace(b.Credential) && b.Proof.HasValue)
                {
                    dbContext.BadgeExperiences.Add(new BadgeExperience
                    {
                        Id = Guid.NewGuid(),
                        UserId = user.Id,
                        BadgeGrantId = grant.Id,
                        Credential = b.Credential,
                        Details = b.Details ?? string.Empty,
                        Proof = b.Proof.Value,
                        VerifiedAtUtc = now
                    });
                    summary.BadgeExperiencesCreated++;
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            // 4. Posts (22), Tags, Comments (40), PostLikes (75), PostSaves (20), CommentLikes (25)
            var seededPosts = new List<Post>();
            for (var i = 0; i < PostSpecs.Count; i++)
            {
                var p = PostSpecs[i];
                if (!managedUsersByName.TryGetValue(p.Author, out var author))
                {
                    continue;
                }

                var community = activeCommunities.Count > 0
                    ? activeCommunities[i % activeCommunities.Count]
                    : null;
                var branch = community is not null
                    ? activeBranches.FirstOrDefault(b => b.CommunityId == community.Id)
                    : null;

                var section = p.Section == PostSection.Community && community is not null
                    ? PostSection.Community
                    : PostSection.Study;

                var existingPost = await dbContext.Posts.FirstOrDefaultAsync(
                    item => item.AuthorId == author.Id && item.Text == p.Text && item.DeletedAtUtc == null,
                    cancellationToken);

                if (existingPost is not null)
                {
                    seededPosts.Add(existingPost);
                    summary.PostsSkipped++;
                    continue;
                }

                var post = new Post
                {
                    Id = Guid.NewGuid(),
                    AuthorId = author.Id,
                    Section = section,
                    Type = p.Type,
                    CommunityId = section == PostSection.Community ? community?.Id : null,
                    BranchId = section == PostSection.Community ? branch?.Id : null,
                    Text = p.Text,
                    AchievementMinutes = p.Minutes,
                    AchievementTask = p.Task,
                    AchievementStreak = p.Streak,
                    CreatedAtUtc = now.AddMinutes(-i * 18)
                };

                foreach (var tag in p.Tags)
                {
                    post.Tags.Add(new PostTag { Id = Guid.NewGuid(), PostId = post.Id, Value = tag });
                }

                dbContext.Posts.Add(post);
                seededPosts.Add(post);
                summary.PostsCreated++;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            // Comments: 40 distributed across seededPosts (first 18 get 2 comments, remaining 4 get 1 = 40)
            var seededComments = new List<Comment>();
            var plannedComments = BuildCommentPlan(seededPosts.Count, orderedManagedUsers.Count);
            foreach (var (postIdx, userIdx, textIdx) in plannedComments)
            {
                var post = seededPosts[postIdx];
                var commenter = orderedManagedUsers[userIdx];
                var text = CommentPool[textIdx];

                var existingComment = await dbContext.Comments.FirstOrDefaultAsync(
                    c => c.PostId == post.Id && c.AuthorId == commenter.Id && c.Text == text && c.DeletedAtUtc == null,
                    cancellationToken);

                if (existingComment is not null)
                {
                    seededComments.Add(existingComment);
                    summary.CommentsSkipped++;
                    continue;
                }

                var comment = new Comment
                {
                    Id = Guid.NewGuid(),
                    PostId = post.Id,
                    AuthorId = commenter.Id,
                    Text = text,
                    CreatedAtUtc = now.AddMinutes(-(postIdx * 5 + textIdx))
                };
                dbContext.Comments.Add(comment);
                seededComments.Add(comment);
                summary.CommentsCreated++;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            // PostLikes (~75)
            var postLikePairs = BuildRoundRobinItemUserPairs(seededPosts.Count, orderedManagedUsers.Count, TargetPostLikes);
            foreach (var (postIdx, userIdx) in postLikePairs)
            {
                var post = seededPosts[postIdx];
                var user = orderedManagedUsers[userIdx];
                if (await dbContext.PostLikes.AnyAsync(l => l.PostId == post.Id && l.UserId == user.Id, cancellationToken))
                {
                    summary.PostLikesSkipped++;
                }
                else
                {
                    dbContext.PostLikes.Add(new PostLike
                    {
                        Id = Guid.NewGuid(),
                        PostId = post.Id,
                        UserId = user.Id,
                        CreatedAtUtc = now
                    });
                    summary.PostLikesCreated++;
                }
            }

            // PostSaves (~20)
            var postSavePairs = BuildRoundRobinItemUserPairs(seededPosts.Count, orderedManagedUsers.Count, TargetPostSaves);
            foreach (var (postIdx, userIdx) in postSavePairs)
            {
                var post = seededPosts[postIdx];
                var user = orderedManagedUsers[userIdx];
                if (await dbContext.PostSaves.AnyAsync(s => s.PostId == post.Id && s.UserId == user.Id, cancellationToken))
                {
                    summary.PostSavesSkipped++;
                }
                else
                {
                    dbContext.PostSaves.Add(new PostSave
                    {
                        Id = Guid.NewGuid(),
                        PostId = post.Id,
                        UserId = user.Id,
                        CreatedAtUtc = now
                    });
                    summary.PostSavesCreated++;
                }
            }

            // CommentLikes (~25)
            var commentLikePairs = BuildRoundRobinItemUserPairs(seededComments.Count, orderedManagedUsers.Count, TargetCommentLikes);
            foreach (var (commentIdx, userIdx) in commentLikePairs)
            {
                var comment = seededComments[commentIdx];
                var user = orderedManagedUsers[userIdx];
                if (await dbContext.CommentLikes.AnyAsync(l => l.CommentId == comment.Id && l.UserId == user.Id, cancellationToken))
                {
                    summary.CommentLikesSkipped++;
                }
                else
                {
                    dbContext.CommentLikes.Add(new CommentLike
                    {
                        Id = Guid.NewGuid(),
                        CommentId = comment.Id,
                        UserId = user.Id,
                        CreatedAtUtc = now
                    });
                    summary.CommentLikesCreated++;
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            // 5. CourseEnrollments (20) and CourseLessonProgress (50)
            var publishedCourses = await dbContext.Courses
                .Include(c => c.Lessons)
                .Where(c => c.Status == CourseStatus.Published && c.DeletedAtUtc == null)
                .OrderBy(c => c.Title)
                .Take(6)
                .ToListAsync(cancellationToken);

            var studentUsers = Users
                .Where(u => u.Role == IdentityRoleInitializer.StudentRole && managedUsersByName.ContainsKey(u.UserName))
                .Select(u => managedUsersByName[u.UserName])
                .ToList();

            var enrollmentPlan = BuildRoundRobinUserItemPairs(
                studentUsers.Select(u => u.Id).ToList(),
                publishedCourses.Select(c => c.Id).ToList(),
                TargetCourseEnrollments);

            var courseById = publishedCourses.ToDictionary(c => c.Id);
            var seededEnrollments = new List<(CourseEnrollment Enrollment, List<CourseLesson> Lessons)>();

            foreach (var (studentId, courseId) in enrollmentPlan)
            {
                var course = courseById[courseId];
                var enrollment = await dbContext.CourseEnrollments.FirstOrDefaultAsync(
                    e => e.UserId == studentId && e.CourseId == courseId && e.LeftAtUtc == null,
                    cancellationToken);

                if (enrollment is null)
                {
                    enrollment = new CourseEnrollment
                    {
                        Id = Guid.NewGuid(),
                        CourseId = courseId,
                        UserId = studentId,
                        EnrolledAtUtc = now
                    };
                    dbContext.CourseEnrollments.Add(enrollment);
                    await dbContext.SaveChangesAsync(cancellationToken);
                    summary.CourseEnrollmentsCreated++;
                }
                else
                {
                    summary.CourseEnrollmentsSkipped++;
                }

                seededEnrollments.Add((enrollment, course.Lessons.OrderBy(l => l.SortOrder).ToList()));
            }

            var remainingLessonProgress = TargetLessonProgress;
            var lessonRound = 0;
            while (remainingLessonProgress > 0)
            {
                var addedAny = false;
                foreach (var (enrollment, lessons) in seededEnrollments)
                {
                    if (remainingLessonProgress <= 0)
                    {
                        break;
                    }

                    if (lessonRound >= lessons.Count)
                    {
                        continue;
                    }

                    addedAny = true;
                    var lesson = lessons[lessonRound];
                    if (await dbContext.CourseLessonProgress.AnyAsync(
                        p => p.CourseEnrollmentId == enrollment.Id && p.CourseLessonId == lesson.Id,
                        cancellationToken))
                    {
                        summary.LessonProgressSkipped++;
                    }
                    else
                    {
                        dbContext.CourseLessonProgress.Add(new CourseLessonProgress
                        {
                            CourseEnrollmentId = enrollment.Id,
                            CourseLessonId = lesson.Id,
                            CompletedAtUtc = now
                        });
                        summary.LessonProgressCreated++;
                    }

                    remainingLessonProgress--;
                }

                if (!addedAny)
                {
                    break;
                }

                lessonRound++;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            // 6. ExamAttempts (14) and ExamAnswers (1 answer per question in every attempt)
            var publishedVersions = await dbContext.ExamVersions
                .Include(v => v.Exam)
                .Include(v => v.Questions)
                    .ThenInclude(q => q.Options)
                .Where(v => v.Exam.Status == ExamStatus.Published && v.Exam.DeletedAtUtc == null)
                .OrderBy(v => v.Title)
                .ThenByDescending(v => v.VersionNumber)
                .Take(4)
                .ToListAsync(cancellationToken);

            var validVersions = publishedVersions.Where(v => v.Questions.Count > 0).ToList();
            var attemptPlan = BuildRoundRobinUserItemPairs(
                studentUsers.Select(u => u.Id).ToList(),
                validVersions.Select(v => v.Id).ToList(),
                TargetExamAttempts);

            var versionById = validVersions.ToDictionary(v => v.Id);
            var attemptCounter = 0;

            foreach (var (studentId, versionId) in attemptPlan)
            {
                var version = versionById[versionId];
                var alreadyAttempted = await dbContext.ExamAttempts.AnyAsync(
                    a => a.UserId == studentId && a.ExamVersionId == version.Id,
                    cancellationToken);

                if (alreadyAttempted)
                {
                    summary.ExamAttemptsSkipped++;
                    attemptCounter++;
                    continue;
                }

                var orderedQuestions = version.Questions.OrderBy(q => q.DisplayOrder).ToList();
                var maxScore = orderedQuestions.Sum(q => Math.Max(1, q.Points));
                var totalScore = 0;

                var attempt = new ExamAttempt
                {
                    Id = Guid.NewGuid(),
                    ExamId = version.ExamId,
                    ExamVersionId = version.Id,
                    UserId = studentId,
                    StartedAtUtc = now.AddMinutes(-20 - attemptCounter),
                    SubmittedAtUtc = now.AddMinutes(-2 - attemptCounter),
                    MaxScore = maxScore,
                    PassingScore = version.PassingScore,
                    TotalQuestions = orderedQuestions.Count
                };

                var answers = new List<ExamAnswer>();
                for (var qIdx = 0; qIdx < orderedQuestions.Count; qIdx++)
                {
                    var q = orderedQuestions[qIdx];
                    var orderedOptions = q.Options.OrderBy(o => o.DisplayOrder).ToList();
                    var correctOpt = orderedOptions.FirstOrDefault(o => o.IsCorrect);
                    var wrongOpt = orderedOptions.FirstOrDefault(o => !o.IsCorrect);

                    // Natural score variation across attempts (most pass, some miss 1-2 questions)
                    var shouldAnswerCorrectly = ((attemptCounter + qIdx) % 5) != 4;
                    var selectedOpt = shouldAnswerCorrectly
                        ? (correctOpt ?? orderedOptions.FirstOrDefault())
                        : (wrongOpt ?? correctOpt ?? orderedOptions.FirstOrDefault());

                    var isCorrect = selectedOpt is not null && selectedOpt.IsCorrect;
                    var earned = isCorrect ? Math.Max(1, q.Points) : 0;
                    totalScore += earned;

                    answers.Add(new ExamAnswer
                    {
                        Id = Guid.NewGuid(),
                        ExamAttemptId = attempt.Id,
                        ExamVersionId = version.Id,
                        ExamQuestionId = q.Id,
                        SelectedOptionId = selectedOpt?.Id,
                        IsCorrect = isCorrect,
                        EarnedPoints = earned,
                        AnsweredAtUtc = now.AddMinutes(-3 - attemptCounter)
                    });
                }

                attempt.Score = Math.Clamp(totalScore, 0, maxScore);
                dbContext.ExamAttempts.Add(attempt);
                dbContext.ExamAnswers.AddRange(answers);
                summary.ExamAttemptsCreated++;
                summary.ExamAnswersCreated += answers.Count;
                attemptCounter++;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            if (createdCredentials.Count > 0 && !string.IsNullOrWhiteSpace(credentialsOutputPath))
            {
                await WriteCredentialsFileAsync(credentialsOutputPath, createdCredentials, cancellationToken);
                summary.CredentialsOutputPath = Path.GetFullPath(credentialsOutputPath);
            }

            logger.LogInformation(
                "DemoEngagementSeeder finished: Users=+{UC}/{US}, Profiles=+{PC}, Badges=+{BC}/{BS}, Posts=+{PoC}/{PoS}, Comments=+{CC}/{CS}, Enrollments=+{EC}/{ES}, Attempts=+{AC}/{AS}",
                summary.UsersCreated.Count, summary.UsersSkipped.Count,
                summary.ProfilesCreated,
                summary.BadgeGrantsCreated, summary.BadgeGrantsSkipped,
                summary.PostsCreated, summary.PostsSkipped,
                summary.CommentsCreated, summary.CommentsSkipped,
                summary.CourseEnrollmentsCreated, summary.CourseEnrollmentsSkipped,
                summary.ExamAttemptsCreated, summary.ExamAttemptsSkipped);

            return summary;
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw;
        }
    }

    private static List<(string UserName, BadgeType Type, Guid? CommunityId, string? Credential, string? Details, BadgeExperienceProofType? Proof)>
        BuildBadgeSpecs(List<Community> activeCommunities)
    {
        var c0 = activeCommunities.FirstOrDefault(c => c.NameEn == "Backend Development") ?? activeCommunities.FirstOrDefault();
        var c1 = activeCommunities.FirstOrDefault(c => c.NameEn == "Frontend Development") ?? activeCommunities.Skip(1).FirstOrDefault() ?? c0;
        var c2 = activeCommunities.FirstOrDefault(c => c.Id != c0?.Id && c.Id != c1?.Id) ?? c0;

        return
        [
            ("omar.hassan.inst", BadgeType.Expert, c0?.Id, "شهادة تطوير ASP.NET Core متقدمة", "خبرة عملية في بناء واجهات البرمجة وتأمينها.", BadgeExperienceProofType.Certificate),
            ("nadia.salem.inst", BadgeType.Expert, c1?.Id, "ملف مشاريع React وواجهات الويب", "قيادة عدة مشاريع واجهات أمامية متكاملة.", BadgeExperienceProofType.Portfolio),
            ("karim.mansour.inst", BadgeType.Expert, c2?.Id, "خطاب خبرة في تصميم قواعد البيانات", "إشراف أكاديمي وعملي على مشاريع SQL Server.", BadgeExperienceProofType.CompanyLetter),
            ("ahmad.ali.std", BadgeType.Scholar, null, null, null, null),
            ("lina.youssef.std", BadgeType.Scholar, null, null, null, null)
        ];
    }

    private static List<(Guid UserId, Guid ItemId)> BuildRoundRobinUserItemPairs(
        IReadOnlyList<Guid> userIds,
        IReadOnlyList<Guid> itemIds,
        int targetCount)
    {
        var result = new List<(Guid, Guid)>();
        var seen = new HashSet<(Guid, Guid)>();
        if (userIds.Count == 0 || itemIds.Count == 0 || targetCount <= 0)
        {
            return result;
        }

        for (var round = 0; round < itemIds.Count && result.Count < targetCount; round++)
        {
            for (var u = 0; u < userIds.Count && result.Count < targetCount; u++)
            {
                var item = itemIds[(u + round) % itemIds.Count];
                var pair = (userIds[u], item);
                if (seen.Add(pair))
                {
                    result.Add(pair);
                }
            }
        }

        return result;
    }

    private static List<(int ItemIdx, int UserIdx)> BuildRoundRobinItemUserPairs(
        int itemCount,
        int userCount,
        int targetCount)
    {
        var result = new List<(int, int)>();
        var seen = new HashSet<(int, int)>();
        if (itemCount == 0 || userCount == 0 || targetCount <= 0)
        {
            return result;
        }

        for (var round = 0; round < userCount && result.Count < targetCount; round++)
        {
            for (var i = 0; i < itemCount && result.Count < targetCount; i++)
            {
                var u = (i + round) % userCount;
                var pair = (i, u);
                if (seen.Add(pair))
                {
                    result.Add(pair);
                }
            }
        }

        return result;
    }

    private static List<(int PostIdx, int UserIdx, int TextIdx)> BuildCommentPlan(int postCount, int userCount)
    {
        var result = new List<(int, int, int)>();
        if (postCount == 0 || userCount == 0)
        {
            return result;
        }

        // First 18 posts get 2 comments, remaining posts get 1 comment (22 posts => 40 comments)
        const int targetTotal = 40;
        for (var i = 0; i < postCount && result.Count < targetTotal; i++)
        {
            result.Add((i, (i + 1) % userCount, i % CommentPool.Length));
        }

        for (var i = 0; i < postCount && result.Count < targetTotal; i++)
        {
            result.Add((i, (i + 3) % userCount, (i + 2) % CommentPool.Length));
        }

        return result;
    }

    internal static async Task EnsureAllowedRolesExistAsync(RoleManager<IdentityRole<Guid>> roleManager)
    {
        foreach (var role in new[] { IdentityRoleInitializer.StudentRole, IdentityRoleInitializer.InstructorRole })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole<Guid>(role));
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Unable to create role '{role}': {errors}");
                }
            }
        }
    }

    internal static async Task WriteCredentialsFileAsync(
        string outputPath,
        IReadOnlyList<GeneratedCredentialEntry> entries,
        CancellationToken cancellationToken)
    {
        var fullPath = Path.GetFullPath(outputPath);
        var dir = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.Serialize(entries, JsonOptions);
        await File.WriteAllTextAsync(fullPath, json, cancellationToken);
    }

    private static async Task EstimateRelatedDataForDryRunAsync(
        ApplicationDbContext dbContext,
        Dictionary<string, ApplicationUser> existingManagedUsers,
        DemoEngagementSeedSummary summary,
        CancellationToken cancellationToken)
    {
        // Active catalog counts (read-only)
        var activeCommunities = await dbContext.Communities
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.NameEn)
            .ToListAsync(cancellationToken);

        var activeBranches = await dbContext.Branches
            .AsNoTracking()
            .Where(b => b.IsActive)
            .OrderBy(b => b.NameEn)
            .ToListAsync(cancellationToken);

        var publishedCourses = await dbContext.Courses
            .AsNoTracking()
            .Include(c => c.Lessons)
            .Where(c => c.Status == CourseStatus.Published && c.DeletedAtUtc == null)
            .OrderBy(c => c.Title)
            .Take(6)
            .ToListAsync(cancellationToken);

        var publishedVersions = await dbContext.ExamVersions
            .AsNoTracking()
            .Include(v => v.Exam)
            .Include(v => v.Questions)
            .Where(v => v.Exam.Status == ExamStatus.Published && v.Exam.DeletedAtUtc == null)
            .OrderBy(v => v.Title)
            .ThenByDescending(v => v.VersionNumber)
            .Take(4)
            .ToListAsync(cancellationToken);

        var validVersions = publishedVersions.Where(v => v.Questions.Count > 0).ToList();

        // Build virtual user IDs for users that would be created, reusing real IDs for already-existing managed users
        var allUserNames = Users.Select(u => u.UserName).ToList();
        var virtualIds = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        var realIds = new HashSet<Guid>();
        foreach (var spec in Users)
        {
            if (existingManagedUsers.TryGetValue(spec.UserName, out var existing))
            {
                virtualIds[spec.UserName] = existing.Id;
                realIds.Add(existing.Id);
            }
            else if (summary.UsersCreated.Contains(spec.UserName, StringComparer.OrdinalIgnoreCase))
            {
                virtualIds[spec.UserName] = Guid.NewGuid();
            }
        }

        var orderedIds = allUserNames.Where(virtualIds.ContainsKey).Select(n => virtualIds[n]).ToList();
        var studentIds = Users
            .Where(u => u.Role == IdentityRoleInitializer.StudentRole && virtualIds.ContainsKey(u.UserName))
            .Select(u => virtualIds[u.UserName])
            .ToList();

        // Existing records for already-existing managed users (for accurate Skip counts)
        var existingCommMemberships = realIds.Count == 0
            ? new HashSet<(Guid, Guid)>()
            : (await dbContext.CommunityMemberships.AsNoTracking()
                .Where(m => realIds.Contains(m.UserId) && m.LeftAtUtc == null)
                .Select(m => new { m.UserId, m.CommunityId })
                .ToListAsync(cancellationToken))
                .Select(x => (x.UserId, x.CommunityId))
                .ToHashSet();

        foreach (var pair in BuildRoundRobinUserItemPairs(orderedIds, activeCommunities.Select(c => c.Id).ToList(), TargetCommunityMemberships))
        {
            if (existingCommMemberships.Contains(pair)) summary.CommunityMembershipsSkipped++;
            else summary.CommunityMembershipsCreated++;
        }

        var existingBranchMemberships = realIds.Count == 0
            ? new HashSet<(Guid, Guid)>()
            : (await dbContext.BranchMemberships.AsNoTracking()
                .Where(m => realIds.Contains(m.UserId) && m.LeftAtUtc == null)
                .Select(m => new { m.UserId, m.BranchId })
                .ToListAsync(cancellationToken))
                .Select(x => (x.UserId, x.BranchId))
                .ToHashSet();

        foreach (var pair in BuildRoundRobinUserItemPairs(orderedIds, activeBranches.Select(b => b.Id).ToList(), TargetBranchMemberships))
        {
            if (existingBranchMemberships.Contains(pair)) summary.BranchMembershipsSkipped++;
            else summary.BranchMembershipsCreated++;
        }

        // Badges
        var badgeSpecs = BuildBadgeSpecs(activeCommunities);
        var existingBadges = realIds.Count == 0
            ? new List<BadgeGrant>()
            : await dbContext.BadgeGrants.AsNoTracking()
                .Where(g => realIds.Contains(g.UserId) && g.RevokedAtUtc == null)
                .ToListAsync(cancellationToken);

        foreach (var b in badgeSpecs)
        {
            if (!virtualIds.TryGetValue(b.UserName, out var uid)) continue;
            if (b.Type == BadgeType.Expert && !b.CommunityId.HasValue) continue;

            var exists = existingBadges.Any(g => g.UserId == uid && g.Type == b.Type && g.CommunityId == b.CommunityId);
            if (exists)
            {
                summary.BadgeGrantsSkipped++;
            }
            else
            {
                summary.BadgeGrantsCreated++;
                if (!string.IsNullOrWhiteSpace(b.Credential) && b.Proof.HasValue)
                {
                    summary.BadgeExperiencesCreated++;
                }
            }
        }

        // Posts
        var existingPosts = realIds.Count == 0
            ? new List<Post>()
            : await dbContext.Posts.AsNoTracking()
                .Where(p => realIds.Contains(p.AuthorId) && p.DeletedAtUtc == null)
                .ToListAsync(cancellationToken);

        var postIdByIdx = new List<(int Idx, Guid? RealPostId)>();
        for (var i = 0; i < PostSpecs.Count; i++)
        {
            var p = PostSpecs[i];
            if (!virtualIds.TryGetValue(p.Author, out var aid)) continue;

            var existing = existingPosts.FirstOrDefault(x => x.AuthorId == aid && x.Text == p.Text);
            if (existing is not null)
            {
                summary.PostsSkipped++;
                postIdByIdx.Add((i, existing.Id));
            }
            else
            {
                summary.PostsCreated++;
                postIdByIdx.Add((i, null));
            }
        }

        // Comments
        var realPostIds = postIdByIdx.Where(x => x.RealPostId.HasValue).Select(x => x.RealPostId!.Value).ToHashSet();
        var existingComments = realPostIds.Count == 0
            ? new List<Comment>()
            : await dbContext.Comments.AsNoTracking()
                .Where(c => realPostIds.Contains(c.PostId) && c.DeletedAtUtc == null)
                .ToListAsync(cancellationToken);

        var plannedComments = BuildCommentPlan(postIdByIdx.Count, orderedIds.Count);
        var commentRealIds = new List<Guid?>();
        foreach (var (postIdx, userIdx, textIdx) in plannedComments)
        {
            var realPostId = postIdByIdx[postIdx].RealPostId;
            var uid = orderedIds[userIdx];
            var text = CommentPool[textIdx];

            var existing = realPostId.HasValue
                ? existingComments.FirstOrDefault(c => c.PostId == realPostId.Value && c.AuthorId == uid && c.Text == text)
                : null;

            if (existing is not null)
            {
                summary.CommentsSkipped++;
                commentRealIds.Add(existing.Id);
            }
            else
            {
                summary.CommentsCreated++;
                commentRealIds.Add(null);
            }
        }

        // Likes & Saves
        var existingPostLikes = realPostIds.Count == 0
            ? new HashSet<(Guid, Guid)>()
            : (await dbContext.PostLikes.AsNoTracking()
                .Where(l => realPostIds.Contains(l.PostId) && realIds.Contains(l.UserId))
                .Select(l => new { l.PostId, l.UserId })
                .ToListAsync(cancellationToken))
                .Select(x => (x.PostId, x.UserId))
                .ToHashSet();

        foreach (var (postIdx, userIdx) in BuildRoundRobinItemUserPairs(postIdByIdx.Count, orderedIds.Count, TargetPostLikes))
        {
            var realPostId = postIdByIdx[postIdx].RealPostId;
            if (realPostId.HasValue && existingPostLikes.Contains((realPostId.Value, orderedIds[userIdx])))
                summary.PostLikesSkipped++;
            else
                summary.PostLikesCreated++;
        }

        var existingPostSaves = realPostIds.Count == 0
            ? new HashSet<(Guid, Guid)>()
            : (await dbContext.PostSaves.AsNoTracking()
                .Where(s => realPostIds.Contains(s.PostId) && realIds.Contains(s.UserId))
                .Select(s => new { s.PostId, s.UserId })
                .ToListAsync(cancellationToken))
                .Select(x => (x.PostId, x.UserId))
                .ToHashSet();

        foreach (var (postIdx, userIdx) in BuildRoundRobinItemUserPairs(postIdByIdx.Count, orderedIds.Count, TargetPostSaves))
        {
            var realPostId = postIdByIdx[postIdx].RealPostId;
            if (realPostId.HasValue && existingPostSaves.Contains((realPostId.Value, orderedIds[userIdx])))
                summary.PostSavesSkipped++;
            else
                summary.PostSavesCreated++;
        }

        var realCommentIdSet = commentRealIds.Where(id => id.HasValue).Select(id => id!.Value).ToHashSet();
        var existingCommentLikes = realCommentIdSet.Count == 0
            ? new HashSet<(Guid, Guid)>()
            : (await dbContext.CommentLikes.AsNoTracking()
                .Where(l => realCommentIdSet.Contains(l.CommentId) && realIds.Contains(l.UserId))
                .Select(l => new { l.CommentId, l.UserId })
                .ToListAsync(cancellationToken))
                .Select(x => (x.CommentId, x.UserId))
                .ToHashSet();

        foreach (var (commentIdx, userIdx) in BuildRoundRobinItemUserPairs(commentRealIds.Count, orderedIds.Count, TargetCommentLikes))
        {
            var realCommentId = commentRealIds[commentIdx];
            if (realCommentId.HasValue && existingCommentLikes.Contains((realCommentId.Value, orderedIds[userIdx])))
                summary.CommentLikesSkipped++;
            else
                summary.CommentLikesCreated++;
        }

        // Enrollments & LessonProgress
        var existingEnrollments = realIds.Count == 0
            ? new List<CourseEnrollment>()
            : await dbContext.CourseEnrollments.AsNoTracking()
                .Include(e => e.ProgressEntries)
                .Where(e => realIds.Contains(e.UserId) && e.LeftAtUtc == null)
                .ToListAsync(cancellationToken);

        var courseById = publishedCourses.ToDictionary(c => c.Id);
        var enrollmentPlan = BuildRoundRobinUserItemPairs(studentIds, publishedCourses.Select(c => c.Id).ToList(), TargetCourseEnrollments);
        var plannedEnrollments = new List<(CourseEnrollment? Existing, List<CourseLesson> Lessons)>();

        foreach (var (studentId, courseId) in enrollmentPlan)
        {
            var existing = existingEnrollments.FirstOrDefault(e => e.UserId == studentId && e.CourseId == courseId);
            if (existing is not null) summary.CourseEnrollmentsSkipped++;
            else summary.CourseEnrollmentsCreated++;
            plannedEnrollments.Add((existing, courseById[courseId].Lessons.OrderBy(l => l.SortOrder).ToList()));
        }

        var remainingProgress = TargetLessonProgress;
        var round = 0;
        while (remainingProgress > 0)
        {
            var any = false;
            foreach (var (existing, lessons) in plannedEnrollments)
            {
                if (remainingProgress <= 0) break;
                if (round >= lessons.Count) continue;
                any = true;
                var lesson = lessons[round];
                if (existing is not null && existing.ProgressEntries.Any(p => p.CourseLessonId == lesson.Id))
                    summary.LessonProgressSkipped++;
                else
                    summary.LessonProgressCreated++;
                remainingProgress--;
            }
            if (!any) break;
            round++;
        }

        // ExamAttempts & ExamAnswers
        var existingAttempts = realIds.Count == 0
            ? new HashSet<(Guid, Guid)>()
            : (await dbContext.ExamAttempts.AsNoTracking()
                .Where(a => realIds.Contains(a.UserId))
                .Select(a => new { a.UserId, a.ExamVersionId })
                .ToListAsync(cancellationToken))
                .Select(x => (x.UserId, x.ExamVersionId))
                .ToHashSet();

        var versionById = validVersions.ToDictionary(v => v.Id);
        foreach (var (studentId, versionId) in BuildRoundRobinUserItemPairs(studentIds, validVersions.Select(v => v.Id).ToList(), TargetExamAttempts))
        {
            if (existingAttempts.Contains((studentId, versionId)))
            {
                summary.ExamAttemptsSkipped++;
            }
            else
            {
                summary.ExamAttemptsCreated++;
                summary.ExamAnswersCreated += versionById[versionId].Questions.Count;
            }
        }
    }
}
