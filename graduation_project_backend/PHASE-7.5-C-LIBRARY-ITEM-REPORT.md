# المرحلة السابعة — الدفعة 7.5-C
## إنشاء كيان LibraryItem وتهيئة EF Core

## 1. نطاق التنفيذ

تم تنفيذ كيان `LibraryItem` وتهيئة EF Core فقط لتمثيل عناصر مكتبة الوسائط الرسمية وعناصر المستخدم.

يدعم الكيان:

- عنصرًا رسميًا تديره الإدارة.
- عنصرًا مرفوعًا من مستخدم ومرتبطًا بمالكه.
- نوع الوسيط `Sound` أو `Scene`.
- حالات `Pending` و`Approved` و`Rejected`.
- ربطًا اختياريًا بكيان `MediaFile` للملفات الخارجية.
- عناصر مدمجة أو مولدة محليًا لا تحتاج `MediaFile`.
- أسماء عربية وإنجليزية ووصفًا اختياريًا باللغتين.

لم تشمل الدفعة:

- `UserLibrary`.
- `SessionLibrary`.
- Services أو Controllers أو DTOs.
- Upload API.
- تعديل Frontend.
- تعديل `PostMedia`.
- Migration أو Database Update.
- Commit أو Push.

## 2. الملفات التي تمت مراجعتها

### MediaFile والتخزين

- `graduation_project_backend/Models/Media/MediaFile.cs`
- `graduation_project_backend/Data/Configurations/MediaFileConfiguration.cs`
- `graduation_project_backend/Services/Media/IMediaStorage.cs`
- `graduation_project_backend/Services/Media/MediaStorageOptions.cs`
- `graduation_project_backend/Services/Media/MediaStorageKey.cs`
- `graduation_project_backend/Services/Media/LocalMediaStorage.cs`
- `graduation_project_backend/PHASE-7.5-A-LOCAL-MEDIA-STORAGE-CONTRACT-REPORT.md`
- `graduation_project_backend/PHASE-7.5-B-MEDIA-FILE-ENTITY-REPORT.md`

### Frontend analysis

- `PHASE-7-BATCH-5-STUDY-LIBRARY-MEDIA-ANALYSIS.md`

ثبت التقرير أن:

- أنواع العناصر الأساسية هي sound وscene.
- عناصر المستخدم تبدأ بحالة pending ثم تصبح approved أو rejected.
- العناصر الرسمية تدار من لوحة الإدارة في Frontend التجريبي.
- المشاهد الرسمية في المسار الحالي فيديو، بينما مشاهد المستخدم قد تكون صورة أو فيديو.
- الاسم العربي مطلوب في الرفع الرسمي، والاسم الإنجليزي اختياري.
- بعض أصوات ومشاهد المنصة مدمجة/مولدة محليًا ولا تحتاج ملفًا ثنائيًا.
- لا توجد حاجة إلى تكرار `StorageKey` أو `ContentType` أو `SizeBytes` داخل LibraryItem، لأنها تخص MediaFile.

### نماذج وتهيئات Backend

- `graduation_project_backend/Models/User/ApplicationUser.cs`
- `graduation_project_backend/Models/Content/PostMedia.cs`
- `graduation_project_backend/Data/Configurations/PostMediaConfiguration.cs`
- `graduation_project_backend/Data/Configurations/StudySessionConfiguration.cs`
- `graduation_project_backend/Data/ApplicationDbContext.cs`
- `graduation_project_backend/Models/Badge/BadgeRequestStatus.cs`

## 3. الملفات الجديدة والمعدلة

### ملفات جديدة

1. `graduation_project_backend/Models/Media/LibraryItem.cs`
2. `graduation_project_backend/Models/Media/LibraryMediaType.cs`
3. `graduation_project_backend/Models/Media/LibraryItemSource.cs`
4. `graduation_project_backend/Models/Media/LibraryItemReviewStatus.cs`
5. `graduation_project_backend/Data/Configurations/LibraryItemConfiguration.cs`
6. `graduation_project_backend/PHASE-7.5-C-LIBRARY-ITEM-REPORT.md`

### ملف معدل

- `graduation_project_backend/Data/ApplicationDbContext.cs`
  - إضافة `DbSet<LibraryItem> LibraryItems`.
  - التهيئة تُكتشف تلقائيًا بواسطة `ApplyConfigurationsFromAssembly`.

### ملفات لم تُعدل

- Frontend بالكامل.
- `MediaFile` وتهيئته.
- `PostMedia` وتهيئته.
- عقد التخزين المحلي.
- `Program.cs` و`appsettings`.
- أي Controller أو Service أو DTO.

## 4. كيان LibraryItem وحقوله

المسار:

```text
Models/Media/LibraryItem.cs
```

الحقول:

| الحقل | النوع | المعنى |
|---|---|---|
| `Id` | `Guid` | المعرف الداخلي لعنصر المكتبة |
| `MediaFileId` | `Guid?` | ملف خارجي اختياري، للعنصر الذي يحتاج تخزينًا ثنائيًا |
| `OwnerUserId` | `Guid?` | مالك العنصر عند كونه مرفوعًا من مستخدم |
| `MediaType` | `LibraryMediaType` | `Sound` أو `Scene` |
| `Source` | `LibraryItemSource` | `Official` أو `User` |
| `ReviewStatus` | `LibraryItemReviewStatus` | `Pending` أو `Approved` أو `Rejected` |
| `NameAr` | `string` | الاسم العربي المطلوب |
| `NameEn` | `string?` | الاسم الإنجليزي الاختياري وفق Frontend الحالي |
| `DescriptionAr` | `string?` | وصف عربي اختياري |
| `DescriptionEn` | `string?` | وصف إنجليزي اختياري |
| `ReviewReason` | `string?` | سبب الرفض عند الحاجة |
| `CreatedAtUtc` | `DateTime` | وقت الإنشاء بتوقيت UTC |
| `ReviewedAtUtc` | `DateTime?` | وقت المراجعة، إن تمت |

لا يكرر الكيان بيانات `MediaFile` التالية:

- `StorageKey`.
- `OriginalFileName`.
- `ContentType`.
- `SizeBytes`.
- `DurationSeconds`.
- `CreatedAtUtc` الخاص بالملف.

## 5. Enums

### `LibraryMediaType`

```csharp
Sound = 1,
Scene = 2
```

### `LibraryItemSource`

```csharp
Official = 1,
User = 2
```

### `LibraryItemReviewStatus`

```csharp
Pending = 1,
Approved = 2,
Rejected = 3
```

تم تخزين هذه القيم في قاعدة البيانات كنصوص، وفق نمط التهيئات الموجودة في المشروع.

## 6. العلاقات

### MediaFile

العلاقة:

```text
LibraryItem.MediaFileId -> MediaFile.Id
```

- العلاقة اختيارية لأن بعض العناصر المدمجة في Frontend مولدة محليًا ولا تحتاج ملفًا.
- الحذف مضبوط على `DeleteBehavior.Restrict`.
- حذف `MediaFile` لا يحذف `LibraryItem` تلقائيًا.
- حذف `LibraryItem` لا يستدعي حذف الملف الفيزيائي؛ لا توجد خدمة حذف في هذا النطاق.
- أضيف فهرس عادي على `MediaFileId`.
- لم يُفرض Unique Index لأن التحليل الحالي لا يثبت أن ملفًا واحدًا لا يمكن إعادة استخدامه بين أكثر من عنصر، ولأن العلاقة one-to-one لم تعتمد.

### ApplicationUser

العلاقة:

```text
LibraryItem.OwnerUserId -> ApplicationUser.Id
```

- `OwnerUserId` اختياري للأصل الرسمي.
- عنصر `User` يجب أن يملك OwnerUserId.
- عنصر `Official` لا يملك OwnerUserId في هذا التصميم.
- الحذف مضبوط على `DeleteBehavior.Restrict` حتى لا يؤدي حذف المستخدم إلى حذف عناصر المكتبة تلقائيًا.
- لم تتم إضافة `AdminCreatedBy` لأن المشروع الحالي والتحليل لا يثبتان الحاجة إليه.

### PostMedia

لم تتم إضافة أي علاقة بين `LibraryItem` و`PostMedia`، ولم يتم تعديل `PostMedia` أو تهيئته.

## 7. الفهارس

تم إنشاء:

1. فهرس على `MediaFileId` لدعم الوصول إلى عناصر المكتبة المرتبطة بملف.
2. فهرس مركب على:

```text
(OwnerUserId, ReviewStatus)
```

لدعم قوائم عناصر المستخدم وحالاتها.

3. فهرس مركب على:

```text
(Source, ReviewStatus)
```

لدعم عرض العناصر الرسمية أو عناصر المستخدم بحسب الحالة.

لم تتم إضافة فهارس للبحث النصي أو الأسماء لأن الحاجة إليها لم تثبت في هذه الدفعة.

## 8. القيود

### قيود enum/domain

- `CK_LibraryItems_MediaType` يقبل `Sound` أو `Scene` فقط.
- `CK_LibraryItems_Source` يقبل `Official` أو `User` فقط.
- `CK_LibraryItems_ReviewStatus` يقبل `Pending` أو `Approved` أو `Rejected` فقط.

### قيود الأسماء

- `NameAr` مطلوب ولا يقبل قيمة فارغة أو مسافات فقط.
- `NameEn` اختياري، لكن إذا وُجد فلا يقبل قيمة مكونة من مسافات فقط.
- الحد الأقصى للاسمين هو 40، وهو متوافق مع حدود الاسم المثبتة في Frontend.

### قيود المصدر والمالك

```sql
([Source] = 'Official' AND [OwnerUserId] IS NULL) OR
([Source] = 'User' AND [OwnerUserId] IS NOT NULL)
```

