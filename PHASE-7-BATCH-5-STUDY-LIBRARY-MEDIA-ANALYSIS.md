# المرحلة السابعة — الدفعة الخامسة
## تحليل Study Library & Media Management

> هذا تقرير تحليل قراءة فقط. لم يتم تعديل Frontend أو Backend، ولم يتم إنشاء كيانات أو Configurations أو Migration، ولم يتم تنفيذ Database Update أو Build أو Commit أو Push.

## الملخص التنفيذي

- Frontend يملك ثلاث طبقات من الاختيار:
  1. قوائم ثابتة/رسمية وعامة للعناصر المتاحة.
  2. `My Library`، وهي قائمة IDs يختارها المستخدم.
  3. `My Session`، وهي قوائم IDs فرعية من `My Library` تحدد ما يظهر في الجلسة الحالية.
- `My Session` ليست نسخة ملفات مستقلة؛ هي اختيار مرجعي داخل سجل المكتبة المحلي.
- حذف عنصر من `My Library` يزيله أيضًا من `My Session`.
- نقل عنصر إلى `My Session` يضيفه تلقائيًا إلى `My Library` إذا لم يكن موجودًا.
- المستخدم لا يرفع الملفات الرسمية؛ رفع المكتبة الرسمية يتم من لوحة الإدارة التجريبية.
- رفع المستخدمين للأصوات والخلفيات يبدأ بحالة `pending`، ثم يغير الأدمن الحالة إلى `approved` أو `rejected`.
- الملفات الثنائية تحفظ حاليًا في IndexedDB، والبيانات الوصفية تحفظ في localStorage. هذا Mock محلي وليس Backend persistence.
- لا توجد في Backend الحالي كيانات `MediaFile` أو `LibraryItem` أو `UserLibraryItem`.
- الموجود المرتبط بالوسائط هو `PostMedia`، لكنه يربط `Post` بـ`MediaId` ولا يمثل مكتبة الدراسة أو تخزين الملفات.
- `StudySession` و`StudySessionSegment` موجودان، لكن `StudySessionSegment.SoundIdsJson` يحفظ IDs الأصوات فقط، ولا يحفظ Snapshot كاملًا لبيانات الوسيط أو المشهد.
- لا توجد حاجة مثبتة إلى كيان واحد عام يجمع كل الاستخدامات. التوصية الأفضل هي فصل الملف الفيزيائي عن عنصر المكتبة وعن اختيار المستخدم، ثم إضافة مراجع تاريخية للمقاطع عند اعتماد التنفيذ.

## 1. الملفات والـ hooks التي تم فحصها

### Hooks وUtilities

- `graduation_project_frontend/graduation_project1/src/hooks/useMyLibrary.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useMySounds.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useMyScenes.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useOfficialLibrary.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useUploadRequests.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useStudySession.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useSessionTimer.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useSoundMixer.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useSharedStorage.js`
- `graduation_project_frontend/graduation_project1/src/utils/mediaStore.js`
- `graduation_project_frontend/graduation_project1/src/utils/sounds.js`
- `graduation_project_frontend/graduation_project1/src/utils/ambientSound.js`

### صفحات ومكونات Frontend

- `graduation_project_frontend/graduation_project1/src/pages/Study/Library/Library.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Library/MyLibraryTab.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Library/MyScenes.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Admin/AdminLibrary.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Admin/AdminRequests.jsx`
- `graduation_project_frontend/graduation_project1/src/layouts/StudyLayout/StudyLayout.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Session/Session.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Session/SessionPlanner/SessionPlanner.jsx`
- `graduation_project_frontend/graduation_project1/src/data/sessionSounds.js`
- `graduation_project_frontend/graduation_project1/src/data/sessionScenes.js`

### Backend

- `graduation_project_backend/Models/Content/PostMedia.cs`
- `graduation_project_backend/Models/Content/MediaType.cs`
- `graduation_project_backend/Data/Configurations/PostMediaConfiguration.cs`
- `graduation_project_backend/Models/Study/StudySession.cs`
- `graduation_project_backend/Models/Study/StudySessionSegment.cs`
- `graduation_project_backend/Data/Configurations/StudySessionConfiguration.cs`
- `graduation_project_backend/Data/Configurations/StudySessionSegmentConfiguration.cs`
- `graduation_project_backend/Data/ApplicationDbContext.cs`

كما تم البحث عن:

- `MediaFile`
- `LibraryItem`
- `UserLibraryItem`
- `MediaId`
- `useMyLibrary`
- `useMySounds`
- `useMyScenes`
- `useOfficialLibrary`
- `upload`
- `approved`
- `rejected`
- `pending`

