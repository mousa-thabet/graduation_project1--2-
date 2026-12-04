# المرحلة السابعة — الدفعة 7.5-A
## اعتماد وتجهيز عقد التخزين المحلي للوسائط

## 1. نطاق الدفعة

تهدف هذه الدفعة إلى تجهيز عقد تخزين للملفات الثنائية داخل Backend، بحيث:

- يستخدم تخزينًا محليًا أثناء التطوير.
- لا يخزن محتوى الملفات الثنائية داخل SQL Server.
- يفصل منطق خدمات المكتبة مستقبلًا عن مزود التخزين.
- يسمح باستبدال التخزين المحلي لاحقًا بتنفيذ Azure Blob Storage أو S3 دون تغيير منطق الخدمة المستهلكة للعقد.
- لا ينشئ كيانات `MediaFile` أو `LibraryItem`.
- لا ينشئ Controllers أو Upload APIs.
- لا يعدل Frontend.

## 2. الملفات التي تم فحصها

### بنية المشروع والإعدادات

- `graduation_project_backend/graduation_project_backend.csproj`
  - يستهدف `net10.0`.
  - لا يحتوي حزم Azure Blob أو S3.
  - لا توجد حاجة إلى إضافة NuGet package لعقد التخزين المحلي.
- `graduation_project_backend/Program.cs`
  - نمط تسجيل الخدمات باستخدام ASP.NET Core DI.
  - وجود `IAuthService` كـScoped وخدمات عامة كـSingleton.
  - وجود قسم Authorization باسم `AdminOnly`.
- `graduation_project_backend/appsettings.json`
  - الإعدادات العامة وسلسلة الاتصال وJWT وLogging.
- `graduation_project_backend/appsettings.Development.json`
  - إعدادات التطوير الحالية، ولا يحتوي أسرار تخزين.
- `graduation_project_backend/Properties/launchSettings.json`
  - تمت مراجعته ضمن فحص إعدادات التشغيل.

### البنية الحالية المتعلقة بالمحتوى

- `Data/ApplicationDbContext.cs`
- `Models/Content/PostMedia.cs`
- `Data/Configurations/PostMediaConfiguration.cs`
- الخدمات الحالية تحت `Services/` و`Services/Interfaces/`
- البحث عن `MediaFile` و`LibraryItem` و`UserLibraryItem` و`Storage` و`Upload` و`FileStream`.

نتيجة الفحص: لا توجد abstraction سابقة لتخزين الملفات، ولا توجد كيانات مكتبة/وسائط لهذه الدفعة، ولا يوجد تنفيذ تخزين خارجي قائم.

## 3. التعديلات التي أُجريت فعليًا

تم تنفيذ عقد التخزين المحلي فقط ضمن Backend:

### ملفات جديدة

1. `graduation_project_backend/Services/Media/IMediaStorage.cs`
2. `graduation_project_backend/Services/Media/MediaStorageOptions.cs`
3. `graduation_project_backend/Services/Media/MediaStorageKey.cs`
4. `graduation_project_backend/Services/Media/LocalMediaStorage.cs`
5. `graduation_project_backend/PHASE-7.5-A-LOCAL-MEDIA-STORAGE-CONTRACT-REPORT.md`

### ملفات معدلة

1. `graduation_project_backend/Program.cs`
   - تسجيل `MediaStorageOptions` من configuration.
   - تسجيل `IMediaStorage` باستخدام `LocalMediaStorage` كـSingleton.
2. `graduation_project_backend/appsettings.json`
   - إضافة إعداد نسبي لمسار التخزين المحلي.

### لم يتم تعديله

- Frontend بالكامل.
- Models الخاصة بالمكتبة أو الوسائط.
- `ApplicationDbContext` وConfigurations الخاصة بقاعدة البيانات.
- Controllers أو DTOs أو Upload APIs.
- Migrations أو قاعدة البيانات.
- أي حزم NuGet.

## 4. التصميم المقترح والمنفذ

### 4.1 `IMediaStorage`

العقد المنفذ هو:

```csharp
public interface IMediaStorage
{
	Task SaveAsync(string storageKey, Stream content, CancellationToken cancellationToken = default);
	Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default);
	Task<bool> ExistsAsync(string storageKey, CancellationToken cancellationToken = default);
	Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
}
```

