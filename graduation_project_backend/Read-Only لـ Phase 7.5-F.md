# مراجعة Read-Only النهائية لـ Phase 7.5-F

## النتيجة العامة

تمت مراجعة الملفات الفعلية في المستودع، وليس تقرير التنفيذ فقط. التصميم الحالي لـ`StudySessionMediaSnapshot` صالح للاعتماد النهائي من ناحية البنية والعلاقات وقيود قاعدة البيانات، مع بقاء بعض قواعد الاتساق التجاري والتشغيلي مسؤولية Services مستقبلية.

لم يتم تعديل أي ملف أثناء هذه المراجعة، ولم يتم تشغيل Build أو Migration أو Database Update أو Commit أو Push.

## الملفات التي تمت مراجعتها

### Phase 7.5-F

- `Models/Study/StudySessionMediaSnapshot.cs`
- `Models/Study/StudySessionMediaSnapshotSource.cs`
- `Models/Study/StudySessionMediaSnapshotUsageKind.cs`
- `Data/Configurations/StudySessionMediaSnapshotConfiguration.cs`

### جلسات الدراسة

- `Models/Study/StudySession.cs`
- `Models/Study/StudySessionSegment.cs`
- `Data/Configurations/StudySessionConfiguration.cs`
- `Data/Configurations/StudySessionSegmentConfiguration.cs`

### الوسائط والمكتبة

- `Models/Media/LibraryItem.cs`
- `Models/Media/MediaFile.cs`
- `Data/Configurations/LibraryItemConfiguration.cs`
- `Data/Configurations/MediaFileConfiguration.cs`
- `Data/Configurations/UserLibraryItemConfiguration.cs`
- `Data/Configurations/SessionLibraryItemConfiguration.cs`

### السياق والتخزين

- `Data/ApplicationDbContext.cs`
- `Services/Media/IMediaStorage.cs`
- `Services/Media/LocalMediaStorage.cs`

### التقارير السابقة

- `PHASE-7.5-A-LOCAL-MEDIA-STORAGE-CONTRACT-REPORT.md`
- `PHASE-7.5-B-MEDIA-FILE-ENTITY-REPORT.md`
- `PHASE-7.5-C-LIBRARY-ITEM-REPORT.md`
- `PHASE-7.5-D-LIBRARY-SELECTION-REPORT.md`
- `PHASE-7.5-E-HISTORICAL-MEDIA-ANALYSIS-REPORT.md`

## 1. الكيان والحقول

يحتوي `StudySessionMediaSnapshot` على:

- `Id`
- `StudySessionId`
- `StudySessionSegmentId`
- `LibraryItemId`
- `MediaFileId`
- `MediaType`
- `Source`
- `NameArSnapshot`
- `NameEnSnapshot`
- `StorageKeySnapshot`
- `BuiltInKey`
- `UsageKind`
- `CapturedAtUtc`
- `StartedAtUtc`
- `EndedAtUtc`

ولا يحتوي على:

- وصف الوسيط.
- `SizeBytes`.
- `ContentType`.
- `DurationSeconds`.
- Binary.
- Physical path.
- Object URL.

هذا متوافق مع قرارات Phases 7.5-A و7.5-B و7.5-E.

## 2. UsageKind والتواريخ

القيم هي:

- `Started`
- `Used`

القيد الفعلي هو:

```sql
CK_StudySessionMediaSnapshots_UsageLifecycle
```

ومضمونه:

```sql
([UsageKind] = 'Started' AND [StartedAtUtc] IS NOT NULL AND [EndedAtUtc] IS NULL)
OR
([UsageKind] = 'Used' AND [StartedAtUtc] IS NOT NULL)
```

كما يوجد:

```sql
CK_StudySessionMediaSnapshots_DateRange
```

ومضمونه:

```sql
[EndedAtUtc] IS NULL
OR [StartedAtUtc] IS NULL
OR [EndedAtUtc] >= [StartedAtUtc]
```

### التركيبات المسموح بها فعليًا