## 2. السلوك الفعلي لكل مكتبة

## 2.1 My Library

المصدر هو `useMyLibrary.js`، ومفتاح التخزين:

```text
areatk-my-library
```

بنية البيانات المحلية:

```javascript
{
  sounds: ["id-1", "id-2"],
  scenes: ["scene-1"],
  session: {
	sounds: ["id-1"],
	scenes: ["scene-1"]
  }
}
```

السلوك:

- `sounds`: IDs الأصوات التي أضافها المستخدم إلى مكتبته.
- `scenes`: IDs المشاهد التي أضافها المستخدم إلى مكتبته.
- `session.sounds`: IDs الأصوات المختارة للجلسة.
- `session.scenes`: IDs المشاهد المختارة للجلسة.
- الإعداد الافتراضي يضع أصوات `SESSION_SOUNDS` ومشاهد `SESSION_SCENES` في المكتبة والجلسة معًا.
- التغيير يحفظ في localStorage.
- يوجد تزامن بين تبويبات المتصفح عبر `useStorageSync`.

لا يتم تخزين كائن الصوت أو المشهد داخل My Library، بل IDs فقط. الكائن الكامل يأتي من القوائم المتاحة التي يبنيها `StudyLayout`.

## 2.2 My Sounds

المصدر هو `useMySounds.js`، ويستخدم `createUploadStore` بمفتاح:

```text
areatk-my-sounds
```

كل عنصر رفع مستخدم يحتوي فعليًا على شكل قريب من:

```javascript
{
  id,
  name,
  duration,
  fileName,
  size,
  uploader,
  status,
  reason,
  createdAt,
  reviewedAt,
  isNotified,
  url
}
```

السلوك:

- الرفع ينشئ طلبًا جديدًا بحالة `pending`.
- لا يدخل الصوت إلى `approved` إلا بعد تغيير الحالة إلى `approved` ووجود رابط تشغيل.
- `approved` يحول العنصر إلى صيغة خلاط الجلسة:

```javascript
{
  id,
  name,
  icon: "music",
  src: url,
  isMine: true
}
```

- المستخدم يستطيع حذف الطلب/العنصر عبر `remove`.
- المستخدم يستطيع تشغيل الصوت أو تجربته من واجهة المكتبة.
- لا يوجد Backend أو API في هذا المسار.

## 2.3 My Scenes

المصدر هو `useMyScenes.js`، ومفتاح التخزين:

```text
areatk-my-scenes
```

أنواع الملفات المقبولة في Frontend:

- صورة: أي MIME يبدأ بـ`image/`.
- فيديو: أي MIME يبدأ بـ`video/`.

`SCENE_ACCEPT` هو:

```text
image/*,video/*
```

كل عنصر يحتوي، حسب المسار الفعلي، على:

- `id`.
- `name`.
- `mediaType`: `image` أو `video`.
- `fileName`.
- `size`.
- `uploader`.
- `status`.
- `reason`.
- `createdAt`.
- `reviewedAt` عند المراجعة.
- `url` مؤقت للتشغيل.

السلوك:

- الرفع يبدأ بحالة `pending`.
- المقبول فقط يدخل إلى `myScenes.approved`.
- المشاهد المقبولة تضاف إلى قائمة مشاهد الجلسة المتاحة في `StudyLayout`.
- يوجد حذف من قائمة الطلبات والملف المحلي.
- الخلفية يمكن أن تكون صورة أو فيديو.
- لا يوجد حد حجم لرفع مشهد المستخدم في الواجهة الحالية؛ التعليق في `useMyScenes.js` يذكر ذلك صراحة.

## 2.4 Official Library

المصدر هو `useOfficialLibrary.js`، ومفتاح metadata:

```text
areatk-official-library
```

الرفع يتم من `AdminLibrary.jsx`، وليس من واجهة الطالب.

أنواع العناصر الرسمية:

- `sound`.
- `scene`.

حدود Frontend الرسمية:

```javascript
sound: {
  accept: "audio/*",
  type: "audio/",
  maxSize: 15 * 1024 * 1024
}

scene: {
  accept: "video/*",
  type: "video/",
  maxSize: 60 * 1024 * 1024
}
```

مهم: `Official Library` تقبل للمشهد الرسمي `video/*` فقط حسب `OFFICIAL_LIMITS`، بينما `My Scenes` تقبل صورة أو فيديو. هذا اختلاف فعلي يجب عدم تسويته افتراضيًا.

عنصر المكتبة الرسمية يحتوي على الأقل:

```javascript
{
  id,
  kind,
  name: { ar, en },
  duration,
  size,
  createdAt,
  url,
  label
}
```

السلوك:

- `useOfficialLibrary.add` يحفظ الملف أولًا في IndexedDB، ثم يضيف metadata إلى localStorage.
- العناصر الرسمية لا تمر بحالة `pending` داخل المسار الحالي؛ إضافة الأدمن تجعلها جاهزة مباشرة.
- الأدمن يستطيع حذف العنصر، وحذف الملف المحلي، وإبطال Object URL.
- الطلاب يقرؤون العناصر الرسمية ويستخدمونها، لكن لا يعدلونها.
- توجد مزامنة بين التبويبات عبر `useStorageSync`.

هذا السلوك Mock محلي؛ لا يثبت أن الموافقة النهائية في Backend يجب أن تتجاوز Workflow مراجعة. إذا كان الرفع الإداري نفسه يحتاج تدقيقًا، ينبغي أن يكون ذلك قرارًا صريحًا.

## 2.5 My Session sounds وMy Session scenes

في `StudyLayout.jsx`:

```javascript
const scenes = [...SESSION_SCENES, ...official.scenes, ...myScenes.approved];
const librarySounds = [...SESSION_SOUNDS, ...official.sounds, ...COMMUNITY_SOUNDS, ...mySounds.approved];

const sessionSounds = librarySounds.filter((sound) => library.inSession("sounds", sound.id));
const sessionScenes = scenes.filter((scene) => library.inSession("scenes", scene.id));
```

إذًا My Session ليست نسخة من الملفات أو العناصر. هي:

- IDs مختارة داخل `library.session`.
- View مشتق من العناصر المتاحة حاليًا.
- إذا كان ID موجودًا لكن العنصر لم يعد ضمن القائمة المتاحة، لا يظهر بسبب `filter`.

في `Session.jsx`:

- `sessionSounds` تمر إلى `SoundMixer`.
- `sessionScenes` تستخدم لاختيار المشهد.
- المشهد المختار هو `session.sceneId` إذا وجد داخل `sessionScenes`.
- إذا لم يوجد، يستخدم أول مشهد في `sessionScenes`، ثم `SESSION_SCENES[0]` كـ fallback.

المراجع الفعلية:

- `StudyLayout.jsx:109-116`.
- `Session.jsx:20-26`.
- `Session.jsx:162`.
- `Session.jsx:164-185`.

## 3. الفرق بين My Library وMy Session

| الجانب | My Library | My Session |
|---|---|---|
| المعنى | العناصر التي حفظها المستخدم | العناصر المختارة للاستخدام في الجلسة |
| التخزين | IDs في `sounds` و`scenes` | IDs في `session.sounds` و`session.scenes` |
| هل ينسخ الملف؟ | لا | لا |
| هل ينسخ metadata؟ | لا | لا |
| مصدر الكائن الكامل | قوائم العناصر المتاحة | filter على نفس القوائم |
| إزالة من المكتبة | يزيل أيضًا من الجلسة | لا يزيل من المكتبة عند الإزالة من الجلسة |
| الإضافة للجلسة | لا تحدث تلقائيًا عند حفظ عنصر جديد | `toggleSession` يضيفه للمكتبة إذا لم يكن موجودًا |
| التخزين | localStorage | نفس localStorage داخل كائن واحد |

سلوك التزامن:

- `toggleSession` إذا أضاف عنصرًا إلى الجلسة يضيفه أيضًا إلى المكتبة.
- `toggleSession` عند الإزالة من الجلسة لا يزيله من المكتبة.
- `toggle` عند الإزالة من المكتبة يزيل نفس ID من الجلسة.
- `moveAllToSession` ينسخ قوائم IDs الحالية إلى قوائم session.
- لا توجد عملية تنظيف تلقائية لـIDs التي لم تعد موجودة في مصدر العناصر.

## 4. نماذج البيانات الحالية في Frontend

### 4.1 أصوات المنصة

`sessionSounds.js` يعرّف أصواتًا مولدة داخل المتصفح:

```javascript
{
  id,
  icon,
  recipe
}
```

الأصوات الافتراضية مثل `rain` و`waves` و`wind` لا تحتاج ملفًا ثنائيًا؛ `useSoundMixer` يستدعي `createAmbientSound(recipe)`.

### 4.2 أصوات المجتمع التجريبية

توجد عناصر مثل:

```javascript
{
  id,
  name,
  uploader,
  icon,
  recipe
}
```

وهي أيضًا مولدة محليًا في النسخة الحالية، وليست Media files حقيقية.

### 4.3 مشاهد المنصة

`sessionScenes.js` يحتوي:

```javascript
{ id }
```

للمشاهد CSS، وأحيانًا:

```javascript
{ id, src: "/videos/study.mp4" }
```