مسؤولية العقد هي التعامل مع bytes و`StorageKey` فقط. لا يعرف العقد:

- المستخدم أو مالك الملف.
- نوع العنصر في المكتبة.
- حالة المراجعة.
- صلاحيات Admin.
- SQL Server.
- Controllers أو HTTP responses.
- طريقة إنشاء روابط Frontend.

هذه المسؤوليات تبقى في خدمات أعلى مستقبلًا.

### 4.2 عمليات العقد

#### `SaveAsync`

- يستقبل مفتاحًا منطقيًا و`Stream`.
- ينشئ مجلدات التخزين المطلوبة.
- يكتب إلى ملف مؤقت داخل مجلد التخزين.
- ينقل الملف المؤقت إلى الوجهة النهائية بعد نجاح النسخ.
- لا يكتب binary إلى SQL Server.

الكتابة المؤقتة تقلل احتمال ترك ملف نهائي ناقص عند انقطاع النسخ.

#### `OpenReadAsync`

- يفتح Stream للقراءة فقط.
- لا يعيد مسارًا فيزيائيًا إلى المستهلك.
- لا ينشئ URL عامًا.

#### `ExistsAsync`

- يتحقق من وجود الملف المشتق من المفتاح.
- لا يحتاج إلى معرفة metadata أو SQL Server.

#### `DeleteAsync`

- يحذف الملف المرتبط بالمفتاح فقط.
- لا يحذف أي metadata، لأن metadata غير موجودة بعد في هذه الدفعة.
- خدمة أعلى مستقبلًا يجب أن تتحقق من المراجع والصلاحيات قبل استدعائه.

## 5. التنفيذ المحلي `LocalMediaStorage`

`LocalMediaStorage` هو التنفيذ الأول للعقد، ويستخدم `IOptions<MediaStorageOptions>` و`IHostEnvironment`.

### مسار التخزين

أضيف إلى `appsettings.json`:

```json
"MediaStorage": {
  "RootPath": "App_Data/Media"
}
```

المسار:

- نسبي، وليس مرتبطًا بمجلد جهاز المطور.
- يفسر بالنسبة إلى `ContentRootPath` للتطبيق.
- لا يقع داخل `bin` أو `obj` في المسار الافتراضي.
- يمكن تغييره من configuration أو environment-specific configuration لاحقًا.
- لا يحتوي الإعداد على سر أو credential.

يمكن استخدام مسار مطلق عبر إعدادات بيئة التشغيل إذا احتاج deployment ذلك، لكن لا يوجد مسار مطلق ثابت داخل الكود أو المستودع.

### العزل عن المسار الفيزيائي

المستهلك يتعامل مع `StorageKey` فقط. `LocalMediaStorage` وحده يشتق المسار الفيزيائي من:

```text
ConfiguredRootPath + normalized StorageKey
```

لا يتم إرجاع المسار الفيزيائي إلى Frontend أو إلى خدمات أعلى كبديل عن المفتاح.

## 6. إنشاء `StorageKey`

أضيفت `MediaStorageKey.Create` لإنشاء مفتاح عشوائي باستخدام GUID بصيغة `N`، مثل:

```text
8f31c4e3d2c74d8ca2a1f0b5be1c86a4.mp3
```

الخصائص:

- لا يكشف اسم المستخدم.
- لا يكشف مسار الجهاز.
- لا يعتمد على اسم الملف الأصلي.
- لا يحتوي على drive letter أو root path.
- يقلل تصادم الأسماء باستخدام GUID.
- يسمح بامتداد normalized اختياري فقط.
- يتحقق من أن الامتداد قصير ومكون من أحرف/أرقام ونقاط.

الامتداد ليس آلية أمان أو إثباتًا لنوع MIME؛ التحقق الحقيقي من نوع ومحتوى الملف مؤجل إلى طبقة Upload/Media service مستقبلية.

لم يتم توليد StorageKey من اسم الملف الأصلي، لأن الاسم قد يحتوي محارف غير آمنة أو معلومات شخصية أو مسارات.

## 7. حماية المسارات وPath Traversal