| UsageKind | StartedAtUtc | EndedAtUtc | النتيجة |
|---|---|---|---|
| `Started` | `NULL` | `NULL` | مرفوض |
| `Started` | `NULL` | قيمة | مرفوض |
| `Started` | قيمة | `NULL` | مقبول |
| `Started` | قيمة | قيمة | مرفوض |
| `Used` | `NULL` | `NULL` | مرفوض |
| `Used` | `NULL` | قيمة | مرفوض |
| `Used` | قيمة | `NULL` | مقبول |
| `Used` | قيمة | قيمة مساوية أو لاحقة | مقبول |
| `Used` | قيمة | قيمة سابقة | مرفوض |

### معنى Used

يمكن فعليًا وجود:

```text
UsageKind = Used
StartedAtUtc != NULL
EndedAtUtc = NULL
```

وهذا يعني أن `Used` تمثل استخدامًا مؤكدًا بدأ فعليًا، لكن لم يُغلق بعد. إذا كان المطلوب أن تعني `Used` انتهاء الاستخدام، فسيحتاج ذلك إلى تعديل لاحق في القاعدة أو Service.

الصياغة التشغيلية الموصى بها:

1. عند بداية التشغيل: إنشاء Snapshot بحالة `Started` ووقت بدء فقط.
2. عند تأكيد الاستخدام: تحويلها إلى `Used`.
3. عند الانتهاء: تسجيل `EndedAtUtc` مع بقاء `Used`.

## 3. Source والمراجع

القيم هي:

- `Official`
- `User`
- `BuiltIn`

والقيد:

```sql
CK_StudySessionMediaSnapshots_Source
```

يفرض أن تكون القيمة واحدة من القيم الثلاث.

### القيود الحالية

```sql
CK_StudySessionMediaSnapshots_MediaReference
```

يفرض وجود واحد على الأقل من:

- `LibraryItemId`
- `MediaFileId`
- `BuiltInKey`

```sql
CK_StudySessionMediaSnapshots_BuiltInReference
```

يفرض وجود `BuiltInKey` عند `Source = BuiltIn`.

```sql
CK_StudySessionMediaSnapshots_ExternalReference
```

يفرض وجود `StorageKeySnapshot` عند وجود `MediaFileId`.

### حالات يمكن أن تمر

قاعدة البيانات تسمح حاليًا بما يلي:

- `Official` مع `BuiltInKey` فقط.
- `User` مع `BuiltInKey` فقط.
- `BuiltIn` مع `LibraryItemId`.
- `BuiltIn` مع `MediaFileId`.
- وجود `BuiltInKey` مع `LibraryItemId` و`MediaFileId` معًا.
- `LibraryItemId` يشير إلى Sound بينما `MediaType = Scene`.
- `LibraryItemId` يشير إلى Scene بينما `MediaType = Sound`.
- `LibraryItemId` و`MediaFileId` لا يتطابقان.
- `Source` لا يتوافق مع مصدر `LibraryItem`.

هذه حالات اتساق تجاري لا تمنعها القيود الحالية، ويجب التحقق منها في Service.

## 4. LibraryItem وMediaFile

العلاقات الفعلية هي:

```text
StudySessionMediaSnapshot.LibraryItemId -> LibraryItem.Id
StudySessionMediaSnapshot.MediaFileId   -> MediaFile.Id
LibraryItem.MediaFileId                 -> MediaFile.Id
```

كل العلاقات الاختيارية الخاصة بـSnapshot تستخدم:

```text
DeleteBehavior.Restrict
```

تضمن قاعدة البيانات أن المراجع تشير إلى سجلات موجودة، لكنها لا تضمن أن:

```text
StudySessionMediaSnapshot.MediaFileId == LibraryItem.MediaFileId
```

لا توجد حاجة إلى Composite FK إضافي في هذه المرحلة. Service validation كافية مؤقتًا، ويجب أن تتحقق من:

- وجود `LibraryItem` و`MediaFile`.
- تطابق `LibraryItem.MediaFileId` مع `Snapshot.MediaFileId`.
- تطابق `MediaType`.
- توافق `Source`.
- صلاحية استخدام المستخدم للعنصر.

## 5. حماية الملفات الفيزيائية

`DeleteBehavior.Restrict` يحمي سجل `MediaFile` داخل SQL Server فقط. لا يمنع استدعاء:

```csharp
IMediaStorage.DeleteAsync(storageKey)
```

وحذف الملف الفعلي من `LocalMediaStorage`.

لذلك يجب أن تتحقق Cleanup Service مستقبلًا من:

1. عدم وجود `LibraryItem` فعّال يستخدم `MediaFileId`.
2. عدم وجود Snapshot تستخدم `MediaFileId`.
3. عدم وجود Snapshot تحتوي على نفس `StorageKeySnapshot`.
4. انتهاء مدة الاحتفاظ التاريخية.
5. عدم وجود قراءة أو رفع جارٍ.
6. حماية العملية من race conditions.
7. تحديث `DeletedAtUtc` وفق سياسة الحذف المنطقي.
8. عدم الاعتماد على جداول العضوية الحالية فقط.

يجب فحص كل من `MediaFileId` و`StorageKeySnapshot`.

## 6. Composite FK

في `StudySessionSegmentConfiguration` يوجد Alternate Key على:

```text
(StudySessionId, Id)
```

وفي `StudySessionMediaSnapshotConfiguration` يوجد Composite FK على:

```text
(StudySessionId, StudySessionSegmentId)
```

إلى:

```text
(StudySessionId, Id)
```

وهذا يضمن أن المقطع المشار إليه ينتمي إلى الجلسة نفسها.

### قيود المشهد والصوت

```sql
CK_StudySessionMediaSnapshots_SceneSegment
```

يمنع ربط المشهد بمقطع.

```sql
CK_StudySessionMediaSnapshots_SoundSegment
```

يفرض ربط الصوت بمقطع.

## 7. DeleteBehavior

| العلاقة | DeleteBehavior | التقييم |
|---|---|---|
| `StudySession -> Snapshot` | `Cascade` | يحذف Snapshots مع الجلسة |
| `StudySessionSegment -> Snapshot` | `Restrict` | يمنع ترك Snapshot يتيمة |
| `LibraryItem -> Snapshot` | `Restrict` | يحمي المرجع التاريخي |
| `MediaFile -> Snapshot` | `Restrict` | يحمي سجل الملف |
| `MediaFile -> LibraryItem` | `Restrict` | يحمي ارتباط المكتبة بالملف |
| `StudySession -> SessionLibraryItem` | `Cascade` | يحذف الاختيار الحالي فقط |
| `LibraryItem -> SessionLibraryItem` | `Restrict` | يحمي الاختيار الحالي |
| `LibraryItem -> UserLibraryItem` | `Restrict` | يحمي عضوية المستخدم |

لا توجد علاقة Snapshot مباشرة إلى `UserLibraryItem` أو `SessionLibraryItem`، لذلك حذف العضوية لا يحذف التاريخ.

## 8. Check Constraints

تم فحص القيود التالية:

- `CK_StudySessionMediaSnapshots_MediaType`
- `CK_StudySessionMediaSnapshots_Source`
- `CK_StudySessionMediaSnapshots_UsageKind`
- `CK_StudySessionMediaSnapshots_Name`
- `CK_StudySessionMediaSnapshots_DateRange`
- `CK_StudySessionMediaSnapshots_ExternalReference`
- `CK_StudySessionMediaSnapshots_BuiltInReference`
- `CK_StudySessionMediaSnapshots_MediaReference`
- `CK_StudySessionMediaSnapshots_SceneSegment`
- `CK_StudySessionMediaSnapshots_SoundSegment`
- `CK_StudySessionMediaSnapshots_UsageLifecycle`

تغطي هذه القيود نوع الوسيط والمصدر والاسم والمراجع والتواريخ وعلاقة الصوت/المشهد ودورة الاستخدام الأساسية.

ولا تغطي:

- تطابق `LibraryItemId` و`MediaFileId`.
- تطابق النوع والمصدر مع `LibraryItem`.
- وجود الملف الفيزيائي.
- منع التكرار.
- إثبات أن التشغيل حدث فعليًا.
- صلاحية `BuiltInKey`.

## 9. الفهارس

تم فحص الفهارس التالية:

```text
(StudySessionId, StudySessionSegmentId)
LibraryItemId
MediaFileId
StorageKeySnapshot
(StudySessionId, UsageKind)
```

وهي مناسبة لجلب Snapshots الجلسة والمقطع، وفحص مراجع `LibraryItem` و`MediaFile` و`StorageKeySnapshot`، وتحليل حالات الاستخدام.