للمشهد الفيديو.

### 4.4 أصوات ومشاهد المستخدم والرسمية

العنصر الإداري أو طلب الرفع يملك metadata منفصلة عن الملف، بينما `url` يتم اشتقاقه من Object URL عند تحميل Blob من IndexedDB.

`url` ليس معرفًا دائمًا ولا يجب تخزينه كمرجع Backend؛ هو رابط ذاكرة مؤقت للمتصفح.

## 5. آلية الرفع والتخزين الحالية

## 5.1 ملفات المستخدم

`useUploadRequests.upload` ينفذ بالترتيب:

1. ينشئ ID مثل `u-<uuid>` للصوت أو `s-<uuid>` للمشهد.
2. ينشئ metadata بحالة `pending`.
3. يحفظ الملف أولًا عبر `saveMedia(id, file)`.
4. يحفظ metadata في localStorage عبر `store.update`.
5. يرسل تحديثًا للتبويبات الأخرى.

الملف نفسه لا يدخل localStorage؛ metadata فقط تدخل localStorage.

## 5.2 Official Library

`useOfficialLibrary.add`:

1. ينشئ ID مثل `o-<uuid>`.
2. يحفظ Blob/File في IndexedDB.
3. يحفظ metadata الرسمية في localStorage.
4. يقرأ الملف من IndexedDB عند الحاجة.
5. ينشئ `URL.createObjectURL(blob)` للتشغيل.
6. يستخدم `URL.revokeObjectURL` عند إغلاق الصفحة أو حذف العنصر.

## 5.3 mediaStore.js

قاعدة IndexedDB:

```text
Database: areatk-media
Object store: files
```

العمليات:

- `saveMedia(id, file)`: `put` للملف أو Blob.
- `getMedia(id)`: جلب الملف.
- `deleteMedia(id)`: حذف الملف.

هذا تخزين محلي للـMock، وليس بديلًا عن Object Storage أو Blob Storage في Backend.

## 6. حالات المراجعة والصلاحيات

### الحالات

الحالات الفعلية في طلبات المستخدم:

- `pending`.
- `approved`.
- `rejected`.

عند الرفض يمكن حفظ:

- `reason` كمفتاح سبب.
- `reasonText` للطلبات القديمة أو النص الجاهز.
- `reviewedAt`.

عند القبول:

- `reason` يصبح `null`.
- العنصر يظهر في قائمة العناصر المقبولة.
- الصوت يدخل قائمة الأصوات الممررة إلى الخلاط.
- المشهد يدخل قائمة المشاهد المقبولة.

### من يغير الحالة في Frontend

`AdminRequests.jsx` يعرض طلبات المستخدمين، ويستدعي:

```javascript
sounds.reviewSound(item.id, isApproved, reason)
scenes.reviewScene(item.id, isApproved, reason)
```

لكن التنفيذ الحالي لا يمثل صلاحية Backend حقيقية:

- `useAdminSession` يستخدم حسابًا تجريبيًا ثابتًا.
- بيانات الدخول موجودة في Frontend.
- `review` يمكن استدعاؤها من hook دون Enforcement حقيقي للخادم.
- localStorage قابل للتعديل من العميل.

الاستنتاج المؤكد: Workflow المراجعة موجود وظيفيًا في Mock فقط. لا يجوز اعتبار هذا دليلًا على أمن أو صلاحيات Backend.

### Official Library

الإضافة الرسمية تتم من `AdminLibrary.jsx` عبر `useOfficialLibrary.add` وتصبح متاحة مباشرة بلا `pending`.

هذا فرق بين:

- User uploads: pending ثم review.
- Official admin uploads: جاهزة مباشرة في Mock.

في Backend المستقبلي يجب حماية عمليات الإدارة بدور Admin فعلي، وألا يكون `Approved` نتيجة مجرد رفع الملف.

## 7. أنواع الملفات والأحجام والمدد

### أصوات المستخدم

في `Library.jsx`:

- MIME يبدأ بـ`audio/`.
- الحد الأقصى: 15 MB.
- يتم استخراج المدة من الملف عبر `readAudioDuration`.
- الملف التالف أو غير القابل لقراءة المدة يرفض محليًا.
- الاسم بحد أقصى 40 حرفًا.

### المشاهد المستخدم

في `MyScenes.jsx` و`useMyScenes.js`:

- صورة أو فيديو.
- لا يوجد حد حجم مستخدم مثبت في Frontend الحالي.
- يتم تحديد `mediaType` إلى `image` أو `video`.
- الاسم بحد أقصى 40 حرفًا.
- تتم معاينة الملف عبر Object URL.

