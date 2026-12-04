# المرحلة السابعة — الدفعة 7.5-D
## كيانات اختيار المستخدم وعناصر جلسة الدراسة

## 1. نطاق التنفيذ

تم تنفيذ كيانين لتمثيل الاختيارات التي كانت محفوظة في Frontend داخل `areatk-my-library`:

- `UserLibraryItem`: يربط المستخدم بعنصر `LibraryItem` أضافه إلى مكتبته.
- `SessionLibraryItem`: يربط جلسة الدراسة بعنصر `LibraryItem` اختاره المستخدم داخل الجلسة.

لم تشمل هذه الدفعة:

- Services.
- Controllers.
- DTOs.
- تعديل Frontend.
- تعديل `MediaFile`.
- تعديل `LibraryItem`.
- نسخ metadata أو binary.
- Migration أو Database Update.
- Commit أو Push.

## 2. الملفات التي تمت مراجعتها

تمت مراجعة:

- `Models/Media/LibraryItem.cs`
- `Data/Configurations/LibraryItemConfiguration.cs`
- `Models/Media/MediaFile.cs`
- `Data/Configurations/MediaFileConfiguration.cs`
- `Models/Study/StudySession.cs`
- `Data/Configurations/StudySessionConfiguration.cs`
- `Data/ApplicationDbContext.cs`
- `graduation_project_frontend/graduation_project1/src/hooks/useMyLibrary.js`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Library/MyLibraryTab.jsx`
- `PHASE-7-BATCH-5-STUDY-LIBRARY-MEDIA-ANALYSIS.md`

## 3. السلوك الذي تمت مواءمته

يخزن Frontend حاليًا:

```javascript
{
  sounds: [],
  scenes: [],
  session: {
	sounds: [],
	scenes: []
  }
}
```

والقيم هي IDs للعناصر، وليست نسخًا من الملفات أو metadata.

السلوك المثبت في `useMyLibrary.js`:

1. إضافة عنصر إلى المكتبة تضيف ID إلى `sounds` أو `scenes`.
2. إزالة عنصر من المكتبة تزيل ID من المكتبة ومن قائمة الجلسة المقابلة.
3. إضافة عنصر إلى الجلسة تضيفه إلى الجلسة، وتضيفه إلى المكتبة تلقائيًا إذا لم يكن موجودًا.
4. إزالة عنصر من الجلسة تزيله من الجلسة فقط، ولا تزيله من المكتبة.
5. يمكن نقل جميع عناصر المكتبة إلى الجلسة.
6. التكرار غير مقبول منطقيًا لأن القوائم تمثل memberships/choices بالـIDs.

تمثل الجداول الجديدة هذه القواعد كعلاقات منفصلة؛ تنفيذ العمليات الذرية والمزامنة بين الجدولين يبقى مسؤولية Service مستقبلية.

## 4. UserLibraryItem

المسار:

```text
Models/Media/UserLibraryItem.cs
```

الحقول:

| الحقل | النوع | الوظيفة |
|---|---|---|
| `UserId` | `Guid` | المستخدم صاحب membership |
| `LibraryItemId` | `Guid` | عنصر المكتبة |
| `AddedAtUtc` | `DateTime` | وقت الإضافة إلى المكتبة بتوقيت UTC |

العلاقات:

```text
UserLibraryItem.UserId       -> ApplicationUser.Id
UserLibraryItem.LibraryItemId -> LibraryItem.Id
```

لا يحتوي الكيان على:

- `MediaFileId`.
- اسم أو وصف مكرر.
- `StorageKey`.
- محتوى ثنائي.
- رابط ملف.
- session fields.

## 5. SessionLibraryItem

المسار:

```text
Models/Media/SessionLibraryItem.cs
```

الحقول:

| الحقل | النوع | الوظيفة |
|---|---|---|
| `StudySessionId` | `Guid` | جلسة الدراسة |
| `LibraryItemId` | `Guid` | العنصر المختار للجلسة |
| `AddedAtUtc` | `DateTime` | وقت إضافة العنصر للجلسة بتوقيت UTC |

العلاقات:

```text
SessionLibraryItem.StudySessionId -> StudySession.Id
SessionLibraryItem.LibraryItemId  -> LibraryItem.Id
```

لا يحتوي الكيان على نسخة من `UserLibraryItem` أو metadata الملف.

## 6. المفاتيح ومنع التكرار

### مكتبة المستخدم

تهيئة `UserLibraryItemConfiguration` تستخدم:

```csharp
builder.HasKey(item => new { item.UserId, item.LibraryItemId });
```

وهذا يمنع تسجيل نفس `LibraryItem` أكثر من مرة للمستخدم نفسه.

قد يضيف المستخدم نفس العنصر مرة واحدة فقط، بينما يمكن لمستخدمين مختلفين إضافة نفس العنصر الرسمي إلى مكتباتهم بشكل مستقل.

### جلسة الدراسة

تهيئة `SessionLibraryItemConfiguration` تستخدم:

```csharp
builder.HasKey(item => new { item.StudySessionId, item.LibraryItemId });
```

وهذا يمنع إضافة نفس العنصر أكثر من مرة إلى الجلسة نفسها.

يمكن استخدام العنصر نفسه في جلسات مختلفة للمستخدم نفسه أو لمستخدمين مختلفين، وفق تحقق الملكية في Service.

## 7. الفهارس

بالإضافة إلى المفاتيح المركبة، أضيف:

### UserLibraryItem

```text
(UserId, AddedAtUtc)
```

للوصول إلى عناصر مكتبة مستخدم وترتيبها زمنيًا.

### SessionLibraryItem

```text
(StudySessionId, AddedAtUtc)
```

للوصول إلى اختيارات جلسة وترتيبها زمنيًا.

المفتاح المركب نفسه يوفر uniqueness المطلوبة، لذلك لم تتم إضافة unique index زائد.

## 8. علاقات الحذف

### UserLibraryItem

- العلاقة إلى `ApplicationUser` تستخدم `DeleteBehavior.Restrict`.
- العلاقة إلى `LibraryItem` تستخدم `DeleteBehavior.Restrict`.
- إزالة membership من مكتبة المستخدم تحذف صف `UserLibraryItem` فقط.
- لا تحذف `LibraryItem`.
- لا تحذف `MediaFile`.

### SessionLibraryItem

- العلاقة إلى `StudySession` تستخدم `DeleteBehavior.Cascade`.
  - عند حذف جلسة الدراسة، تزال اختياراتها التابعة فقط.
- العلاقة إلى `LibraryItem` تستخدم `DeleteBehavior.Restrict`.
  - لا يؤدي حذف اختيار الجلسة إلى حذف عنصر المكتبة.
  - لا يؤدي حذف جلسة الدراسة إلى حذف `LibraryItem` عبر هذه العلاقة.

وبذلك يتحقق الفرق المطلوب بين:

- إزالة عنصر من المكتبة الشخصية.
- إزالة عنصر من جلسة الدراسة.

## 9. قاعدة ملكية جلسة الدراسة

المطلوب المنطقي هو ألا يرتبط `SessionLibraryItem` بعنصر لا يوجد في مكتبة مالك الجلسة.

لا يمكن فرض هذه القاعدة مباشرة بعلاقة FK بسيطة من `SessionLibraryItem` إلى `UserLibraryItem` لأن:

- `SessionLibraryItem` يحتوي `StudySessionId` و`LibraryItemId`.
- مالك الجلسة موجود في `StudySession.UserId`.
- عضوية المستخدم موجودة في `UserLibraryItem.UserId` و`LibraryItemId`.
- التحقق يحتاج ربطًا عابرًا بين مالك الجلسة والعضوية والعنصر، وليس FK مستقلًا من عمودين متطابقين في الكيان نفسه.

لذلك تبقى القاعدة مسؤولية Service مستقبلية، ويجب أن تنفذ العملية داخل transaction بالشكل التالي:

1. قراءة الجلسة والتحقق من أن المستخدم الحالي هو مالكها.
2. التحقق من وجود `(StudySession.UserId, LibraryItemId)` في `UserLibraryItem`.
3. التحقق من عدم وجود `(StudySessionId, LibraryItemId)` مسبقًا.
4. إنشاء `SessionLibraryItem`.

وعند تنفيذ `toggleSession` مستقبلًا:

- إذا لم توجد عضوية المستخدم، تنشأ `UserLibraryItem` أولًا.
- ثم تنشأ عضوية الجلسة.
- إذا أزيل العنصر من الجلسة، يحذف صف `SessionLibraryItem` فقط.
- لا يحذف صف `UserLibraryItem`.

هذا يعكس بدقة سلوك Frontend الحالي.

## 10. قيود Check

لا توجد قيم scalar أو enums جديدة في كياني الاختيار تحتاج Check Constraint خاصًا.

القيود الفعلية المطلوبة لهذه الدفعة تتحقق عبر:

- المفاتيح المركبة.
- Foreign Keys.
- `AddedAtUtc` المطلوب.
- `DeleteBehavior`.

لم تتم إضافة Check اصطناعي للتاريخ لأن `AddedAtUtc` لا يملك حقلًا زمنيًا آخر داخل الكيان للمقارنة، ولأن صحة كونه UTC مسؤولية التطبيق ووقت الخادم.

## 11. DbContext

تمت إضافة:

```csharp
public DbSet<UserLibraryItem> UserLibraryItems => Set<UserLibraryItem>();
public DbSet<SessionLibraryItem> SessionLibraryItems => Set<SessionLibraryItem>();
```

إلى `ApplicationDbContext`.

تُكتشف التهيئات تلقائيًا عبر:

```csharp
builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
```

## 12. الملفات الجديدة والمعدلة

### ملفات جديدة

1. `graduation_project_backend/Models/Media/UserLibraryItem.cs`
2. `graduation_project_backend/Models/Media/SessionLibraryItem.cs`
3. `graduation_project_backend/Data/Configurations/UserLibraryItemConfiguration.cs`
4. `graduation_project_backend/Data/Configurations/SessionLibraryItemConfiguration.cs`
5. `graduation_project_backend/PHASE-7.5-D-LIBRARY-SELECTION-REPORT.md`

### ملف معدل

- `graduation_project_backend/Data/ApplicationDbContext.cs`
  - إضافة DbSet-ين فقط.

### ملفات لم تُعدل

- `MediaFile` وتهيئته.
- `LibraryItem` وتهيئته.
- `StudySession` وتهيئته.
- `PostMedia` وتهيئته.
- Frontend.
- أي Service أو Controller أو DTO.

## 13. التحقق

تم تنفيذ:

- فحص الأخطاء للملفات الجديدة والمعدلة.
- Build للمشروع.
- مراجعة المفاتيح المركبة للتأكد من منع التكرار.
- مراجعة DeleteBehavior للتأكد من عدم حذف `LibraryItem` عند إزالة اختيار.
- مراجعة عدم وجود حقول MediaFile أو binary مكررة.

النتيجة:

```text
Build successful
```

## 14. القواعد التي تبقى مسؤولية Services

تبقى القواعد التالية خارج EF Core configuration:

1. إضافة عنصر إلى جلسة يجب أن تضيفه إلى مكتبة المستخدم إذا لم يكن موجودًا.
2. مالك الجلسة يجب أن يكون هو المستخدم المنفذ للعملية.
3. `SessionLibraryItem` لا يُنشأ إلا إذا كان العنصر في `UserLibraryItem` لمالك الجلسة.
4. العملية المركبة للإضافة يجب أن تكون transaction واحدة.
5. التحقق من أن العنصر صالح للاستخدام، مثل حالته `Approved` عند تطبيق سياسة المكتبة.
6. منع إضافة عنصر لا يملكه المستخدم إذا كان عنصرًا User-owned.
7. التعامل مع العناصر الرسمية المسموح بإضافتها لكل مستخدم.
8. حذف membership فقط دون حذف `LibraryItem` أو `MediaFile`.
9. تنظيف اختيارات الجلسات عند حذف membership من المكتبة إذا قررت الخدمة محاكاة سلوك Frontend حرفيًا.
10. authorization والتحقق من المستخدم الحالي.

## 15. القيود وعدم التنفيذ

لم يتم تنفيذ:

- Migration.
- Database Update.
- اتصال لتعديل قاعدة البيانات.
- Services.
- Controllers.
- DTOs.
- Frontend changes.
- تعديل `MediaFile`.
- تعديل `LibraryItem`.
- تعديل `PostMedia`.
- Commit.
- Push.

## الخلاصة

تم إنشاء طبقتين مستقلتين للاختيارات:

- `UserLibraryItem` لعضوية المستخدم في مكتبته.
- `SessionLibraryItem` لاختيار عناصر المكتبة داخل جلسة الدراسة.

المفاتيح المركبة تمنع التكرار، والعلاقات `Restrict` تمنع حذف عناصر المكتبة أو الملفات عند إزالة الاختيارات. حذف جلسة الدراسة ينظف اختياراتها فقط عبر Cascade من الجلسة إلى صفوف الاختيار.

قاعدة أن عنصر الجلسة يجب أن يكون في مكتبة مالك الجلسة لا يمكن فرضها بمرجعية بسيطة دون إعادة تصميم العلاقات، لذلك وثقت كمسؤولية Service مستقبلية مع transaction والتحقق من الملكية.

تم تنفيذ Build بنجاح، والتغييرات محصورة في كياني الاختيار وتهيئاتهما وDbSets والتقرير. لم تُنفذ Migration أو Database Update أو Commit أو Push.
