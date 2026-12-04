# المرحلة السابعة — الدفعة 7.5-B
## إنشاء كيان MediaFile وتهيئة EF Core فقط

## 1. نطاق الدفعة

تم تنفيذ كيان `MediaFile` وتهيئة EF Core الخاصة به فقط، بما يتوافق مع عقد التخزين المحلي المعتمد في الدفعة 7.5-A.

الهدف هو حفظ metadata ومفتاح التخزين الخارجي في SQL Server، دون تخزين محتوى الملف الثنائي داخل قاعدة البيانات.

لم تشمل هذه الدفعة:

- `LibraryItem`.
- `UserLibraryItem`.
- Upload API.
- Controller.
- خدمة رفع أو مراجعة.
- ربط `PostMedia` بـ`MediaFile`.
- حالات `Pending/Approved/Rejected`.
- Migration أو Database Update.
- أي تعديل في Frontend.

## 2. الملفات التي تمت مراجعتها

تمت مراجعة الملفات التالية قبل التنفيذ:

### عقد التخزين

- `graduation_project_backend/Services/Media/IMediaStorage.cs`
- `graduation_project_backend/Services/Media/MediaStorageOptions.cs`
- `graduation_project_backend/Services/Media/MediaStorageKey.cs`
- `graduation_project_backend/Services/Media/LocalMediaStorage.cs`

النتيجة:

- `IMediaStorage` يتعامل مع `StorageKey` و`Stream` فقط.
- التخزين المحلي يشتق المسار الفيزيائي داخليًا من RootPath وStorageKey.
- `MediaStorageKey` ينشئ مفتاحًا عشوائيًا لا يعتمد على اسم الملف الأصلي.
- الكيان لا يحتاج إلى حفظ المسار الفيزيائي أو Object URL.

### قاعدة البيانات وكيانات المحتوى

- `graduation_project_backend/Data/ApplicationDbContext.cs`
- `graduation_project_backend/Models/Content/PostMedia.cs`
- `graduation_project_backend/Data/Configurations/PostMediaConfiguration.cs`
- نماذج وتهيئات أخرى للتحقق من أسلوب المشروع.

النتيجة:

- `ApplicationDbContext` يستخدم `ApplyConfigurationsFromAssembly`، لذلك تُكتشف `MediaFileConfiguration` تلقائيًا.
- `PostMedia` كيان مستقل مرتبط بـ`Post`، ويحتوي `MediaId` كمعرف غير مرتبط حاليًا بكيان `MediaFile`.
- لم تتم إضافة علاقة بين `PostMedia` و`MediaFile` حسب نطاق الدفعة.

## 3. الملفات الجديدة والمعدلة

### ملفات جديدة

1. `graduation_project_backend/Models/Media/MediaFile.cs`
2. `graduation_project_backend/Data/Configurations/MediaFileConfiguration.cs`
3. `graduation_project_backend/PHASE-7.5-B-MEDIA-FILE-ENTITY-REPORT.md`

### ملف معدل

- `graduation_project_backend/Data/ApplicationDbContext.cs`
  - إضافة `DbSet<MediaFile> MediaFiles`.
  - التهيئة تُطبق تلقائيًا من خلال `ApplyConfigurationsFromAssembly` الموجود مسبقًا.

### ملفات لم تُعدل

- Frontend بالكامل.
- عقد التخزين في الدفعة 7.5-A.
- `PostMedia` وتهيئته.
- `Program.cs`.
- `appsettings.json`.
- أي Controller أو DTO أو Service رفع.

## 4. كيان MediaFile

المسار:

```text
Models/Media/MediaFile.cs
```

الـnamespace:

```csharp
graduation_project_backend.Models.Media
```

الحقول:

| الحقل | النوع | الغرض |
|---|---|---|
| `Id` | `Guid` | المعرف الداخلي للـmetadata |
| `StorageKey` | `string` | المفتاح المنطقي للملف في مزود التخزين |
| `OriginalFileName` | `string` | الاسم الأصلي للعرض أو metadata فقط |
| `ContentType` | `string` | نوع المحتوى المعلن/المتحقق لاحقًا |
| `SizeBytes` | `long` | حجم الملف بالبايت |
| `DurationSeconds` | `int?` | مدة اختيارية للوسائط الزمنية |
| `CreatedAtUtc` | `DateTime` | وقت إنشاء metadata بتوقيت UTC |
| `DeletedAtUtc` | `DateTime?` | وقت الحذف المنطقي، إن تم اعتماد السياسة |

