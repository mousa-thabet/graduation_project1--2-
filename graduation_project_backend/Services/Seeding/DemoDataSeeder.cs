using System.Text.Json;
using graduation_project_backend.Data;
using graduation_project_backend.Models.Community;
using graduation_project_backend.Models.Course;
using graduation_project_backend.Models.Exam;
using graduation_project_backend.Models.User;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace graduation_project_backend.Services.Seeding;

public static class DemoDataSeeder
{
    private const string ExistingTechCommunityNameAr = "التقنية والبرمجة";

    private static readonly string[] BlockedRemoteHostFragments =
    [
        "runasp.net",
        "monsterasp",
        "siteasp.net",
        "database.windows.net",
        "amazonaws.com",
        "azure.com"
    ];

    public static bool ShouldRunSeedDemo(IEnumerable<string>? args)
    {
        if (args is null)
        {
            return false;
        }

        return args.Any(arg =>
            string.Equals(arg?.Trim(), "--seed-demo", StringComparison.OrdinalIgnoreCase));
    }

    public static void EnsureSafeEnvironmentAndConnection(
        IHostEnvironment environment,
        string? connectionString)
    {
        if (environment.IsProduction())
        {
            throw new InvalidOperationException(
                "DemoDataSeeder is strictly forbidden in Production environment.");
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "DemoDataSeeder requires a configured local database connection string.");
        }