`LocalMediaStorage` يطبق القواعد التالية على `StorageKey`:

- يرفض المفتاح الفارغ.
- يرفض المسارات المطلقة.
- يرفض backslash، حتى لا يتم تمرير مسار Windows كامل داخل المفتاح.
- يستخدم `/` كفاصل منطقي للمفاتيح المستقبلية.
- يرفض segments التي تساوي `.` أو `..`.
- يحول المسار إلى full path بعد الجمع.
- يتحقق أن الناتج ما زال يبدأ من RootPath المهيأ.
- لا يستخدم اسم الملف الأصلي لبناء المسار.

مثال مفتاح صالح مستقبليًا:

```text
sound/2026/8f31c4e3d2c74d8ca2a1f0b5be1c86a4.mp3
```

أمثلة مرفوضة:

```text
../secret.txt
sound/../../secret.txt
C:\secret.txt
/var/secrets/file
```

حماية المسار في provider المحلي لا تغني عن التحقق من الصلاحيات في خدمة الأعمال. يجب أن يقرر المستهلك من يملك حق قراءة أو حذف المفتاح قبل استدعاء العقد.

## 8. الفرق بين StorageKey والمسار الفيزيائي والرابط

### StorageKey

معرف منطقي داخلي للملف، مثل:

```text
sound/2026/8f31c4e3d2c74d8ca2a1f0b5be1c86a4.mp3
```

يمكن حفظه مستقبلًا في SQL Server كـmetadata. لا يفترض وجود drive أو operating system معين.

### المسار الفيزيائي

الموقع المحلي الفعلي، مثل:

```text
<ContentRootPath>/App_Data/Media/sound/2026/8f31c4e3d2c74d8ca2a1f0b5be1c86a4.mp3
```

هذا تفصيل داخلي للتنفيذ المحلي، ولا يجب تخزينه كمرجع API أو إرساله إلى Frontend.

### الرابط المقدم إلى Frontend

الرابط ليس جزءًا من عقد التخزين الحالي. خدمة/Controller مستقبلية يمكنها:

- فتح Stream عبر `IMediaStorage` وإرجاع response محمي.
- أو إنشاء URL مؤقت/موقع موقّع عند استخدام cloud storage.
- أو إنشاء endpoint داخلي يقرأ `StorageKey` بعد authorization.

لا ينبغي أن يتوقع Frontend مسار القرص، ولا ينبغي أن يحفظ `file:///...` أو Object URL كقيمة دائمة.

## 9. الإعدادات

الإعداد الحالي المقترح والمنفذ:

```json
"MediaStorage": {
  "RootPath": "App_Data/Media"
}
```

الإعدادات التي قد تحتاجها مراحل لاحقة، ولم تُضف لأنها غير لازمة الآن:

- Provider: `Local` أو `AzureBlob` أو `S3`.
- Container/Bucket.
- Prefix.
- Public/private access policy.
- URL expiration.
- خيارات encryption أو server-side encryption.
- حجم buffer أو concurrency policy.

لا ينبغي وضع:

- Access keys.
- Connection strings لمزود التخزين السحابي.
- SAS tokens.
- Secrets.

في `appsettings.json`. عند اعتماد cloud provider، تستخدم User Secrets أو environment variables أو managed identity/secret store حسب بيئة التشغيل.

## 10. الانتقال إلى Azure Blob أو S3

يتم الانتقال عبر إضافة تنفيذ جديد للعقد، مثل:

```text
AzureBlobMediaStorage : IMediaStorage
S3MediaStorage        : IMediaStorage
```

يستمر منطق الخدمة الأعلى في استدعاء:

- `SaveAsync(storageKey, stream)`.
- `OpenReadAsync(storageKey)`.
- `ExistsAsync(storageKey)`.
- `DeleteAsync(storageKey)`.

ويختلف provider فقط في:

- طريقة إنشاء العميل.
- bucket/container.
- تحويل `StorageKey` إلى blob key أو object key.
- آلية القراءة والكتابة والحذف.
- إنشاء رابط مؤقت، إذا أضيفت عملية روابط إلى abstraction مستقبلًا.