### Official sound

في `AdminLibrary.jsx` و`useOfficialLibrary.js`:

- MIME يبدأ بـ`audio/`.
- الحد الأقصى: 15 MB.
- المدة تُقرأ وتُحفظ في metadata.
- الاسم العربي مطلوب، والإنجليزي اختياري ويستخدم العربي كبديل.
- كل اسم بحد أقصى 40 حرفًا.

### Official scene

- MIME يبدأ بـ`video/` فقط.
- الحد الأقصى: 60 MB.
- المدة لا تُقرأ أو تحفظ كمدة فيديو في المسار الحالي؛ `duration` قد تبقى `null`.
- الاسم العربي مطلوب والإنجليزي اختياري.

### ما لم يثبت

لم يثبت Frontend:

- حد أقصى لمدة الصوت.
- حد أقصى لحجم مشاهد المستخدم.
- قائمة امتدادات دقيقة لكل MIME.
- فحص أمني لمحتوى الملف أو Malware scan.
- Transcoding.
- استخراج checksum أو MIME موثوق من الخادم.

## 8. ربط MediaId بالعناصر والجلسات

### Frontend

Frontend يستخدم `id` للعنصر كمعرف مشترك بين:

- metadata في localStorage.
- مفتاح الملف في IndexedDB.
- ID في My Library وMy Session.
- ID داخل `src`/`url` بصورة غير مباشرة.

لكن هذا ID محلي Mock، وليس `MediaId` Backend.

### StudySessionSegment

Backend الحالي يحتوي:

```csharp
public string? SoundIdsJson { get; set; } = "[]";
```

وهذا يحفظ IDs أصوات المقطع، لكنه لا يحفظ:

- MediaFileId.
- نوع مصدر الصوت: platform/official/user/generated.
- اسم الصوت وقت الجلسة.
- URI التخزين.
- checksum/version.
- Snapshot للمشهد.

`StudySession` يحتوي `SceneId`، وهو مرجع نصي/معرف للمشهد المختار، لكنه لا يمثل علاقة FK مثبتة إلى كيان مكتبة.

### التوصية التاريخية

للحفاظ على مراجع الجلسات التاريخية، يجب أن تحتوي Service المستقبلية عند بدء/تشغيل الجلسة على Snapshot كافٍ في `PlanSegmentsJson` و`SoundIdsJson` أو نموذج تاريخي معتمد، بحيث لا يؤدي حذف عنصر المكتبة إلى جعل سجل الجلسة غير مفهوم.

لا يجب تخزين `url` المؤقت أو Data URL داخل سجلات الجلسة.

قبل إضافة حقول جديدة، يلزم قرار هل IDs الحالية كافية للتاريخ، أم نحتاج snapshot metadata/versions. هذه فجوة تصميمية تحتاج اعتمادًا، وليست مبررًا لإضافة كيان غير مثبت في هذه المرحلة.

## 9. ما يجب تخزينه في SQL Server وما يجب أن يكون خارجيًا

### SQL Server

يصلح لتخزين metadata والعلاقات، مثل:

- `Id`.
- نوع العنصر: Sound/Scene.
- مالك العنصر أو مصدره.
- اسم العرض أو أسماء مترجمة.
- MIME type بعد التحقق من الخادم.
- حجم الملف.
- مدة الصوت إن كانت متاحة.
- نوع المشهد: Image/Video.
- حالة المراجعة.
- سبب الرفض.
- أوقات الإنشاء والمراجعة والحذف.
- External storage key.
- checksum عند اعتماد الحاجة.
- Version أو immutable reference عند الحاجة التاريخية.

### External Object Storage

يصلح لتخزين:

- محتوى الصوت الثنائي.
- محتوى الصورة.
- محتوى الفيديو.
- نسخ preview أو thumbnails عند الحاجة.

لا يوصى بتخزين:

- Blob/File داخل SQL Server.
- Data URL.
- Object URL الخاص بالمتصفح.
- `MediaStream`.

### الفصل المقترح

ينبغي فصل:

1. الملف الفيزيائي/الـ media asset.
2. عنصر المكتبة وبيانات العرض والمراجعة.
3. اختيار المستخدم داخل مكتبته.
4. اختيار العنصر داخل جلسة المستخدم.

لا يعني ذلك أن كل هذه الكيانات يجب إنشاؤها دفعة واحدة؛ التقسيم يوضح المسؤوليات فقط.

## 10. مقارنة Frontend مع Backend الحالي

### الموجود في Backend

#### PostMedia

`PostMedia` يحتوي:

- `Id`.
- `PostId`.
- `MediaId`.
- `MediaType`.
- `Name`.
- `SortOrder`.

