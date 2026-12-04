# ملخص مراجعة Read-Only — Study Sessions Batch 1

## نطاق المراجعة

تمت مراجعة الكود الفعلي للدفعة الأولى من Study Sessions، بما في ذلك:

- `Models/Study/StudySession.cs`
- `Models/Study/StudySessionSegment.cs`
- جميع Enums الخاصة بالدفعة
- `Data/Configurations/StudySessionConfiguration.cs`
- `Data/Configurations/StudySessionSegmentConfiguration.cs`
- `Data/ApplicationDbContext.cs`
- `Models/User/ApplicationUser.cs`
- ملف المشروع وإعدادات EF Core وSQL Server

لم يتم تنفيذ أي Migration أو Database Update أو تعديل على Frontend أو Commit أو Push.

## نتيجة Build

تم تنفيذ:

```powershell
dotnet build graduation_project_backend.csproj --no-restore
```

والنتيجة:

- Build ناجح.
- Target Framework: `.NET 10`.
- نجاح Build يثبت سلامة الترجمة فقط، ولا يثبت صحة Schema أو Migrations أو البيانات المخزنة.

## النتائج الرئيسية

### 1. وقت بدء المقطع — High

`StudySessionSegment.StartedAtUtc` من النوع `DateTime` غير القابل لـ null، ومطلوب في Configuration.

المراجع:

- `Models/Study/StudySessionSegment.cs:10`
- `Data/Configurations/StudySessionSegmentConfiguration.cs:26-27`

هذا التصميم مناسب إذا كان المقطع يمثل سجل تنفيذ فعلي بدأ بالفعل. لكنه لا يسمح بتمثيل مقطع مستقبلي دون وضع وقت بدء غير حقيقي.

التوصية:

- إما جعل الحقل nullable إذا كانت المقاطع المستقبلية تُنشأ مسبقًا.
- أو عدم إنشاء سجل `StudySessionSegment` إلا عند بدء التنفيذ، والاحتفاظ بالمقاطع المستقبلية داخل Snapshot الخطة.

### 2. `PlanSegmentsJson` — Medium

الحقل مطلوب وحده الأقصى 4000 حرف.

المراجع:

- `Models/Study/StudySession.cs:17`
- `Data/Configurations/StudySessionConfiguration.cs:24-26`

الحد غالبًا كافٍ لخطة من 8 مقاطع بالشكل الحالي، لكنه لا يضمن الكفاية مع توسع النموذج. كما أن EF Core وSQL Server لا يتحققان من صحة JSON أو من مطابقة بنيته للمخطط المطلوب.

التوصية:

- استخدام DTO أو Schema typed للتحقق قبل الحفظ.
- التحقق من البنية والقيم، وليس فقط طول النص.
- دراسة إضافة `ISJSON` كقيد إذا كان مناسبًا لاستراتيجية المشروع.

### 3. `SoundIdsJson` — Medium

الحقل اختياري وحده الأقصى 2000 حرف، لذلك يدعم عدم وجود أصوات عبر `NULL` أو قيمة فارغة بحسب سياسة التطبيق.

المراجع:

- `Models/Study/StudySessionSegment.cs:14`
- `Data/Configurations/StudySessionSegmentConfiguration.cs:23-24`

لا توجد معالجة مضمونة لصحة JSON أو صحة معرفات الأصوات أو ملكيتها. الحد مناسب غالبًا لقائمة صغيرة من IDs، لكنه قد يصبح ضيقًا عند التوسع.

التوصية:

- توحيد تمثيل عدم وجود أصوات، مثل اعتماد `[]` أو `NULL`.
- التحقق من JSON ومن كل ID قبل الحفظ.
- التحقق من وجود الأصوات وصلاحية استخدامها.

### 4. الفهرس المفلتر الفريد — سليم

الفهرس الفريد على `UserId` يستخدم الشرط:

```sql
[Status] IN ('Running', 'Paused')
```

وهو متوافق مع `HasConversion<string>()` وقيم Enum المخزنة نصيًا.

المراجع:

- `Data/Configurations/StudySessionConfiguration.cs:34-41`

الفهرس يمنع وجود أكثر من جلسة `Running` أو `Paused` للمستخدم نفسه، مع السماح بجلسات تاريخية بحالات `Completed` و`Abandoned`.

يوجد أيضًا فهرس غير فريد على `(UserId, Status)` بنفس الفلتر، ويبدو زائدًا غالبًا لأن الفهرس الفريد على `UserId` يغطي الحاجة الأساسية.

تصنيف الفهرس الزائد: Low.

### 5. التكرار بين بيانات الخطة والأصوات — Medium

`PlanSegmentsJson` يحفظ Snapshot للخطة على مستوى الجلسة، بينما `SoundIdsJson` يحفظ أصوات المقطع على مستوى `StudySessionSegment`.

لا يوجد قيد يمنع اختلاف البيانات بين الحقلين إذا تم تخزين الأصوات في كليهما.

التوصية:

- تحديد مصدر الحقيقة بوضوح.
- اعتبار Snapshot نسخة تاريخية غير قابلة للتعديل بعد بدء الجلسة.
- تحديد ما إذا كانت الأصوات جزءًا من Snapshot فقط أو من سجل التنفيذ فقط.