لا يحتوي الكيان على:

- `byte[]` أو محتوى ثنائي.
- مسار فيزيائي على جهاز الخادم.
- `Object URL`.
- رابط تنزيل دائم.
- بيانات اعتماد التخزين.
- navigation properties إلى مكتبة أو منشور أو جلسة.

## 5. MediaFileConfiguration

المسار:

```text
Data/Configurations/MediaFileConfiguration.cs
```

### Primary Key

تم تعريف:

```csharp
builder.HasKey(mediaFile => mediaFile.Id);
```

### خصائص النصوص

تم تعريف الخصائص المطلوبة كما يلي:

- `StorageKey`: الحد الأقصى 512، ومطلوب.
- `OriginalFileName`: الحد الأقصى 260، ومطلوب.
- `ContentType`: الحد الأقصى 256، ومطلوب.
- `CreatedAtUtc`: مطلوب.

تم اختيار الأطوال لتكون حدود تخزين metadata في قاعدة البيانات، وليست سياسة لقبول الملفات أو امتداداتها.

### Unique Index

تم إنشاء فهرس فريد على:

```csharp
StorageKey
```

السبب هو منع تمثيل ملفين مختلفين بنفس مفتاح التخزين المنطقي.

### Check Constraints

تمت إضافة القيود التالية:

- `CK_MediaFiles_SizeBytes`
	- `SizeBytes > 0`.
- `CK_MediaFiles_DurationSeconds`
	- القيمة `NULL` أو قيمة أكبر من صفر.
- `CK_MediaFiles_StorageKey`
  - يمنع النص الفارغ أو المكون من مسافات فقط.
- `CK_MediaFiles_OriginalFileName`
  - يمنع الاسم الفارغ أو المكون من مسافات فقط.
- `CK_MediaFiles_ContentType`
  - يمنع النوع الفارغ أو المكون من مسافات فقط.
- `CK_MediaFiles_DeletedAtUtc`
  - القيمة `NULL` أو أكبر من أو تساوي `CreatedAtUtc`.

لم تتم إضافة:

- حد أقصى لحجم الملف.
- قائمة MIME مسموحة.
- قيود على امتدادات الملفات.
- قيد يربط `StorageKey` بمسار معين.
- قيد مراجعة أو موافقة.
- علاقة Foreign Key إلى `PostMedia` أو مكتبة.

## 5.1 التصحيحات المعتمدة بعد المراجعة

تم تحديث التهيئة بعد مراجعة اعتماد الدفعة لتصبح القيود الرقمية والزمنية النهائية:

```sql
CK_MediaFiles_SizeBytes
[SizeBytes] > 0
```

```sql
CK_MediaFiles_DurationSeconds
[DurationSeconds] IS NULL OR [DurationSeconds] > 0
```

```sql
CK_MediaFiles_DeletedAtUtc
[DeletedAtUtc] IS NULL OR [DeletedAtUtc] >= [CreatedAtUtc]
```

لم تتغير أسماء الحقول أو أنواعها، ولم تُضف حدود قصوى للحجم أو MIME أو علاقات جديدة.

## 6. توافق StorageKey مع IMediaStorage

`MediaFile.StorageKey` يخزن المفتاح المنطقي فقط، وهو نفس النوع من القيمة الذي يستقبله:

```csharp
IMediaStorage.SaveAsync(string storageKey, Stream content, ...)
IMediaStorage.OpenReadAsync(string storageKey, ...)
IMediaStorage.ExistsAsync(string storageKey, ...)
IMediaStorage.DeleteAsync(string storageKey, ...)
```

لا يخزن `MediaFile`:

- قيمة `MediaStorageOptions:RootPath`.
- المسار الناتج على Windows أو Linux.
- `file://` URL.
- Object URL الخاص بالمتصفح.
- رابط Blob أو S3 دائم.

بذلك يمكن أن يبقى `StorageKey` ثابتًا عند استبدال `LocalMediaStorage` بتنفيذ Azure Blob أو S3، مع اختلاف تفسير المفتاح داخل provider فقط.