لا ينبغي أن يضع منطق المكتبة شروطًا مثل `if Azure` أو `if S3`. اختيار التنفيذ يكون في Composition Root (`Program.cs`) أو factory/options، مع إبقاء أسماء المفاتيح المنطقية ثابتة.

إذا احتاجت cloud implementation إلى URLs موقعة، فيفضل إضافة عقد مستقل مثل `IMediaUrlProvider` بدل توسيع `IMediaStorage` بعملية لا يحتاجها كل provider. هذا القرار مؤجل حتى ظهور API فعلي للقراءة.

## 11. حدود MIME والحجم

لم يتم وضع حدود في عقد التخزين الحالي، للأسباب التالية:

- هذه الدفعة تثبت التخزين، لا سياسة قبول الملفات.
- تقرير Frontend السابق أظهر حدودًا مختلفة لبعض المسارات، وعدم وجود حد مثبت لمشاهد المستخدم.
- MIME القادم من العميل لا يكفي وحده كتحقق أمني.

قرارات مؤجلة:

- الحد الأقصى لحجم كل نوع.
- أنواع MIME والامتدادات المقبولة لكل Sound/Scene.
- هل الصور والفيديو والصوت لها سياسات مختلفة.
- هل يلزم فحص محتوى الملف أو Malware scanning.
- هل يلزم transcoding أو استخراج metadata.
- هل يسمح بامتدادات بلا suffix.
- هل توجد حدود مدة للصوت أو الفيديو.

هذه القواعد يجب أن تنفذ في خدمة الرفع المستقبلية قبل استدعاء `IMediaStorage`، لا داخل provider المحلي فقط.

## 12. القرارات التي لا تزال تحتاج اعتمادًا

1. هل `StorageKey` يتضمن prefix منطقيًا حسب النوع والمالك، أم يبقى flat key؟
2. هل الملفات المحلية تستمر بعد حذف سجل metadata، أم توجد عملية cleanup صريحة؟
3. هل حذف الملف يكون hard delete أم soft delete/garbage collection؟
4. هل يجب دعم التزامن عند حفظ نفس المفتاح، أم تمنع الخدمة إعادة استخدام المفتاح؟
5. هل يحتاج العقد إلى عملية overwrite صريحة، أم يبقى `SaveAsync` fail-if-exists كما هو التنفيذ الحالي؟
6. من يملك صلاحية القراءة والحذف عند إضافة API؟
7. ما Provider السحابي المستهدف أولًا: Azure Blob أم S3؟
8. هل cloud provider يستخدم managed identity أو secret-based credentials؟
9. هل نحتاج `IMediaUrlProvider` مستقلًا للروابط المؤقتة؟
10. هل يحتاج تاريخ جلسة الدراسة إلى نسخة metadata immutable عند حذف عنصر المكتبة؟

## 13. التحقق

تم تنفيذ:

- فحص static للملفات الجديدة والمعدلة.
- إصلاح خطأ compilation بسيط في فحص امتداد `StorageKey`.
- Build للمشروع بنجاح باستخدام `graduation_project_backend.csproj`.

لم يتم تنفيذ:

- Migration.
- Database Update.
- اتصال أو تعديل لقاعدة البيانات.
- Upload API.
- Frontend changes.
- اختبار تكاملي مع Azure أو S3.
- Commit أو Push.

## 14. الخلاصة

التنفيذ الحالي يضيف الحد الأدنى المناسب لعقد تخزين قابل للتبديل:

- `IMediaStorage` يمثل العقد.
- `LocalMediaStorage` يوفر التخزين المحلي خارج `bin` و`obj` افتراضيًا.
- `MediaStorageOptions` يجعل RootPath قابلًا للضبط.
- `MediaStorageKey` ينشئ مفاتيح لا تكشف مسارات الجهاز.
- حماية المسارات تمنع Path Traversal.
- لا يتم تخزين binary داخل SQL Server.
- لا يعرف منطق التخزين شيئًا عن كيانات المكتبة أو المراجعة أو المستخدمين.

تم حصر التغييرات في عقد التخزين المحلي وإعداداته وتقرير هذه الدفعة. لا توجد تعديلات Frontend، ولا كيانات Media/Library، ولا Controllers، ولا Migrations أو Database Updates.