وتهيئته توفر فهارس مرتبطة بالمنشور والترتيب وMediaId.

لكن:

- لا يوجد `MediaFile` يشير إليه فعليًا في الكود المفحوص.
- لا توجد ملكية مستخدم للملف في PostMedia.
- لا توجد حالة مراجعة.
- لا توجد علاقة بمكتبة الدراسة.
- لا توجد علاقة بـStudySessionSegment.

لذلك لا يصلح PostMedia وحده كنموذج لمكتبة الدراسة.

#### StudySession

يحتوي `SceneId` و`PlanSegmentsJson`، لكنه لا يرتبط بكيان وسائط أو مكتبة.

#### StudySessionSegment

يحتوي `SoundIdsJson` وSnapshot أصوات نصي، لكنه لا يملك FK أو metadata مادية للوسائط.

#### ApplicationDbContext

يسجل:

- `PostMedia`.
- `StudySession`.
- `StudySessionSegment`.

ولا يسجل:

- `MediaFiles`.
- `LibraryItems`.
- `UserLibraryItems`.
- جداول طلبات الرفع أو المراجعة.

### الفجوات المؤكدة

1. لا يوجد نموذج Backend لملف خارجي وmetadata الخاصة به.
2. لا يوجد نموذج Backend يفصل الرسمي عن المستخدم.
3. لا يوجد نموذج Backend لعضوية المستخدم في المكتبة.
4. لا يوجد نموذج Backend لمراجعة الرفع وحالته.
5. لا يوجد نموذج Backend لاختيار العناصر في My Session.
6. لا توجد علاقات تاريخية واضحة بين StudySessionSegment والوسائط المستخدمة.
7. لا يوجد Backend لحذف آمن يتحقق من المراجع النشطة أو التاريخية.
8. لا توجد صلاحية Admin حقيقية لمسار المكتبة في Backend.
9. قيود حجم/نوع الملفات موجودة في Frontend فقط وليست حماية كافية.
10. مشاهد المستخدم لا تملك حد حجم فعليًا في Frontend الحالي، لذلك لا يمكن استنتاج حد Backend من السلوك.

## 11. الكيانات الموجودة والكيانات الناقصة

### كيانات موجودة

- `PostMedia`: موجود، لكنه خاص بسياق المنشورات.
- `StudySession`: موجود.
- `StudySessionSegment`: موجود.

### كيانات غير موجودة

لم يجد الفحص:

- `MediaFile`.
- `LibraryItem`.
- `UserLibraryItem`.
- `StudySessionMedia`.
- `UploadRequest` Backend.
- `MediaReview` Backend.
- `OfficialLibraryItem` Backend.
- `StudySessionSound` أو snapshot relation مستقل.

### عدم التوصية بإنشاء كل شيء دفعة واحدة

السلوك يثبت الحاجة إلى طبقات وظيفية، لكنه لا يثبت أن كل طبقة يجب أن تكون كيانًا منفصلًا في الدفعة التالية. يجب أولًا تحديد حدود المنتج وStorage provider وقرار تاريخية المراجع.

## 12. العلاقات والفهارس والقيود المقترحة

هذه توصيات تصميمية فقط، وليست تنفيذًا.

### 12.1 Media asset / file metadata

كيان محتمل لملف خارجي واحد، إذا اعتمد التصميم:

- `Id: Guid`.
- `StorageKey: string` مطلوب وفريد.
- `OriginalFileName: string`.
- `ContentType: string`.
- `SizeBytes: long`.
- `DurationSeconds: int?` أو دقة زمنية تعتمد على الحاجة.
- `Checksum: string?` عند اعتماد deduplication.
- `CreatedAtUtc`.
- حالة lifecycle/deletion عند الحاجة.

يجب ألا يحتوي binary content.

فهارس محتملة:

- Unique على `StorageKey`.
- Unique على checksum فقط إذا كان deduplication مقصودًا.

### 12.2 Library item

كيان محتمل لعنصر Sound/Scene، قد يحتوي:

- `Id: Guid`.
- `MediaFileId: Guid` للملف الخارجي عند وجوده.
- `Kind`.
- `Name` أو أسماء مترجمة حسب قرار المنتج.
- `OwnerUserId?` لتمييز المستخدم عن الرسمي.
- `ReviewStatus`.
- `ReviewReason?`.
- `ReviewedAtUtc?`.
- `CreatedAtUtc`.
- `DeletedAtUtc?` أو lifecycle وفق سياسة الحذف.

يجب عدم اعتبار `OwnerUserId = null` تلقائيًا دليلًا كافيًا على الرسمي دون قرار واضح؛ يمكن استخدام مصدر/نوع ملكية صريح إذا احتاج التصميم.