## Check Constraints

### القيود السليمة

- `Status` محصور في: `Running`, `Paused`, `Completed`, `Abandoned`.
- `Kind` محصور في: `Study`, `Break`.
- `CompletionState` محصور في: `Completed`, `Skipped`, `Interrupted`.
- `Sequence >= 0`.
- `PlannedMinutes BETWEEN 5 AND 180`.
- `ActualSeconds >= 0`.
- `EndedAtUtc IS NULL OR EndedAtUtc >= StartedAtUtc`.

القيم النصية متوافقة مع تخزين الـ Enums باستخدام `HasConversion<string>()`.

### القيود الناقصة — Medium

قيود التاريخ الحالية تمنع الترتيب الزمني غير الصحيح، لكنها لا تفرض دورة حياة كاملة، مثل:

- منع `EndedAtUtc` للجلسة النشطة.
- إلزام الجلسة المكتملة أو المتروكة بوقت نهاية.
- إلزام المقطع المكتمل أو المتوقف بوقت نهاية.
- ربط `ActualSeconds` بحالة المقطع ومدته.
- منع مقطع له مدة فعلية دون وقت بدء.

## العلاقات والفهارس

- `ApplicationUser` يستخدم `Guid`، وهو متوافق مع `StudySession.UserId`.
- العلاقة بين المستخدم والجلسات تستخدم `DeleteBehavior.Restrict`، وهو مناسب للحفاظ على السجل التاريخي.
- العلاقة بين الجلسة والمقاطع تستخدم `DeleteBehavior.Cascade`، وهو مناسب لأن المقاطع تابعة للجلسة.
- الفهرس الفريد `(StudySessionId, Sequence)` يمنع تكرار ترتيب المقاطع داخل الجلسة.
- الفهارس الحالية متوافقة مبدئيًا مع SQL Server وEF Core.
- لا توجد علاقة أو DbSet ناقصة مؤكدة ضمن نطاق هذه الدفعة.

## ApplicationDbContext

يحتوي على DbSets المطلوبة:

```csharp
DbSet<StudySession> StudySessions
DbSet<StudySessionSegment> StudySessionSegments
```

ويطبق Configuration تلقائيًا عبر:

```csharp
builder.ApplyConfigurationsFromAssembly(
	typeof(ApplicationDbContext).Assembly);
```

النتيجة: الإعداد صحيح ولا يتطلب تسجيلًا يدويًا إضافيًا للتكوينات.

## التصنيف النهائي للمشكلات

### High

- عدم إمكانية تمثيل مقطع مستقبلي مع `StartedAtUtc` غير nullable، إذا كان النظام ينشئ المقاطع قبل بدء تنفيذها.

### Medium

- عدم التحقق من بنية وصحة `PlanSegmentsJson`.
- عدم التحقق من `SoundIdsJson` ومعرفات الأصوات.
- احتمال تعارض Snapshot الخطة مع أصوات المقاطع.
- Check Constraints لا تفرض جميع قواعد دورة حياة الجلسة والمقطع.
- `ActualSeconds` يقبل أي قيمة غير سالبة دون ربط كافٍ بالحالة والزمن.

### Low

- الفهرس غير الفريد `(UserId, Status)` يبدو زائدًا بجانب الفهرس الفريد المفلتر على `UserId`.
- حدَا JSON قد يصبحان ضيقين عند توسع النموذج.
- `Sequence >= 0` لا يفرض تسلسلًا متصلًا أو توافقًا مع Snapshot.

### Critical

لم يتم العثور على مشكلة Critical مؤكدة في الكود الحالي.

## التعديلات المقترحة دون تنفيذ

1. حسم ما إذا كانت سجلات المقاطع تمثل تنفيذًا فعليًا فقط أو مقاطع مستقبلية أيضًا.
2. تعديل تصميم `StartedAtUtc` أو فصل الخطة عن سجلات التنفيذ حسب القرار.
3. إضافة تحقق typed لـ `PlanSegmentsJson`.
4. توحيد تمثيل عدم وجود الأصوات والتحقق من `SoundIdsJson`.
5. تحديد مصدر الحقيقة بين Snapshot الخطة وبيانات المقاطع.
6. إضافة قواعد تحقق لدورة حياة الجلسات والمقاطع.
7. مراجعة الحاجة للفهرس المركب المفلتر وحذفه إن لم تدعمه استعلامات فعلية.

## القرار المقترح

**تحتاج الدفعة إلى حسم وإصلاحات قبل الاعتماد الكامل.**

الكود يترجم بنجاح، والعلاقات والفهارس الأساسية سليمة مبدئيًا. يصبح الاعتماد المشروط ممكنًا إذا تم توثيق أن `StudySessionSegment` يمثل سجل تنفيذ فعلي فقط، وأن التحقق من JSON سيتم في طبقة الخدمة. أما الاعتماد النهائي فيتطلب حسم مشكلة المقاطع المستقبلية وإضافة قواعد تحقق واضحة للبيانات ودورة الحياة.