## 10. إمكانية إنشاء Snapshot يتيمة أو غير متسقة

### Snapshot يتيمة

لا يمكن إنشاء Snapshot عادية بدون جلسة بسبب FK إلى `StudySession`.

ولا يمكن الإشارة إلى مقطع غير موجود بسبب Composite FK.

ولا يمكن حذف مقطع له Snapshots بسبب `DeleteBehavior.Restrict`.

وحذف الجلسة يحذف Snapshots عبر `Cascade`.

### Snapshot غير متسقة

يمكن إنشاء Snapshot غير متسقة تجاريًا في الحالات التالية:

- مراجع LibraryItem وMediaFile غير متطابقة.
- النوع لا يطابق LibraryItem.
- المصدر لا يطابق LibraryItem.
- BuiltInKey يتعايش مع مراجع لا حاجة لها.
- Used بلا EndedAtUtc.
- StorageKeySnapshot غير موجود فعليًا.
- تكرار Snapshot لنفس التشغيل.

## 11. التوافق مع Phases 7.5-A إلى 7.5-E

### 7.5-A و7.5-B

التنفيذ لا يخزن binary أو physical path، ويحفظ StorageKey منطقيًا، ولا يكرر SizeBytes أو ContentType أو DurationSeconds داخل Snapshot.

### 7.5-C

لم يتم تعديل `LibraryItemSource`. تم استخدام enum مستقل لدعم `BuiltIn`، مع إبقاء الارتباط بـLibraryItem اختياريًا.

### 7.5-D

جداول `UserLibraryItem` و`SessionLibraryItem` تمثل العضوية والاختيار الحالي، ولا تستخدم كسجل تاريخي. حذفها لا يؤثر على Snapshot.

### 7.5-E

التنفيذ يطبق التوصية المتعلقة بكيان Snapshot مستقل للاستخدام الفعلي، مع دعم الأصوات المرتبطة بالمقاطع والمشاهد المرتبطة بالجلسة، وإبقاء التحقق التشغيلي للخدمات المستقبلية.

## 12. التوصيات قبل كتابة Services

1. تعريف معنى `Used` رسميًا.
2. تحديد انتقال `Started -> Used`.
3. تحديد متى يسجل `EndedAtUtc`.
4. اعتماد Snapshot كمصدر حقيقة للاستخدام الفعلي.
5. إبقاء `PlanSegmentsJson` للخطة فقط.
6. التحقق من تطابق `LibraryItemId` و`MediaFileId`.
7. التحقق من تطابق `MediaType` و`Source`.
8. التحقق من صلاحية `BuiltInKey`.
9. منع تكرار Snapshot لنفس عملية التشغيل.
10. تنفيذ Cleanup Service تفحص المراجع الحالية والتاريخية والملف الفعلي.
11. تنفيذ العمليات داخل Transaction عند إنشاء أو إغلاق Snapshot.
12. منع إنشاء Snapshot لمجرد وجود الوسيط في الخطة أو العضوية.

## 13. الحكم النهائي

**التصميم صالح للاعتماد النهائي كتصميم Schema وEF Core.**

لا توجد حاجة إلى تعديل محدد في الكيان أو العلاقات أو Composite FK أو DeleteBehavior أو الفهارس أو القيود الأساسية.

الاعتماد التشغيلي الكامل مشروط بتنفيذ Services مستقبلية تغطي:

- تسجيل الاستخدام الفعلي.
- اتساق المراجع.
- دورة الاستخدام.
- منع التكرار.
- صلاحية BuiltInKey.
- وجود الملف الفيزيائي.
- سياسة الاحتفاظ والتنظيف.

## 14. Git والعمليات المحظورة

تم فحص:

```text
git status --short
```

قبل المراجعة وبعدها. كانت النتائج متطابقة، وتضمنت تغييرات وملفات غير متتبعة موجودة مسبقًا في المستودع، ومنها ملفات Phase 7.5-F، دون ظهور أي تغيير إضافي بسبب المراجعة.

تم التأكيد:

- لم يتم تعديل أي ملف.
- لم يتم تعديل Frontend.
- لم يتم تشغيل Build.
- لم يتم إنشاء Migration.
- لم يتم تنفيذ Database Update.
- لم يتم تنفيذ Commit.
- لم يتم تنفيذ Push.