هذه القاعدة تمنع تسجيل عنصر User بلا مالك، وتمنع ربط عنصر Official بمالك مستخدم.

### قيود دورة المراجعة

```sql
([ReviewStatus] = 'Pending' AND [ReviewedAtUtc] IS NULL) OR
([ReviewStatus] IN ('Approved', 'Rejected') AND [ReviewedAtUtc] IS NOT NULL)
```

### قيد سبب الرفض

```sql
[ReviewStatus] = 'Rejected' OR [ReviewReason] IS NULL
```

لم يتم فرض نص سبب الرفض عند `Rejected` لأن Frontend الحالي يملك أسبابًا اختيارية ومسارات مختلفة، ولم يثبت أن السبب مطلوب في كل رفض.

## 9. MediaFile للعناصر المدمجة

الربط بـ`MediaFile` اختياري عمدًا:

- صوت أو مشهد مدمج/مولد محليًا يمكن أن يملك `MediaFileId = NULL`.
- عنصر ملف خارجي يمكن أن يملك `MediaFileId`.
- تفاصيل الملف الخارجي تبقى في `MediaFile`، ولا تُكرر في `LibraryItem`.

لم تتم إضافة قيد يفرض وجود MediaFile حسب `MediaType`، لأن نوع Sound أو Scene وحده لا يحدد هل المصدر ملف خارجي أم recipe/CSS أو asset مدمج.

## 10. عدم إضافة حدود غير مثبتة

لم تتم إضافة:

- حد أقصى لحجم الملف.
- قائمة MIME.
- قائمة امتدادات.
- قيود مدة صوت أو فيديو.
- فحص محتوى الملف.
- Transcoding.
- Malware scanning.

هذه مسؤوليات مرحلة الرفع/الخدمة المستقبلية، ولا ينبغي أن تُفرض في `LibraryItemConfiguration` دون قرار مستقل.

## 11. افتراضات ونقاط تحتاج قرارًا لاحقًا

1. **الاسم الإنجليزي:** تم جعله اختياريًا لأن تقرير Frontend يثبت أن الاسم العربي مطلوب والإنجليزي اختياري.
2. **إعادة استخدام MediaFile:** تم استخدام فهرس عادي وليس unique؛ التحليل لا يثبت علاقة one-to-one.
3. **مالك العنصر الرسمي:** لا يوجد `OwnerUserId` للعناصر الرسمية. إذا كان مطلوبًا تتبع الأدمن المنشئ، يلزم قرار وإضافة علاقة/حقل منفصل في دفعة لاحقة.
4. **ReviewReason:** يسمح أن يكون NULL عند الرفض لأن الحاجة إلى سبب إجباري لم تثبت.
5. **ReviewedAtUtc:** فُرض وجوده للحالات Approved/Rejected وعدم وجوده للحالة Pending.
6. **حالة العناصر المدمجة:** يوجد enum ومصدر Official/قد يحتاج المصدر الفعلي للـbuilt-in إلى قرار لاحق إذا أريد تمييز `BuiltIn` عن `Official` الإداري. لم تتم إضافة مصدر ثالث لأن المطلوب الحالي حدد Official/User والتحليل لا يثبت حاجة Backend مستقلة له.
7. **الـJSON camelCase:** إعداد JSON الحالي في `Program.cs` يستخدم `JsonNamingPolicy.CamelCase`. لم تتم إضافة إعداد خاص بالكيانات لأن ذلك شأن serialization القائم، وليس schema entity.
8. **الـMediaFile عند الحذف:** `LibraryItem` لا يحذف الملف الفيزيائي تلقائيًا، والسياسة النهائية للحذف والتنظيف المؤجل تحتاج خدمة وقرارًا لاحقًا.

## 12. التحقق

تم تنفيذ:

- فحص الأخطاء للملفات الجديدة والمعدلة.
- Build للمشروع.

النتيجة:

```text
Build successful
```

لم يتم تنفيذ:

- Migration.
- Database Update.
- Upload API.
- Controller.
- Service.
- DTO.
- Frontend changes.
- تعديل `PostMedia`.
- Commit.
- Push.

## 13. الخلاصة

تم إنشاء `LibraryItem` كطبقة metadata للمكتبة، تفصل بين:

- نوع الوسيط.
- مصدر العنصر.
- حالة المراجعة.
- مالك العنصر.
- الملف الخارجي الاختياري.
- أسماء ووصف العنصر.

تم الحفاظ على عدم تخزين binary داخل SQL Server وعدم تكرار metadata الخاصة بـ`MediaFile`. كما تم تجنب إنشاء UserLibrary وSessionLibrary والخدمات والواجهات البرمجية، وفق قيود الدفعة.

التغييرات محصورة في كيان `LibraryItem` وenum-اته وتهيئته وإضافة DbSet والتقرير العربي. لم يتم تنفيذ Migration أو Database Update أو Commit أو Push.