قيود محتملة:

- النصوص غير فارغة.
- الحجم أكبر من صفر وأقل من حد الخادم.
- نوع العنصر ضمن enum معتمد.
- الحالة ضمن Pending/Approved/Rejected.
- الملف موجود فقط عند الحالات المسموح بها.

### 12.3 User library selection

كيان محتمل لعضوية المستخدم:

- `UserId`.
- `LibraryItemId`.
- `CreatedAtUtc`.

المفتاح/الفهرس:

- Unique `(UserId, LibraryItemId)`.

### 12.4 Session selection

لا يوجد دليل أن My Session تحتاج جدولًا مستقلًا عن عضوية المكتبة إذا كانت فقط اختيارًا دائمًا للمستخدم. يمكن أن تكون:

- علاقة منفصلة `(UserId, LibraryItemId, IsInSession)`، أو
- جدول ترتيب/اختيار إذا احتاج المنتج ترتيبًا مستقلًا.

لا يوجد في Frontend الحالي ترتيب My Session مستقل، فقط ترتيب IDs القائمة، لذلك لا يوصى بإضافة `SortOrder` دون حاجة.

### 12.5 المراجعة

يمكن أن تكون حالة المراجعة على عنصر المكتبة إذا كان لكل عنصر قرار واحد. أما إذا احتجنا تاريخ قرارات أو أكثر من مراجعة، فيلزم كيان سجل مراجعة مستقل.

FrontEnd الحالي يثبت آخر حالة وسبب الرفض، لكنه لا يثبت الحاجة إلى تاريخ كامل للقرارات.

### 12.6 مراجع الجلسة التاريخية

يجب عدم حذف أو إعادة تفسير مراجع الوسائط المستخدمة في Session History.

الخيارات:

- Snapshot metadata داخل `PlanSegmentsJson`/حقل تاريخي معتمد.
- Versioned library item/media asset.
- جدول SessionMedia مستقل إذا احتاجت الاستعلامات علاقات حقيقية.

لا يُحسم الخيار من Frontend الحالي وحده.

## 13. قواعد الحفظ والحذف

### الحفظ

1. رفع الملف إلى external object storage بعد التحقق من الحجم والنوع والمحتوى في Backend.
2. حفظ metadata في SQL Server.
3. إنشاء الحالة `Pending` لرفع المستخدم.
4. عدم إتاحة العنصر في My Session قبل `Approved`.
5. جعل قرار Admin محميًا بصلاحية Backend حقيقية.
6. حفظ storage key داخليًا، وعدم حفظ Object URL أو Data URL.
7. استخدام روابط مؤقتة/موقعة عند تقديم الملف للعميل.

### حذف ملف مستخدم Pending

يمكن حذف طلب pending وملفه الخارجي إذا لم توجد مراجع أخرى، مع عملية ذرية/تعويضية تمنع orphan metadata أو orphan object.

### حذف ملف Rejected

يوصى بالسماح بحذف الملف الخارجي بعد الاحتفاظ بالقرار metadata بالقدر المطلوب للتدقيق، أو حذف الطلب كاملًا حسب سياسة المنتج. لا يوجد قرار Frontend تاريخي واضح حول الاحتفاظ بالطلبات المحذوفة.

### حذف ملف Approved

لا ينبغي حذف الملف الفيزيائي مباشرة إذا:

- ما زال عنصر المكتبة ظاهرًا لمستخدم.
- موجود في My Session لمستخدم.
- مستخدمًا في Session History.
- مرتبطًا بمراجع أخرى.

التوصية:

- soft delete أو حالة غير متاحة أولًا.
- منع الاستخدامات الجديدة.
- الاحتفاظ بالملف أو نسخة تاريخية ما دامت جلسات سابقة تحتاجه.
- garbage collection لاحقًا بعد التأكد من انعدام المراجع.

### حذف عنصر من My Library

في Frontend، هذا يحذف الاختيار من مكتبة المستخدم والجلسة، لكنه لا يحذف الملف الأصلي من IndexedDB إذا كان الملف رفعًا منفصلًا؛ `useMyLibrary` لا يستدعي `deleteMedia`.

هذا يوضح أن membership deletion وmedia deletion عمليتان مختلفتان ويجب ألا تندمجا تلقائيًا.

### حذف Upload request

`useUploadRequests.remove` يحذف metadata ثم يستدعي `deleteMedia(id)`.

في Backend يجب تنفيذ ذلك مع التحقق من:

- مالك الطلب.
- حالة المراجعة.
- وجود مراجع للميديا.
- صلاحية Admin إذا كان الحذف إداريًا.