        if (!IsAllowedLocalConnectionString(connectionString))
        {
            throw new InvalidOperationException(
                "DemoDataSeeder refused to run because the target database host is not an allowed local instance.");
        }
    }

    public static bool IsAllowedLocalConnectionString(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return false;
        }

        var lowerRaw = connectionString.ToLowerInvariant();
        if (BlockedRemoteHostFragments.Any(lowerRaw.Contains))
        {
            return false;
        }

        if (lowerRaw.Contains("datasource=:memory:") || lowerRaw.Contains("data source=:memory:"))
        {
            return true;
        }

        string dataSource;
        try
        {
            var builder = new SqlConnectionStringBuilder(connectionString);
            dataSource = builder.DataSource?.Trim() ?? string.Empty;
        }
        catch (ArgumentException)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(dataSource))
        {
            return false;
        }

        var normalized = dataSource.ToLowerInvariant();
        if (BlockedRemoteHostFragments.Any(normalized.Contains))
        {
            return false;
        }

        if (normalized.StartsWith("tcp:", StringComparison.Ordinal))
        {
            normalized = normalized[4..];
        }

        var commaIndex = normalized.IndexOf(',');
        if (commaIndex >= 0)
        {
            normalized = normalized[..commaIndex];
        }

        var host = normalized.Split('\\')[0].Trim();
        return host is "(localdb)" or "localhost" or "127.0.0.1" or "::1" or "[::1]" or "." or "(local)";
    }

    public static async Task<DemoSeedSummary> SeedAsync(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        IHostEnvironment environment,
        string? connectionString,
        DemoDataOptions options,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        _ = options;
        EnsureSafeEnvironmentAndConnection(environment, connectionString);

        // 1. Resolve an EXISTING Instructor (preferred) or Admin author. Never create users.
        var author = await ResolveExistingAuthorAsync(userManager, roleManager);
        var now = DateTime.UtcNow;

        // 2. Seed new communities (Backend Development, Frontend Development) and branches,
        //    plus additional non-duplicate branches under existing "التقنية والبرمجة" if present.
        var (communitiesByKey, branchesByKey, techCommunityFound, commCreated, commSkipped, branchCreated, branchSkipped) =
            await SeedCommunitiesAndBranchesAsync(dbContext, now, cancellationToken);

        // 3. Seed 12 new courses (6 Backend + 6 Frontend) with 4-5 lessons each.
        var (coursesByKey, coursesCreated, coursesSkipped, lessonsCreated, lessonsSkipped) =
            await SeedCoursesAsync(dbContext, author.Id, communitiesByKey, branchesByKey, now, cancellationToken);

        // 4. Seed 8 published exams (4 Backend + 4 Frontend), 10 questions each (MultipleChoice + TrueFalse).
        var (examsCreated, examsSkipped, questionsCreated, optionsCreated) =
            await SeedExamsAsync(dbContext, author.Id, communitiesByKey, branchesByKey, coursesByKey, now, cancellationToken);

        var summary = new DemoSeedSummary(
            AuthorUserName: author.UserName ?? author.Id.ToString(),
            CommunitiesCreated: commCreated,
            CommunitiesSkipped: commSkipped,
            BranchesCreated: branchCreated,
            BranchesSkipped: branchSkipped,
            CoursesCreated: coursesCreated,
            CoursesSkipped: coursesSkipped,
            LessonsCreated: lessonsCreated,
            LessonsSkipped: lessonsSkipped,
            ExamsCreated: examsCreated,
            ExamsSkipped: examsSkipped,
            QuestionsCreated: questionsCreated,
            OptionsCreated: optionsCreated,
            TechCommunityFound: techCommunityFound);

        logger.LogInformation(
            "DemoDataSeeder finished using author '{Author}': Communities=+{CC}/{CS}, Branches=+{BC}/{BS}, Courses=+{CoC}/{CoS}, Lessons=+{LC}/{LS}, Exams=+{EC}/{ES}, Questions=+{QC}, Options=+{OC}",
            summary.AuthorUserName,
            summary.CommunitiesCreated, summary.CommunitiesSkipped,
            summary.BranchesCreated, summary.BranchesSkipped,
            summary.CoursesCreated, summary.CoursesSkipped,
            summary.LessonsCreated, summary.LessonsSkipped,
            summary.ExamsCreated, summary.ExamsSkipped,
            summary.QuestionsCreated, summary.OptionsCreated);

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
            "DemoDataSeeder requires an existing active Instructor or Admin account to author content. No new users will be created.");
    }

    private sealed record CommunitySpec(
        string Key, string NameAr, string NameEn, string DescAr, string DescEn, string Color);

    private sealed record BranchSpec(
        string Key, string CommunityKey, string NameAr, string NameEn, string DescAr, string DescEn, string[] Tags);

    private static async Task<(
        Dictionary<string, Community> Communities,
        Dictionary<string, Branch> Branches,
        bool TechCommunityFound,
        int CommCreated,
        int CommSkipped,
        int BranchCreated,
        int BranchSkipped)>
        SeedCommunitiesAndBranchesAsync(ApplicationDbContext db, DateTime now, CancellationToken ct)
    {
        var communitySpecs = new CommunitySpec[]
        {
            new("backend",
                "تطوير الخلفية",
                "Backend Development",
                "مجتمع متخصص في بناء واجهات البرمجة وقواعد البيانات والأمن والنشر باستخدام ASP.NET Core وC# وSQL Server.",
                "Focused on building APIs, databases, authentication, and deployment with ASP.NET Core, C#, and SQL Server.",
                "#0EA5E9"),
            new("frontend",
                "تطوير الواجهات",
                "Frontend Development",
                "مجتمع لتعلم بناء واجهات ويب عصرية وتفاعلية باستخدام HTML وCSS وJavaScript وTypeScript وReact.",
                "Dedicated to building modern interactive web UIs with HTML, CSS, JavaScript, TypeScript, and React.",
                "#8B5CF6")
        };

        var communities = new Dictionary<string, Community>(StringComparer.Ordinal);
        int commCreated = 0, commSkipped = 0;

        foreach (var spec in communitySpecs)
        {
            var existing = await db.Communities.FirstOrDefaultAsync(
                c => c.NameEn == spec.NameEn || c.NameAr == spec.NameAr, ct);

            if (existing is null)
            {
                existing = new Community
                {
                    Id = Guid.NewGuid(),
                    NameAr = spec.NameAr,
                    NameEn = spec.NameEn,
                    DescriptionAr = spec.DescAr,
                    DescriptionEn = spec.DescEn,
                    Color = spec.Color,
                    IsGeneral = false,
                    IsActive = true,
                    CreatedAtUtc = now.AddDays(-14)
                };
                db.Communities.Add(existing);
                await db.SaveChangesAsync(ct);
                commCreated++;
            }
            else
            {
                commSkipped++;
            }

            communities[spec.Key] = existing;
        }

        // Look up existing "التقنية والبرمجة" community without modifying or creating it.
        var existingTechCommunity = await db.Communities.FirstOrDefaultAsync(
            c => c.NameAr == ExistingTechCommunityNameAr, ct);

        bool techCommunityFound = existingTechCommunity is not null;
        if (existingTechCommunity is not null)
        {
            communities["tech"] = existingTechCommunity;
        }

        var branchSpecs = new List<BranchSpec>
        {
            // Backend Development (6 branches)
            new("be_aspnet", "backend", "ASP.NET Core وWeb API", "ASP.NET Core & Web API",
                "تصميم وبناء REST APIs، الوسطاء (Middleware)، والتحقق من الطلبات.",
                "Designing REST APIs, middleware pipelines, and request validation.",
                ["ASP.NET Core", "REST API"]),
            new("be_csharp", "backend", "C# وOOP", "C# & OOP",
                "أساسيات لغة C#، البرمجة الكائنية، البرمجة غير المتزامنة، وLINQ.",
                "C# fundamentals, object-oriented programming, async/await, and LINQ.",
                ["C#", "OOP", "LINQ"]),
            new("be_sql", "backend", "SQL Server", "SQL Server",
                "تصميم الجداول، العلاقات، التطبيع، الفهارس، وتحسين الاستعلامات.",
                "Schema design, relationships, normalization, indexing, and query tuning.",
                ["SQL Server", "Database"]),
            new("be_ef", "backend", "Entity Framework Core", "Entity Framework Core",
                "إعداد DbContext، الترحيلات، العلاقات، وتحسين أداء الاستعلامات.",
                "DbContext configuration, migrations, relationships, and EF Core performance.",
                ["EF Core", "ORM"]),
            new("be_auth", "backend", "Authentication وJWT", "Authentication & JWT",
                "المصادقة والتفويض، JWT، ASP.NET Core Identity، والصلاحيات.",
                "Authentication, authorization, JWT tokens, Identity, and role policies.",
                ["JWT", "Security"]),
            new("be_docker", "backend", "Docker والنشر", "Docker & Deployment",
                "إنشاء حاويات Docker، إعدادات البيئة، والنشر السحابي الآمن.",
                "Containerization with Docker, environment configuration, and cloud deployment.",
                ["Docker", "Deployment"]),

            // Frontend Development (6 branches)
            new("fe_html_css", "frontend", "HTML وCSS", "HTML & CSS",
                "بناء صفحات دلالية متجاوبة باستخدام Flexbox وCSS Grid.",
                "Semantic markup and responsive layouts with Flexbox and CSS Grid.",
                ["HTML", "CSS"]),
            new("fe_js", "frontend", "JavaScript", "JavaScript",
                "ES6+، الدوال، البرمجة غير المتزامنة، والتعامل مع DOM وFetch.",
                "ES6+, functions, async/await, DOM manipulation, and Fetch API.",
                ["JavaScript", "ES6"]),
            new("fe_ts", "frontend", "TypeScript", "TypeScript",
                "الأنواع الساكنة، الواجهات، Generics، وبناء كود واجهة أكثر أمانًا.",
                "Static typing, interfaces, generics, and safer frontend codebases.",
                ["TypeScript", "Types"]),
            new("fe_react", "frontend", "React", "React",
                "المكونات، Hooks، إدارة الحالة، والتكامل مع واجهات API.",
                "Components, hooks, state management, and REST API integration.",
                ["React", "Hooks"]),
            new("fe_uiux", "frontend", "UI/UX", "UI/UX",
                "أسس تصميم تجربة المستخدم، التباين، التدرج البصري، وإمكانية الوصول.",
                "User experience fundamentals, contrast, visual hierarchy, and accessibility.",
                ["UI/UX", "Accessibility"]),
            new("fe_vite", "frontend", "Vite والاختبارات", "Vite & Testing",
                "إعداد Vite، Proxy التطوير، Lint، واختبارات الوحدة للواجهات.",
                "Vite setup, dev proxying, linting, and frontend unit testing.",
                ["Vite", "Testing"])
        };

        if (techCommunityFound)
        {
            branchSpecs.AddRange(
            [
                new("tech_se", "tech", "هندسة البرمجيات", "Software Engineering",
                    "دورة حياة تطوير البرمجيات، مبادئ SOLID، وأنماط التصميم.",
                    "Software development lifecycle, SOLID principles, and design patterns.",
                    ["SOLID", "Architecture"]),
                new("tech_qa", "tech", "اختبار البرمجيات وضمان الجودة", "Software Testing & QA",
                    "اختبارات الوحدة والتكامل وضمان جودة الإصدارات.",
                    "Unit testing, integration testing, and release quality assurance.",
                    ["Testing", "QA"]),
                new("tech_sec", "tech", "أمن التطبيقات", "Application Security",
                    "حماية واجهات البرمجة من الثغرات الشائعة وفق OWASP.",
                    "Securing web applications and APIs against common OWASP vulnerabilities.",
                    ["Security", "OWASP"]),
                new("tech_git", "tech", "Git وإدارة النسخ", "Git & Version Control",
                    "إدارة الفروع، مراجعة الأكواد، وحل التعارضات باحترافية.",
                    "Branching workflows, pull requests, and conflict resolution.",
                    ["Git", "GitHub"])
            ]);
        }

        var branches = new Dictionary<string, Branch>(StringComparer.Ordinal);
        int branchCreated = 0, branchSkipped = 0;

        foreach (var spec in branchSpecs)
        {
            var community = communities[spec.CommunityKey];
            var existing = await db.Branches.FirstOrDefaultAsync(
                b => b.CommunityId == community.Id && (b.NameEn == spec.NameEn || b.NameAr == spec.NameAr), ct);

            if (existing is null)
            {
                existing = new Branch
                {
                    Id = Guid.NewGuid(),
                    CommunityId = community.Id,
                    NameAr = spec.NameAr,
                    NameEn = spec.NameEn,
                    DescriptionAr = spec.DescAr,
                    DescriptionEn = spec.DescEn,
                    TagsJson = JsonSerializer.Serialize(spec.Tags),
                    IsSystemDefined = true,
                    IsActive = true,
                    CreatedAtUtc = now.AddDays(-12)
                };
                db.Branches.Add(existing);
                await db.SaveChangesAsync(ct);
                branchCreated++;
            }
            else
            {
                branchSkipped++;
            }

            branches[spec.Key] = existing;
        }

        return (communities, branches, techCommunityFound, commCreated, commSkipped, branchCreated, branchSkipped);
    }

    private sealed record LessonSpec(string Title, int Minutes, string Notes);
    private sealed record CourseSpec(
        string Key, string CommunityKey, string BranchKey, CourseLevel Level,
        string Title, string Description, LessonSpec[] Lessons);

    private static async Task<(
        Dictionary<string, Course> Courses,
        int CoursesCreated,
        int CoursesSkipped,
        int LessonsCreated,
        int LessonsSkipped)>
        SeedCoursesAsync(
            ApplicationDbContext db,
            Guid authorId,
            Dictionary<string, Community> communities,
            Dictionary<string, Branch> branches,
            DateTime now,
            CancellationToken ct)
    {
        var specs = new CourseSpec[]
        {
            // 6 Backend Development courses
            new("be_csharp_oop", "backend", "be_csharp", CourseLevel.Beginner,
                "أساسيات C# والبرمجة الكائنية (OOP)",
                "دورة شاملة لتعلم بناء برامج منظمة بلغة C# باستخدام الأصناف والوراثة والتغليف وتعدد الأشكال.",
                [
                    new("مدخل إلى C# والأنواع الأساسية", 20, "تعرف على بناء تطبيق .NET الأول، أنواع القيم والمراجع، والتعامل مع السلاسل النصية والمصفوفات."),
                    new("الأصناف والكائنات والتغليف (Encapsulation)", 28, "كيف تصمم Class نظيفًا باستخدام Properties وConstructors وحماية الحالة الداخلية للكائن."),
                    new("الوراثة وتعدد الأشكال والواجهات (Interfaces)", 32, "فهم الفرق بين Abstract Class وInterface وتطبيق مبدأ البرمجة نحو التجريد."),
                    new("التعامل مع المجموعات وLINQ", 26, "استخدام List وDictionary وWhere وSelect وOrderBy لكتابة استعلامات مقروءة على البيانات."),
                    new("البرمجة غير المتزامنة (async / await)", 25, "فهم Task وكيفية تنفيذ عمليات الإدخال والإخراج دون حجب الخيط الرئيسي مع تمرير CancellationToken.")
                ]),
            new("be_aspnet_api", "backend", "be_aspnet", CourseLevel.Intermediate,
                "بناء RESTful Web APIs باستخدام ASP.NET Core",
                "تعلّم تصميم وتطوير واجهات برمجة احترافية تشمل Controllers وDI والوسطاء والتعامل مع الأخطاء.",
                [
                    new("معمارية ASP.NET Core ومسار الطلبات (Middleware)", 24, "كيف يمر كل طلب HTTP عبر Middleware Pipeline وأهمية ترتيب تسجيل المكونات."),
                    new("بناء Controllers وتصميم المسارات (RESTful Routing)", 26, "تحديد أفعال HTTP الصحيحة (GET, POST, PUT, DELETE) وإرجاع رموز الحالة المناسبة مثل 200 و201 و204 و404."),
                    new("حقن الاعتماديات (Dependency Injection)", 22, "فهم دورات الحياة Scoped وTransient وSingleton وتطبيقها لفصل طبقة الخدمات عن الـ Controllers."),
                    new("التحقق من المدخلات وDTOs", 25, "استخدام Data Annotations ونماذج Request/Response لمنع تسرب الكيانات الداخلية وحماية الـ API."),
                    new("التوثيق باستخدام Swagger وOpenAPI", 18, "توصيف نقاط النهاية وأنواع الاستجابات وتفعيل دعم Bearer Token داخل Swagger UI.")
                ]),
            new("be_sql_server", "backend", "be_sql", CourseLevel.Intermediate,
                "تصميم قواعد البيانات وتحسين الأداء في SQL Server",
                "من النمذجة العلائقية والتطبيع إلى الفهارس وخطط التنفيذ والمعاملات الآمنة.",
                [
                    new("مخطط الكيانات والعلاقات (ERD)", 24, "تحديد الكيانات، المفاتيح الأساسية والأجنبية، وعلاقات 1:1 و1:N وN:M مع قيود الحذف."),
                    new("التطبيع العلائقي (1NF – 3NF)", 30, "إزالة التكرار غير المرغوب وتفادي شذوذ الإضافة والتعديل والحذف في الجداول."),
                    new("كتابة استعلامات متقدمة (JOINs وGROUP BY وHAVING)", 28, "دمج الجداول واستخراج الإحصائيات والتمييز بين التصفية قبل التجميع وبعده."),
                    new("الفهارس وخطط التنفيذ (Indexing & Execution Plans)", 32, "اختيار الفهارس المركبة والمصفاة (Filtered Indexes) وموازنة سرعة القراءة مع تكلفة الكتابة."),
                    new("المعاملات ومبادئ ACID", 22, "ضمان اتساق البيانات عند العمليات المتعددة وتجنب حالات التضارب والتكرار.")
                ]),
            new("be_ef_core", "backend", "be_ef", CourseLevel.Intermediate,
                "إتقان Entity Framework Core في المشاريع الحقيقية",
                "إعداد الكيانات والقيود بـ Fluent API، إدارة Migrations، وتحسين استعلامات القراءة.",
                [
                    new("إعداد ApplicationDbContext وFluent API", 25, "فصل إعدادات الجداول في ملفات IEntityTypeConfiguration وضبط القيود والفهارس الفريدة."),
                    new("إدارة Migrations بأمان", 24, "إنشاء ومراجعة الترحيلات قبل تطبيقها وتجنب فقدان البيانات في بيئات الإنتاج."),
                    new("تحميل البيانات المرتبطة (Include / Projection)", 28, "المقارنة بين تحميل الكيانات كاملة والإسقاط المباشر بـ Select لتقليل حجم البيانات المنقولة."),
                    new("تحسين الأداء باستخدام AsNoTracking", 20, "متى نستخدم AsNoTracking في استعلامات القراءة فقط لتقليل استهلاك الذاكرة ووقت التنفيذ.")
                ]),
            new("be_auth_jwt", "backend", "be_auth", CourseLevel.Advanced,
                "المصادقة والتفويض وحماية APIs بـ JWT وIdentity",
                "بناء نظام دخول وصلاحيات متكامل يشمل ASP.NET Core Identity وClaims وPolicies وRate Limiting.",
                [
                    new("إعداد ASP.NET Core Identity وإدارة كلمات المرور", 26, "تخزين كلمات المرور عبر Hashing آمن وتفعيل سياسات القفل بعد المحاولات الفاشلة."),
                    new("توليد والتحقق من رموز JWT", 30, "بنية التوكن (Header, Payload, Signature)، ضبط Issuer وAudience ومدة الصلاحية exp وحماية المفتاح السري."),
                    new("التفويض المبني على الأدوار والسياسات (Policies)", 24, "تعريف سياسات مثل AdminOnly وExamAuthor وفرضها على المسارات الحساسة."),
                    new("حماية نقاط المصادقة من الهجمات", 22, "تطبيق Rate Limiting وCORS المقيّد وعدم تسريب الأسرار في الكود أو ملفات Git.")
                ]),
            new("be_docker_deploy", "backend", "be_docker", CourseLevel.Advanced,
                "تعبئة ونشر تطبيقات .NET باستخدام Docker",
                "تعلم كتابة Multi-stage Dockerfile وإدارة متغيرات البيئة وتأمين النشر السحابي.",
                [
                    new("مفاهيم الصور والحاويات (Images & Containers)", 20, "الفرق بين Image وContainer وطبقات البناء وإدارة المنافذ والشبكات."),
                    new("كتابة Multi-stage Dockerfile لتطبيق .NET", 28, "فصل مرحلة البناء عن مرحلة التشغيل لتقليل حجم الصورة النهائية وتعزيز الأمان."),
                    new("إدارة الإعدادات والأسرار عبر متغيرات البيئة", 22, "استخدام صيغة __ لتحويل الإعدادات المتداخلة وعدم تضمين ملفات .env داخل الصورة أو المستودع."),
                    new("فحوصات الصحة (Health Checks) وReverse Proxy", 24, "ربط نقطة /health مع Docker وNginx وتمرير Forwarded Headers بشكل صحيح.")
                ]),

            // 6 Frontend Development courses
            new("fe_html_css", "frontend", "fe_html_css", CourseLevel.Beginner,
                "تطوير واجهات متجاوبة باستخدام HTML وCSS",
                "بناء صفحات ويب حديثة تدعم العربية (RTL) وتعمل بسلاسة على جميع أحجام الشاشات.",
                [
                    new("عناصر HTML5 الدلالية (Semantic HTML)", 18, "استخدام header وnav وmain وarticle لتحسين قابلية القراءة ومحركات البحث."),
                    new("تخطيط الصفحات باستخدام Flexbox", 24, "محاذاة العناصر وتوزيع المساحات وبناء أشرطة التنقل والبطاقات بمرونة."),
                    new("تصميم الشبكات بـ CSS Grid", 28, "بناء لوحات تحكم وتخطيطات معقدة متعددة الأعمدة مع مسافات متناسقة."),
                    new("التجاوب ودعم RTL والمتغيرات اللونية", 22, "استخدام Media Queries وخصائص CSS المنطقية مثل margin-inline لدعم العربية والإنجليزية معًا.")
                ]),
            new("fe_js_modern", "frontend", "fe_js", CourseLevel.Beginner,
                "JavaScript الحديثة من الصفر إلى التطبيق العملي",
                "تغطية شاملة لميزات ES6+ والتعامل مع المصفوفات والوعود (Promises) وطلبات HTTP.",
                [
                    new("المتغيرات والنطاق والدوال السهمية", 20, "الفرق بين let وconst وvar وكيفية كتابة دوال واضحة باستخدام Arrow Functions."),
                    new("التعامل مع المصفوفات والكائنات (map, filter, reduce)", 28, "كتابة تحويلات بيانات نظيفة بدون تعديل المصفوفات الأصلية (Immutability)."),
                    new("البرمجة غير المتزامنة (Promises وasync/await)", 26, "معالجة الأخطاء بـ try/catch وإدارة عدة طلبات متوازية باستخدام Promise.all."),
                    new("جلب البيانات عبر Fetch API وAbortController", 24, "إرسال طلبات JSON وFormData ومعالجة المهلة الزمنية وإلغاء الطلبات غير المطلوبة.")
                ]),
            new("fe_ts_intro", "frontend", "fe_ts", CourseLevel.Intermediate,
                "TypeScript لتطوير واجهات موثوقة",
                "تعلم إضافة الأنواع الساكنة لاكتشاف الأخطاء مبكرًا وتحسين قابلية صيانة المشاريع.",
                [
                    new("الأنواع الأساسية وType Inference", 20, "تحديد أنواع المتغيرات والدوال وتجنب الإفراط في استخدام any."),
                    new("Interfaces وType Aliases والأنواع الاتحادية", 25, "تمثيل استجابات الـ API وحالات الواجهة (loading, success, error) بدقة."),
                    new("الأنواع العامة (Generics)", 28, "كتابة دوال ومكونات قابلة لإعادة الاستخدام مع الحفاظ على سلامة الأنواع."),
                    new("التحقق من النوع (Type Narrowing) وأفضل الممارسات", 22, "استخدام typeof وin وDiscriminated Unions لمنع أخطاء null وundefined.")
                ]),
            new("fe_react_core", "frontend", "fe_react", CourseLevel.Intermediate,
                "بناء تطبيقات React احترافية باستخدام Hooks",
                "تصميم مكونات قابلة لإعادة الاستخدام، إدارة الحالة، والتكامل النظيف مع ASP.NET Core API.",
                [
                    new("تفكيك الواجهة إلى مكونات وإدارة Props", 20, "تنظيم المجلدات وتمرير البيانات والأحداث بطريقة واضحة وسهلة الاختبار."),
                    new("إدارة الحالة المحلية (useState وuseReducer)", 28, "اختيار الأداة الأنسب لإدارة النماذج والقوائم والحالات المترابطة."),
                    new("التأثيرات الجانبية (useEffect) وتفادي التسريبات", 26, "كتابة دالة تنظيف وإلغاء الطلبات عند إزالة المكون أو تغيّر المعرفات."),
                    new("الخطافات المخصصة (Custom Hooks)", 24, "استخراج منطق المنشورات والدورات والإشعارات في Hooks مستقلة مثل useCourses."),
                    new("التكامل مع REST APIs ومعالجة الأخطاء", 25, "تحويل رموز HTTP إلى رسائل واضحة ومترجمة للمستخدم بالعربية والإنجليزية.")
                ]),
            new("fe_uiux_basics", "frontend", "fe_uiux", CourseLevel.Beginner,
                "أسس تصميم UI/UX وإمكانية الوصول",
                "كيفية تصميم واجهات واضحة وسهلة الاستخدام تراعي التباين والتنقل بلوحة المفاتيح.",
                [
                    new("التدرج البصري والطباعة والمسافات", 20, "استخدام الخطوط والأوزان والمساحات البيضاء لتوجيه عين المستخدم للمعلومات الأهم."),
                    new("الألوان والتباين وتصميم الثيمات", 22, "ضمان وضوح النصوص والأزرار في الوضع الفاتح والداكن وفق معايير WCAG."),
                    new("تجربة النماذج والرسائل التوجيهية", 24, "تقليل أخطاء الإدخال وعرض حالات التحميل والخطأ والنجاح بوضوح."),
                    new("إمكانية الوصول (Accessibility & ARIA)", 26, "دعم قارئات الشاشة والتنقل عبر Tab واستخدام سمات aria-label وrole بشكل سليم.")
                ]),
            new("fe_vite_testing", "frontend", "fe_vite", CourseLevel.Advanced,
                "إعداد Vite وLint واختبارات الوحدة للواجهات",
                "تهيئة بيئة تطوير وبناء سريعة مع Proxy محلي واختبارات موثوقة لطبقة API.",
                [
                    new("تهيئة Vite وبيئات التشغيل (.env)", 20, "الفرق بين متغيرات التطوير والبناء وكيفية تجنب تضمين أي أسرار في حزمة المتصفح."),
                    new("إعداد Vite Dev Proxy والمهلات الزمنية", 24, "توجيه طلبات /api إلى الخادم الخلفي وتجنب أخطاء CORS ومهلات رفع الملفات."),
                    new("فحص الجودة باستخدام oxlint / ESLint", 18, "اكتشاف الأخطاء المبكرة والحفاظ على اتساق أسلوب الكود عبر الفريق."),
                    new("كتابة اختبارات وحدة باستخدام node:test", 26, "عزل fetch بـ Mock للتحقق من الرؤوس والمهلات ومعالجة الأخطاء دون خادم فعلي.")
                ])
        };

        var courses = new Dictionary<string, Course>(StringComparer.Ordinal);
        int coursesCreated = 0, coursesSkipped = 0, lessonsCreated = 0, lessonsSkipped = 0;

        foreach (var spec in specs)
        {
            var community = communities[spec.CommunityKey];
            var branch = branches[spec.BranchKey];

            // Match by title + community to avoid duplicating existing courses or modifying them.
            var existing = await db.Courses.FirstOrDefaultAsync(
                c => c.CommunityId == community.Id && c.Title == spec.Title && c.DeletedAtUtc == null, ct);

            if (existing is null)
            {
                existing = new Course
                {
                    Id = Guid.NewGuid(),
                    AuthorId = authorId,
                    CommunityId = community.Id,
                    BranchId = branch.Id,
                    Level = spec.Level,
                    Title = spec.Title,
                    Description = spec.Description,
                    Status = CourseStatus.Published,
                    CreatedAtUtc = now.AddDays(-10),
                    PublishedAtUtc = now.AddDays(-9)
                };
                db.Courses.Add(existing);
                await db.SaveChangesAsync(ct);
                coursesCreated++;
            }
            else
            {
                coursesSkipped++;
            }

            for (int i = 0; i < spec.Lessons.Length; i++)
            {
                var order = i + 1;
                if (!await db.CourseLessons.AnyAsync(l => l.CourseId == existing.Id && l.SortOrder == order, ct))
                {
                    db.CourseLessons.Add(new CourseLesson
                    {
                        Id = Guid.NewGuid(),
                        CourseId = existing.Id,
                        Title = spec.Lessons[i].Title,
                        DurationMinutes = spec.Lessons[i].Minutes,
                        Notes = spec.Lessons[i].Notes,
                        SortOrder = order,
                        CreatedAtUtc = now.AddDays(-9).AddHours(i)
                    });
                    lessonsCreated++;
                }
                else
                {
                    lessonsSkipped++;
                }
            }

            await db.SaveChangesAsync(ct);
            courses[spec.Key] = existing;
        }

        return (courses, coursesCreated, coursesSkipped, lessonsCreated, lessonsSkipped);
    }

    private sealed record QuestionSpec(
        ExamQuestionType Type,
        string Text,
        string[] Options,
        int CorrectIndex,
        int Points,
        string Explanation);

    private sealed record ExamSpec(
        string CourseKey,
        string CommunityKey,
        string BranchKey,
        string Title,
        string Description,
        int DurationMinutes,
        int PassingScore,
        QuestionSpec[] Questions);

    private static QuestionSpec Mcq(string text, string[] options, int correctIndex, int points, string explanation) =>
        new(ExamQuestionType.MultipleChoice, text, options, correctIndex, points, explanation);

    private static QuestionSpec Tf(string text, bool isTrue, int points, string explanation) =>
        new(ExamQuestionType.TrueFalse, text, ["صح", "خطأ"], isTrue ? 0 : 1, points, explanation);

    private static async Task<(int ExamsCreated, int ExamsSkipped, int QuestionsCreated, int OptionsCreated)>
        SeedExamsAsync(
            ApplicationDbContext db,
            Guid authorId,
            Dictionary<string, Community> communities,
            Dictionary<string, Branch> branches,
            Dictionary<string, Course> courses,
            DateTime now,
            CancellationToken ct)
    {
        var specs = new ExamSpec[]
        {
            // 1. Backend - C# & OOP (10 questions)
            new("be_csharp_oop", "backend", "be_csharp",
                "اختبار شامل: أساسيات C# والبرمجة الكائنية",
                "يقيس إتقانك للأنواع والتغليف والوراثة وLINQ وasync/await.",
                25, 7,
                [
                    Mcq("أي مبدأ يعني إخفاء تفاصيل التنفيذ الداخلية وحماية الحالة؟", ["الوراثة", "التغليف (Encapsulation)", "تعدد الأشكال", "التجريد فقط"], 1, 1, "التغليف يقيّد الوصول المباشر للحقول عبر Properties."),
                    Mcq("كم عدد الكلاسات التي يمكن أن يرث منها كلاس واحد مباشرة في C#؟", ["كلاس واحد فقط", "كلاسان", "عدد غير محدود", "صفر"], 0, 1, "C# لا تدعم الوراثة المتعددة للكلاسات وتستخدم Interfaces بدلًا منها."),
                    Mcq("أي دالة LINQ تُستخدم لتصفية العناصر وفق شرط معين؟", ["Select", "Where", "GroupBy", "Join"], 1, 1, "Where تعيد العناصر التي تحقق الشرط فقط."),
                    Mcq("ما الكلمة المفتاحية التي تسمح بإعادة تعريف دالة في كلاس فرعي؟", ["static", "override", "sealed", "readonly"], 1, 1, "override تُستخدم لإعادة تعريف دالة virtual أو abstract."),
                    Mcq("أي نوع مجموعة يضمن تخزين أزواج مفتاح-قيمة فريدة؟", ["List<T>", "Queue<T>", "Dictionary<TKey, TValue>", "Stack<T>"], 2, 1, "Dictionary يوفر وصولًا سريعًا عبر مفتاح فريد."),
                    Mcq("ما الهدف من تمرير CancellationToken إلى الدوال غير المتزامنة؟", ["تشفير البيانات", "إلغاء العملية عند عدم الحاجة إليها", "تسريع القرص", "منع الاستثناءات تمامًا"], 1, 1, "يساعد على تحرير الموارد فور إلغاء الطلب."),
                    Mcq("أي خاصية في Class تُستخدم لضمان عدم الوراثة منه؟", ["abstract", "sealed", "partial", "internal"], 1, 1, "sealed تمنع اشتقاق أي كلاس آخر منه."),
                    Tf("يمكن لكلاس واحد في C# تنفيذ أكثر من Interface في نفس الوقت.", true, 1, "تدعم C# تنفيذ عدد غير محدود من الواجهات."),
                    Tf("استخدام async/await يُنشئ خيطًا (Thread) جديدًا دائمًا لكل عملية I/O.", false, 1, "العمليات غير المتزامنة لـ I/O لا تحجز خيطًا إضافيًا أثناء الانتظار."),
                    Tf("دالة Select في LINQ تُستخدم لتحويل شكل العناصر دون حذفها.", true, 1, "Select تقوم بعمل Projection لكل عنصر في التسلسل.")
                ]),

            // 2. Backend - ASP.NET Core & Web API (10 questions)
            new("be_aspnet_api", "backend", "be_aspnet",
                "اختبار ASP.NET Core وWeb API",
                "يغطي REST وMiddleware وDependency Injection ورموز الحالة.",
                25, 7,
                [
                    Mcq("ما رمز الحالة HTTP الأنسب عند إنشاء مورد جديد بنجاح؟", ["200 OK", "201 Created", "204 No Content", "400 Bad Request"], 1, 1, "201 يشير إلى إنشاء المورد بنجاح."),
                    Mcq("أي دورة حياة DI تنشئ نسخة واحدة لكل طلب HTTP؟", ["Transient", "Scoped", "Singleton", "Static"], 1, 1, "Scoped مناسبة لـ DbContext والخدمات المرتبطة بالطلب."),
                    Mcq("أي فعل HTTP يُستخدم عادةً لحذف مورد؟", ["GET", "POST", "DELETE", "HEAD"], 2, 1, "DELETE يعبر عن حذف المورد المطلوب."),
                    Mcq("ما الفائدة الأساسية من استخدام DTOs بدل إرجاع كيانات EF مباشرة؟", ["إبطاء الاستجابة", "منع كشف الحقول الداخلية والتحكم في العقد", "إلغاء الحاجة للتحقق", "استبدال SQL"], 1, 1, "DTOs تفصل نموذج قاعدة البيانات عن نموذج الـ API."),
                    Mcq("ما رمز الحالة الصحيح عند طلب غير مصادق عليه (دون توكن صالح)؟", ["401 Unauthorized", "403 Forbidden", "404 Not Found", "409 Conflict"], 0, 1, "401 يعني أن المستخدم لم يُثبت هويته."),
                    Mcq("ماذا يعني الرمز 403 Forbidden؟", ["المورد غير موجود", "الهوية معروفة لكن الصلاحية غير كافية", "خطأ خادم داخلي", "بيانات الطلب فارغة"], 1, 1, "403 يمنع الوصول رغم نجاح المصادقة."),
                    Mcq("ما أهمية ترتيب Middleware داخل Program.cs؟", ["لا يؤثر الترتيب", "يمر الطلب بالوسطاء بنفس ترتيب إضافتها", "يُنفذ عشوائيًا", "يؤثر فقط في Swagger"], 1, 1, "مثل وضع UseAuthentication قبل UseAuthorization."),
                    Tf("يُفضّل تسجيل ApplicationDbContext بدورة حياة Singleton.", false, 1, "DbContext ليس آمنًا لتعدد الخيوط ويجب أن يكون Scoped."),
                    Tf("يمكن لـ ASP.NET Core استخدام Data Annotations للتحقق التلقائي من نماذج الطلب.", true, 1, "[ApiController] يعيد 400 تلقائيًا عند فشل ModelState."),
                    Tf("من الصحيح إرجاع 204 No Content مع رسالة نجاح فارغة عند الحذف الناجح.", true, 1, "204 تعني نجاح العملية دون جسم استجابة.")
                ]),

            // 3. Backend - SQL Server (10 questions)
            new("be_sql_server", "backend", "be_sql",
                "اختبار SQL Server وتصميم قواعد البيانات",
                "يقيس فهمك للتطبيع والقيود وJOINs والفهارس ومبادئ ACID.",
                25, 7,
                [
                    Mcq("أي JOIN يُرجع جميع الصفوف من الجدول الأيسر مع المطابقة من الأيمن؟", ["INNER JOIN", "LEFT JOIN", "CROSS JOIN", "SELF JOIN"], 1, 1, "الصفوف غير المطابقة تأخذ NULL للأعمدة اليمنى."),
                    Mcq("أي قيد يمنع وجود قيم مكررة في عمود البريد الإلكتروني؟", ["CHECK", "UNIQUE", "DEFAULT", "FOREIGN KEY"], 1, 1, "UNIQUE يضمن تفرد القيم."),
                    Mcq("أي حرف في ACID يرمز إلى الديمومة (Durability)؟", ["A", "C", "I", "D"], 3, 1, "بعد Commit تبقى التغييرات محفوظة حتى لو انقطع النظام."),
                    Mcq("أي عبارة تُستخدم لتصفية المجموعات الناتجة عن GROUP BY؟", ["WHERE", "HAVING", "DISTINCT", "OFFSET"], 1, 1, "HAVING تعمل بعد التجميع."),
                    Mcq("ما الغرض من المفتاح الأجنبي (Foreign Key)؟", ["تسريع البحث فقط", "ضمان السلامة المرجعية بين الجداول", "حذف الصفوف تلقائيًا", "تشفير الأعمدة"], 1, 1, "يمنع إدخال مرجع غير موجود."),
                    Mcq("أي مستوى تطبيع يزيل الاعتمادات الجزئية على جزء من مفتاح مركب؟", ["1NF", "2NF", "3NF", "BCNF"], 1, 1, "التطبيع الثاني يعالج الاعتماد الجزئي."),
                    Mcq("ما الأثر الجانبي لإضافة عدد مفرط من الفهارس على جدول كثير الكتابة؟", ["تسريع INSERT", "إبطاء عمليات INSERT وUPDATE وDELETE", "إلغاء الحاجة للمفاتيح", "تقليل الحجم"], 1, 1, "يجب تحديث كل فهرس عند تعديل البيانات."),
                    Tf("تعمل جملة WHERE على تصفية الصفوف قبل تنفيذ GROUP BY.", true, 1, "WHERE تقلل الصفوف الداخلة للتجميع."),
                    Tf("الفهرس العنقودي (Clustered Index) يمكن إنشاء أكثر من واحد منه لكل جدول.", false, 1, "الجدول يملك ترتيبًا فيزيائيًا واحدًا فقط."),
                    Tf("حذف سجل مرتبط بـ Restrict Delete يمنع الحذف إذا وُجدت سجلات تابعة.", true, 1, "يضمن عدم بقاء بيانات يتيمة.")
                ]),

            // 4. Backend - Auth & JWT (10 questions)
            new("be_auth_jwt", "backend", "be_auth",
                "اختبار المصادقة وأمن JWT وDocker",
                "تقييم متقدم لمفاهيم JWT وASP.NET Identity وأمن الحاويات.",
                25, 7,
                [
                    Mcq("ما هي الأجزاء الثلاثة لرمز JWT بالترتيب؟", ["Payload, Header, Key", "Header, Payload, Signature", "Body, Token, Salt", "Issuer, Claim, Hash"], 1, 1, "تُفصل بنقطتين وتُرمّز بـ Base64Url."),
                    Mcq("أي ادعاء (Claim) في JWT يحدد وقت انتهاء صلاحية التوكن؟", ["iss", "aud", "exp", "jti"], 2, 1, "exp يمثل Unix timestamp للانتهاء."),
                    Mcq("أين يجب تخزين مفتاح توقيع JWT في بيئة الإنتاج؟", ["داخل Program.cs", "في appsettings.json المرفوع لـ Git", "في متغيرات البيئة أو Secret Manager", "في Frontend"], 2, 1, "الأسرار لا تُرفع أبدًا إلى مستودع Git."),
                    Mcq("لماذا نستخدم Multi-stage build في Dockerfile؟", ["لزيادة حجم الصورة", "لتقليل حجم صورة التشغيل وإزالة أدوات البناء", "لتشغيل قاعدتي بيانات", "لتعطيل HTTPS"], 1, 1, "تحسن الأمان وسرعة النشر."),
                    Mcq("كيف تتحول قيمة المتغير OpenAI__ApiKey في ASP.NET Core؟", ["OpenAI/ApiKey", "OpenAI:ApiKey", "OpenAI.ApiKey", "OpenAI-ApiKey"], 1, 1, "الشرطتان السفليتان __ تُمثلان الفاصل الهرمي : في Configuration."),
                    Mcq("ما فائدة Rate Limiting على مسارات تسجيل الدخول؟", ["زيادة سرعة قاعدة البيانات", "تقليل خطر هجمات التخمين العنيف (Brute Force)", "تمديد صلاحية JWT", "تعطيل CORS"], 1, 1, "يقيّد عدد الطلبات خلال فترة زمنية."),
                    Mcq("أي سياسة CORS أكثر أمانًا للإنتاج؟", ["AllowAnyOrigin مع كل شيء", "تحديد قائمة Origins معروفة فقط", "تعطيل المصادقة", "قبول جميع المنافذ"], 1, 1, "يقلل مخاطر الطلبات من نطاقات غير موثوقة."),
                    Tf("محتوى Payload داخل JWT مشفّر ولا يمكن قراءته دون المفتاح السري.", false, 1, "Payload مرمّز بـ Base64Url فقط وليس مشفرًا؛ التوقيع يحميه من التعديل."),
                    Tf("لا يجوز تخزين كلمات مرور المستخدمين كنص صريح في قاعدة البيانات.", true, 1, "يجب استخدام Password Hashing آمن مثل ASP.NET Identity."),
                    Tf("يُفضّل عدم تضمين ملف .env الفعلي داخل صورة Docker.", true, 1, "تُمرّر القيم الحساسة وقت التشغيل عبر Environment Variables.")
                ]),

            // 5. Frontend - HTML & CSS (10 questions)
            new("fe_html_css", "frontend", "fe_html_css",
                "اختبار HTML وCSS والتصميم المتجاوب",
                "يقيس إتقانك للوسوم الدلالية وFlexbox وGrid ودعم RTL.",
                20, 7,
                [
                    Mcq("أي وسم HTML5 يُستخدم لتمثيل المحتوى الرئيسي الفريد في الصفحة؟", ["<section>", "<main>", "<div>", "<span>"], 1, 1, "يساعد قارئات الشاشة على القفز مباشرة للمحتوى الرئيسي."),
                    Mcq("أي خاصية في Flexbox تتحكم في المحاذاة على المحور الرئيسي؟", ["align-items", "justify-content", "flex-wrap", "gap"], 1, 1, "justify-content تعمل على Main Axis."),
                    Mcq("أي وحدة CSS تعتمد على حجم خط العنصر الجذري (html)؟", ["em", "rem", "px", "vw"], 1, 1, "rem اختصار لـ root em."),
                    Mcq("ما السمة المطلوبة لتفعيل اتجاه العربية في عنصر html؟", ["lang=\"rtl\"", "dir=\"rtl\"", "align=\"right\"", "text=\"rtl\""], 1, 1, "dir=\"rtl\" تضبط اتجاه التخطيط من اليمين لليسار."),
                    Mcq("أي خاصية منطقية تحل محل margin-left لدعم RTL وLTR تلقائيًا؟", ["margin-inline-start", "margin-top", "padding-block", "left"], 0, 1, "الخصائص المنطقية تنعكس تلقائيًا حسب اتجاه النص."),
                    Mcq("في CSS Grid، أي خاصية تحدد قوالب الأعمدة؟", ["grid-template-rows", "grid-template-columns", "place-items", "flex-direction"], 1, 1, "تحدد عدد وعرض الأعمدة."),
                    Mcq("ما قيمة box-sizing التي تضمن حساب padding وborder ضمن العرض المحدد؟", ["content-box", "border-box", "padding-box", "margin-box"], 1, 1, "border-box تسهل بناء تخطيطات دقيقة."),
                    Tf("استخدام <button> للعناصر القابلة للنقر أفضل من <div> من ناحية إمكانية الوصول.", true, 1, "الزر يدعم لوحة المفاتيح والتركيز افتراضيًا."),
                    Tf("تعمل Media Queries فقط على الهواتف الذكية ولا تعمل مع الشاشات العريضة.", false, 1, "تعمل مع أي حجم شاشة أو نوع وسائط."),
                    Tf("المتغيرات اللونية في CSS تُعرّف عادةً داخل :root وتُستخدم عبر var().", true, 1, "تسهل بناء الثيمات وتحديث الألوان مركزياً.")
                ]),

            // 6. Frontend - JavaScript (10 questions)
            new("fe_js_modern", "frontend", "fe_js",
                "اختبار JavaScript الحديثة (ES6+)",
                "يغطي النطاق والمصفوفات وPromises وFetch API.",
                20, 7,
                [
                    Mcq("أي دالة مصفوفة تعيد مصفوفة جديدة بعد تحويل كل عنصر؟", ["forEach", "map", "find", "some"], 1, 1, "map ترجع مصفوفة بنفس الطول بعد تطبيق الدالة."),
                    Mcq("ما ناتج مقارنة === في JavaScript؟", ["مقارنة القيمة فقط", "مقارنة القيمة والنوع معًا", "إسناد قيمة", "تحويل النوع تلقائيًا"], 1, 1, "=== مقارنة صارمة دون تحويل ضمني."),
                    Mcq("أي دالة تُستخدم لإيقاف طلب fetch جاري التنفيذ؟", ["AbortController.abort()", "window.stop()", "fetch.cancel()", "promise.close()"], 0, 1, "تمرير signal ثم استدعاء abort() يلغي الطلب."),
                    Mcq("ماذا ترجع الدالة async دائمًا؟", ["قيمة رقمية", "Promise", "مصفوفة", "undefined"], 1, 1, "أي دالة async تلف قيمتها المعادة داخل Promise."),
                    Mcq("أي كلمة مفتاحية تمنع إعادة إسناد قيمة جديدة للمتغير؟", ["let", "var", "const", "static"], 2, 1, "const تمنع إعادة الإسناد للمرجع."),
                    Mcq("عند إرسال FormData عبر fetch، ماذا نفعل برأس Content-Type؟", ["نضبطه يدويًا application/json", "نترك المتصفح يضبطه مع boundary تلقائيًا", "نحذف جسم الطلب", "نرسله في URL"], 1, 1, "الضبط اليدوي يُفسد قيمة boundary."),
                    Mcq("أي دالة مصفوفة تتحقق إن كان عنصر واحد على الأقل يحقق الشرط؟", ["every", "some", "reduce", "slice"], 1, 1, "some ترجع true عند أول مطابقة."),
                    Tf("تعمل let وconst بنطاق الكتلة (Block Scope) بخلاف var.", true, 1, "هذا يمنع أخطاء التسرب خارج if وfor."),
                    Tf("تعدّل دالة filter() المصفوفة الأصلية مباشرةً.", false, 1, "filter() تعيد مصفوفة جديدة ولا تغيّر الأصل."),
                    Tf("يمكن استخدام Promise.all لتشغيل عدة طلبات مستقلة بالتوازي.", true, 1, "تنتظر اكتمال جميع الوعود وتعيد نتائجها كمصفوفة.")
                ]),

            // 7. Frontend - React & TypeScript (10 questions)
            new("fe_react_core", "frontend", "fe_react",
                "اختبار React وHooks وTypeScript",
                "يقيس مهارات بناء المكونات وإدارة الحالة والأنواع الساكنة.",
                25, 7,
                [
                    Mcq("ما الغرض من مفتاح key عند عرض قائمة عناصر في React؟", ["تغيير اللون", "مساعدة React في تتبع العناصر وتحديثها بكفاءة", "تشفير البيانات", "تفعيل CSS"], 1, 1, "المفتاح الفريد يمنع إعادة الرسم الخاطئة."),
                    Mcq("أي Hook يُستخدم لتثبيت مرجع دالة وتجنب إعادة إنشائها بلا داعٍ؟", ["useState", "useCallback", "useRef", "useEffect"], 1, 1, "useCallback تحفظ الدالة حسب الاعتمادات."),
                    Mcq("ماذا تعني مصفوفة الاعتمادات الفارغة [] في useEffect؟", ["تشغيل بعد كل Render", "تشغيل مرة واحدة عند التركيب", "عدم التشغيل أبدًا", "تشغيل عند الخطأ فقط"], 1, 1, "لا توجد اعتمادات تعيد تشغيل التأثير."),
                    Mcq("أي نوع في TypeScript أكثر أمانًا من any عند عدم معرفة الشكل؟", ["unknown", "object", "never", "void"], 0, 1, "unknown يجبرك على التحقق من النوع قبل استخدامه."),
                    Mcq("لماذا نفضّل Custom Hooks في المشاريع الكبيرة؟", ["لتعطيل الحالة", "لعزل وإعادة استخدام المنطق بين المكونات", "لاستبدال HTML", "لتسريع DNS"], 1, 1, "تحسن تنظيم الكود وتقلل التكرار."),
                    Mcq("أي طريقة صحيحة لتحديث كائن داخل useState؟", ["state.name = 'a'", "setState(prev => ({ ...prev, name: 'a' }))", "delete state.name", "return state"], 1, 1, "يجب تمرير نسخة جديدة حتى يرصد React التغيير."),
                    Mcq("في TypeScript، ما فائدة Generics؟", ["إزالة جميع الأنواع", "كتابة مكونات ودوال مرنة وآمنة نوعيًا", "منع الـ API", "تشغيل المتصفح"], 1, 1, "تسمح بتمرير نوع كمعامل."),
                    Tf("لا يجوز استدعاء React Hooks داخل جمل شرطية if أو حلقات for.", true, 1, "يجب استدعاؤها دائمًا بنفس الترتيب في المستوى الأعلى للمكون."),
                    Tf("يتم تشغيل فحوصات أنواع TypeScript تلقائيًا داخل المتصفح وقت التنفيذ.", false, 1, "تُفحص وقت البناء وتُزال الأنواع عند التحويل إلى JavaScript."),
                    Tf("تمرير دالة cleanup من useEffect يمنع تحديث حالة مكون تم تفكيكه.", true, 1, "تُستخدم لإلغاء المؤقتات والاشتراكات وطلبات fetch.")
                ]),

            // 8. Frontend - Vite, Testing & UI/UX (10 questions)
            new("fe_vite_testing", "frontend", "fe_vite",
                "اختبار Vite والاختبارات وإمكانية الوصول",
                "تقييم شامل لبيئة التطوير الحديثة والاختبارات وتجربة المستخدم.",
                20, 7,
                [
                    Mcq("أي بادئة يجب إضافتها لمتغيرات البيئة لتظهر داخل كود Vite في المتصفح؟", ["REACT_", "VITE_", "PUBLIC_", "API_"], 1, 1, "Vite يكشف فقط المتغيرات التي تبدأ بـ VITE_."),
                    Mcq("ما الفائدة الأساسية من إعداد server.proxy في vite.config.js؟", ["ضغط الصور", "توجيه طلبات /api محليًا وتجنب مشاكل CORS", "إنشاء قاعدة بيانات", "تشفير JWT"], 1, 1, "يجعل الطلبات تبدو من نفس الأصل أثناء التطوير."),
                    Mcq("لماذا نضبط timeout وproxyTimeout في Proxy عند رفع ملفات؟", ["لمنع انقطاع الاتصال قبل اكتمال الرفع", "لتقليل جودة الصور", "لإلغاء TLS", "لتسريع الخطوط"], 0, 1, "المهلات القصيرة تسبب إلغاء الاتصال ECANCELED."),
                    Mcq("أي سمة ARIA تخبر قارئ الشاشة بعرض رسالة خطأ فور ظهورها؟", ["role=\"alert\"", "aria-hidden=\"true\"", "tabIndex=\"-1\"", "alt=\"\""], 0, 1, "role=\"alert\" تُعلن للمستخدم فورًا."),
                    Mcq("ما الغرض من استخدام Mock لدالة fetch في اختبارات الوحدة؟", ["الاتصال بالإنتاج", "اختبار المنطق بسرعة واستقرار دون شبكة خارجية", "حذف الكود", "نشر التطبيق"], 1, 1, "يسمح باختبار النجاح والأخطاء والمهلات بسهولة."),
                    Mcq("ماذا يجب أن نفعل بملف .env.local؟", ["رفعه إلى GitHub", "إبقاءه خارج Git عبر .gitignore", "وضعه داخل public/", "مشاركته علنًا"], 1, 1, "يحتوي إعدادات محلية خاصة بكل مطوّر."),
                    Mcq("أي عنصر يحسّن تجربة المستخدم عند فشل طلب الشبكة؟", ["ترك الصفحة فارغة", "عرض رسالة عربية واضحة وزر إعادة المحاولة", "إغلاق المتصفح", "طباعة الـ Stack Trace"], 1, 1, "يوضح الخطأ ويوفر مسارًا للحل."),
                    Tf("يجب وضع مفاتيح OpenAI أو أسرار الخادم في متغيرات VITE_ داخل Frontend.", false, 1, "كل متغيرات VITE_ مكشوفة في حزمة المتصفح."),
                    Tf("تضمين aria-label للأزرار التي تحتوي أيقونة فقط يحسّن إمكانية الوصول.", true, 1, "يوفر وصفًا نصيًا لقارئات الشاشة."),
                    Tf("يجب التحقق من نجاح lint وbuild والاختبارات قبل رفع التعديلات إلى الإنتاج.", true, 1, "يقلل احتمالية الأعطال وقت التشغيل.")
                ])
        };

        int examsCreated = 0, examsSkipped = 0, questionsCreated = 0, optionsCreated = 0;

        foreach (var spec in specs)
        {
            var community = communities[spec.CommunityKey];
            var branch = branches[spec.BranchKey];
            var course = courses[spec.CourseKey];

            var existingVersion = await db.ExamVersions
                .Include(v => v.Exam)
                .FirstOrDefaultAsync(v =>
                    v.Title == spec.Title &&
                    v.VersionNumber == 1 &&
                    v.Exam.CommunityId == community.Id &&
                    v.Exam.DeletedAtUtc == null, ct);

            if (existingVersion is not null)
            {
                examsSkipped++;
                continue;
            }

            var exam = new Exam
            {
                Id = Guid.NewGuid(),
                AuthorId = authorId,
                CommunityId = community.Id,
                BranchId = branch.Id,
                CourseId = course.Id,
                Status = ExamStatus.Published,
                MaxAttempts = 3,
                ShowResultsImmediately = true,
                ShowCorrectAnswers = true,
                CreatedAtUtc = now.AddDays(-7),
                PublishedAtUtc = now.AddDays(-6)
            };
            db.Exams.Add(exam);

            var version = new ExamVersion
            {
                Id = Guid.NewGuid(),
                ExamId = exam.Id,
                VersionNumber = 1,
                Title = spec.Title,
                Description = spec.Description,
                DurationMinutes = spec.DurationMinutes,
                TotalPoints = spec.Questions.Sum(q => q.Points),
                PassingScore = spec.PassingScore,
                CreatedAtUtc = now.AddDays(-7)
            };
            db.ExamVersions.Add(version);
            await db.SaveChangesAsync(ct);
            examsCreated++;

            for (int qIdx = 0; qIdx < spec.Questions.Length; qIdx++)
            {
                var qSpec = spec.Questions[qIdx];
                var question = new ExamQuestion
                {
                    Id = Guid.NewGuid(),
                    ExamVersionId = version.Id,
                    DisplayOrder = qIdx + 1,
                    Type = qSpec.Type,
                    Points = qSpec.Points,
                    Text = qSpec.Text,
                    Explanation = qSpec.Explanation
                };
                db.ExamQuestions.Add(question);
                await db.SaveChangesAsync(ct);

                Guid? correctOptionId = null;
                for (int oIdx = 0; oIdx < qSpec.Options.Length; oIdx++)
                {
                    var isCorrect = oIdx == qSpec.CorrectIndex;
                    var option = new ExamQuestionOption
                    {
                        Id = Guid.NewGuid(),
                        ExamQuestionId = question.Id,
                        DisplayOrder = oIdx + 1,
                        Text = qSpec.Options[oIdx],
                        IsCorrect = isCorrect
                    };
                    db.ExamQuestionOptions.Add(option);
                    optionsCreated++;
                    if (isCorrect)
                    {
                        correctOptionId = option.Id;
                    }
                }
                await db.SaveChangesAsync(ct);

                question.CorrectOptionId = correctOptionId;
                await db.SaveChangesAsync(ct);
                questionsCreated++;
            }
        }

        return (examsCreated, examsSkipped, questionsCreated, optionsCreated);
    }
}