## 7. سياسة الحذف

تمت إضافة `DeletedAtUtc` كـmetadata اختيارية لدعم الحذف المنطقي مستقبلًا، لكنها لا تنفذ حذفًا فعليًا.

لا يوجد في الكيان أو configuration:

- استدعاء لـ`IMediaStorage.DeleteAsync`.
- Cascade delete.
- حذف تلقائي للملف الفيزيائي.
- خدمة garbage collection.

عند تنفيذ الحذف مستقبلًا، يجب أن تتحقق خدمة الأعمال من المراجع قبل حذف الملف الخارجي، خصوصًا إذا كان مستخدمًا في مكتبة أو جلسة تاريخية.

## 8. العلاقة مع PostMedia

لم يتم ربط `PostMedia` بـ`MediaFile` في هذه الدفعة.

السبب:

- `PostMedia` موجود في سياق المنشورات وله تصميمه الحالي.
- `MediaId` الموجود فيه لا يثبت أن كيان `MediaFile` الحالي هو المقصود به.
- ربط الكيانين يحتاج قرارًا واضحًا حول ما إذا كانت كل وسائط المنشورات ستستخدم نفس مخزن الوسائط والـmetadata.
- المستخدم طلب صراحة عدم ربط `PostMedia` بـ`MediaFile` في هذه الدفعة.

## 9. DbContext

تمت إضافة:

```csharp
public DbSet<MediaFile> MediaFiles => Set<MediaFile>();
```

إلى:

```text
Data/ApplicationDbContext.cs
```

ويستمر التطبيق في استخدام:

```csharp
builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
```

لذلك لا توجد حاجة إلى استدعاء configuration يدويًا.

## 10. قرارات مؤجلة

القرارات التالية لم تُفترض ولم تُنفذ:

1. الحد الأقصى لحجم كل نوع ملف.
2. قائمة MIME النهائية.
3. الامتدادات المسموحة.
4. التحقق من محتوى الملف وليس MIME المرسل فقط.
5. Malware scanning أو transcoding.
6. هل `DurationSeconds` يكفي أم يلزم دقة أعلى.
7. سياسة حذف binary بعد `DeletedAtUtc`.
8. سياسة الاحتفاظ بالملفات المستخدمة في تاريخ الجلسات.
9. ربط MediaFile بـ`PostMedia`.
10. ربط MediaFile بـ`LibraryItem` أو `UserLibraryItem`.
11. إضافة checksum أو versioning.
12. إنشاء migration في مرحلة منفصلة ومعتمدة.

## 11. الاختبار والتحقق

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
- اتصال لتعديل قاعدة البيانات.
- Upload API.
- Controller.
- Frontend changes.
- Commit.
- Push.

## 12.1 حالة اعتماد التنفيذ النهائي

التنفيذ النهائي المعتمد للدفعة 7.5-B يتضمن:

- كيان `MediaFile` metadata فقط.
- `MediaFileConfiguration` مع الفهرس الفريد على `StorageKey`.
- قيود النصوص المطلوبة.
- `SizeBytes > 0`.
- `DurationSeconds` إما `NULL` أو أكبر من صفر.
- `DeletedAtUtc` إما `NULL` أو لا يسبق `CreatedAtUtc`.
- `DbSet<MediaFile>` في `ApplicationDbContext`.

نتيجة Build بعد هذه التصحيحات: `Build successful`.

## 12. الخلاصة

تم إنشاء كيان `MediaFile` كطبقة metadata فقط، مع حفظ `StorageKey` بدل محتوى الملف أو المسار الفيزيائي. تم إنشاء configuration مستقلة تتضمن المفتاح والفهرس الفريد والقيود الأساسية، وإضافة `DbSet` إلى `ApplicationDbContext`.

التنفيذ متوافق مع `IMediaStorage` الحالي، ولا يفرض حدود MIME أو الحجم التي لم تعتمد بعد. كما أنه لا يربط `MediaFile` بالمكتبة أو المنشورات أو المراجعة، ولا ينفذ حذفًا فيزيائيًا تلقائيًا.

التغييرات محصورة في كيان `MediaFile` وتهيئته و`DbSet` والتقرير العربي لهذه الدفعة. لم يتم تعديل Frontend، ولم تُنفذ Migration أو Database Update أو Commit أو Push.