## 14. الفجوات المؤكدة مقابل التحسينات الاختيارية

### نواقص مؤكدة

- عدم وجود MediaFile/asset metadata في Backend.
- عدم وجود نموذج لمكتبة المستخدم.
- عدم وجود نموذج لمراجعة رفع المستخدم.
- عدم وجود نموذج رسمي منفصل عن عناصر المستخدم.
- عدم وجود storage abstraction أو external storage key.
- عدم وجود حماية Backend للنوع والحجم والصلاحيات.
- عدم وجود علاقة تاريخية واضحة بين جلسات الدراسة والوسائط.
- عدم وجود سياسة Backend للحذف ومنع حذف الملفات المستخدمة.
- `StudySessionSegment.SoundIdsJson` لا يثبت وجود ملف أو أن ID صالح بعد الحذف.
- `StudySession.SceneId` لا يملك FK أو snapshot metadata.

### تحسينات اختيارية

- checksum وdeduplication.
- thumbnails وpreview derivatives.
- سجل مراجعات مستقل بدل آخر حالة فقط.
- ترتيب مخصص لعناصر My Session.
- soft delete موحد.
- versioning للوسائط.
- فهرسة إضافية بعد قياس الاستعلامات.
- cache أو materialized views.
- دعم صور المشاهد الرسمية، إذا قرر المنتج توحيدها مع My Scenes.

## 15. التوصية النهائية بتقسيم التنفيذ إلى دفعات صغيرة

### الدفعة A: Media storage contract

- اعتماد Provider للتخزين الخارجي.
- تحديد StorageKey وContentType وSize ومدة الصوت.
- عدم إنشاء upload API قبل تحديد حدود النوع والحجم من Backend.
- تحديد سياسة الروابط المؤقتة.

### الدفعة B: Media metadata ومالك الملف

- إنشاء كيان metadata واحد للملف الخارجي عند اعتماد الحاجة.
- فهارس StorageKey والـ checksum عند الحاجة.
- فصل binary storage عن SQL Server.
- إضافة قيود النوع والحجم وعدم الفراغ.

### الدفعة C: Library items والمراجعة

- تمثيل Sound/Scene كعناصر مكتبة.
- فصل Official عن User-owned.
- حالة Pending/Approved/Rejected.
- ربط قرار المراجعة بصلاحية Admin حقيقية.
- إضافة delete policy مناسبة.

### الدفعة D: User Library وMy Session

- ربط المستخدم بعناصر المكتبة.
- تمثيل اختيار My Session إن كان مطلوبًا على الخادم.
- منع التكرار عبر unique constraints.
- تحديد سلوك إزالة المكتبة مقابل إزالة الجلسة.

### الدفعة E: Session historical references

- حسم هل Snapshot الحالي كافٍ.
- حفظ المرجع التاريخي للصوت والمشهد عند إنشاء الجلسة/المقطع.
- منع حذف الوسائط اللازمة لتاريخ الجلسات.
- عدم تخزين URL مؤقت أو binary داخل الجلسة.

### الدفعة F: Upload/review services

- رفع آمن وفحص الخادم.
- مراجعة Admin.
- إشعارات القرار إذا اعتمدت.
- idempotency والتعامل مع الملفات اليتيمة.

### الدفعة G: Frontend integration

- استبدال localStorage/IndexedDB بمصادر API.
- تحديث My Library وMy Session من Backend.
- الحفاظ على semantics الحالية أو توثيق أي تغيير.
- فصل صفحة Session History عن History الاجتماعية.

## الخلاصة

السلوك الفعلي يثبت أن المكتبة الحالية محاكاة محلية تتكون من metadata في localStorage وملفات في IndexedDB. My Library وMy Session قائمتان من IDs، وليستا نسخًا مستقلة من الملفات. My Session اختيار فرعي من My Library، والإزالة من المكتبة تزيل الاختيار من الجلسة.

Backend الحالي لا يملك كيانًا لملف الوسائط أو المكتبة أو طلبات المراجعة. `PostMedia` لا يكفي لإدارة Study Library، و`StudySessionSegment.SoundIdsJson` و`StudySession.SceneId` لا يوفران بعد مرجعًا تاريخيًا قويًا للوسائط.

التوصية الأساسية هي عدم إنشاء كل الكيانات دفعة واحدة. يبدأ التنفيذ مستقبلًا بعقد التخزين الخارجي والـmetadata، ثم عناصر المكتبة والمراجعة، ثم عضوية المستخدم وMy Session، ثم المراجع التاريخية للجلسات. لا توجد توصية بإنشاء كيان إضافي قبل اعتماد هذه الحدود والسياسات.
