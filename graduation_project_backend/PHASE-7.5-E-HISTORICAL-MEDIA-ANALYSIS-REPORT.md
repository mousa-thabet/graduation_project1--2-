# المرحلة السابعة — الدفعة 7.5-E
## تحليل المراجع التاريخية لوسائط جلسات الدراسة

> هذا تقرير تحليل قراءة فقط. لم يتم تعديل أي ملف كود، ولم يتم إنشاء كيانات أو Configurations أو Services أو Controllers أو DTOs، ولم يتم تنفيذ Migration أو Database Update أو Commit أو Push.

## 1. الهدف والنطاق

الهدف هو تحديد كيفية حفظ مراجع الصوت والمشهد المستخدمين في جلسات الدراسة بحيث لا يؤدي:

- حذف عنصر من مكتبة المستخدم.
- إزالة عنصر من جلسة لاحقة.
- تغيير اسم أو وصف عنصر المكتبة.
- تغيير حالة عنصر User أو Official.
- حذف `LibraryItem`.
- حذف أو استبدال `MediaFile`.

إلى فقدان المعلومات اللازمة لعرض سجل جلسة قديمة أو تفسير الإحصائيات المرتبطة بها.

يشمل التحليل:

- `StudySession`.
- `StudySessionSegment`.
- `LibraryItem`.
- `MediaFile`.
- `UserLibraryItem`.
- `SessionLibraryItem`.
- `SceneId`.
- `SoundIdsJson`.
- `PlanSegmentsJson`.
- Frontend session/library/history/statistics behavior.

## 2. الملفات التي تم فحصها

### Backend

- `graduation_project_backend/Models/Study/StudySession.cs`
- `graduation_project_backend/Models/Study/StudySessionSegment.cs`
- `graduation_project_backend/Data/Configurations/StudySessionConfiguration.cs`
- `graduation_project_backend/Data/Configurations/StudySessionSegmentConfiguration.cs`
- `graduation_project_backend/Models/Media/MediaFile.cs`
- `graduation_project_backend/Data/Configurations/MediaFileConfiguration.cs`
- `graduation_project_backend/Models/Media/LibraryItem.cs`
- `graduation_project_backend/Data/Configurations/LibraryItemConfiguration.cs`
- `graduation_project_backend/Models/Media/UserLibraryItem.cs`
- `graduation_project_backend/Models/Media/SessionLibraryItem.cs`
- `graduation_project_backend/Data/Configurations/UserLibraryItemConfiguration.cs`
- `graduation_project_backend/Data/Configurations/SessionLibraryItemConfiguration.cs`
- `graduation_project_backend/Data/ApplicationDbContext.cs`

### Frontend

- `graduation_project_frontend/graduation_project1/src/hooks/useMyLibrary.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useStudySession.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useSessionTimer.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useSessionStats.js`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Library/MyLibraryTab.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Session/Session.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/History/History.jsx`
- `graduation_project_frontend/graduation_project1/src/data/sessionSounds.js`
- `graduation_project_frontend/graduation_project1/src/data/sessionScenes.js`
- `PHASE-7-BATCH-5-STUDY-LIBRARY-MEDIA-ANALYSIS.md`
- `graduation_project_backend/PHASE-7-STUDY-SYSTEM-ANALYSIS.md`
- `graduation_project_backend/STUDY-SESSIONS-BATCH-1-REVIEW.md`

## 3. الوضع الحالي في Backend

## 3.1 StudySession

الكيان الحالي يحتوي على:

- `Id`.
- `UserId`.
- `Status`.
- `StartedAtUtc`.
- `EndedAtUtc`.
- `LastHeartbeatAtUtc`.
- `TimeZoneId`.
- `Goal`.
- `TaskId`.
- `SceneId`.
- `RepeatPlan`.
- `PlanSegmentsJson`.
- `CreatedAtUtc`.
- `UpdatedAtUtc`.
- `Segments`.

`SceneId` هو حقل نصي اختياري بطول 100 في Configuration. لا توجد علاقة FK إلى `LibraryItem` أو `MediaFile`، ولا يوجد Snapshot لاسم المشهد أو نوعه أو مصدره أو StorageKey.

## 3.2 StudySessionSegment

يحتوي المقطع على:

- `Id`.
- `StudySessionId`.
- `Sequence`.
- `Kind`.
- `PlannedMinutes`.
- `StartedAtUtc`.
- `EndedAtUtc`.
- `ActualSeconds`.
- `CompletionState`.
- `SoundIdsJson`.
- `CreatedAtUtc`.

`SoundIdsJson` هو JSON اختياري، ويُتحقق حاليًا من كونه JSON صالحًا فقط عبر `ISJSON`. لا يتحقق Backend الحالي من:

- أن IDs موجودة في `LibraryItem`.
- أن IDs تخص Sound وليس Scene.
- أن الصوت كان في مكتبة المستخدم.
- أن StorageKey أو metadata بقيت موجودة.
- أن الأصوات الموجودة في JSON هي التي شُغلت فعليًا بالفعل.

## 3.3 PlanSegmentsJson

`PlanSegmentsJson` موجود في `StudySession` كـSnapshot للخطة الكاملة، بما فيها المقاطع المستقبلية والأصوات المرتبطة بها حسب التعليق الموجود في الكيان.

هذا يجعله مناسبًا لحفظ ما كان مخططًا عند بدء الجلسة، لكنه لا يثبت وحده:

- ما الذي بدأ تشغيله فعليًا.
- ما الذي استمر حتى نهاية المقطع.
- اسم الوسيط وقت الجلسة.
- نوعه ومصدره.
- نسخة MediaFile التي كانت متاحة وقتها.

هناك احتمال تكرار بين أصوات `PlanSegmentsJson` و`StudySessionSegment.SoundIdsJson`. يجب اعتماد مصدر حقيقة واضح في مرحلة التنفيذ.

## 4. الوضع الحالي في Media وLibrary

## 4.1 MediaFile

`MediaFile` يحفظ metadata للملف الخارجي فقط:

- `Id`.
- `StorageKey`.
- `OriginalFileName`.
- `ContentType`.
- `SizeBytes`.
- `DurationSeconds`.
- `CreatedAtUtc`.
- `DeletedAtUtc`.

لا يحتوي الملف على binary أو physical path أو URL دائم.

`StorageKey` يمكن استخدامه مع `IMediaStorage`، لكن الاحتفاظ بـ`MediaFileId` وحده لا يضمن بقاء الملف الفيزيائي إذا حُذف السجل أو نُظف الملف خارجيًا.

## 4.2 LibraryItem

`LibraryItem` يحفظ metadata العرض والملكية والمراجعة:

- `Id`.
- `MediaFileId` اختياري.
- `OwnerUserId` اختياري.
- `MediaType`.
- `Source`.
- `ReviewStatus`.
- `NameAr` و`NameEn`.
- الوصفان.
- `ReviewReason`.
- `CreatedAtUtc`.
- `ReviewedAtUtc`.

العلاقة مع MediaFile اختيارية؛ هذا مناسب للعناصر المدمجة أو المولدة محليًا التي لا تحتاج ملفًا.

## 4.3 UserLibraryItem وSessionLibraryItem

- `UserLibraryItem` يربط `(UserId, LibraryItemId)` مع `AddedAtUtc`.
- `SessionLibraryItem` يربط `(StudySessionId, LibraryItemId)` مع `AddedAtUtc`.
- المفاتيح المركبة تمنع التكرار.
- إزالة `SessionLibraryItem` لا تحذف `UserLibraryItem`.
- إزالة `UserLibraryItem` لا تحذف `LibraryItem` أو `MediaFile`.
- قاعدة أن مالك الجلسة يملك العنصر في مكتبته بقيت مسؤولية Service، وليست FK مباشرة.

هذه الجداول تمثل الاختيار الحالي، لا التاريخ الكامل لاستخدام الوسائط.

## 5. السلوك الفعلي في Frontend

## 5.1 My Library وMy Session

المفتاح المحلي هو:

```text
areatk-my-library
```

والبيانات تشبه:

```javascript
{
  sounds: ["sound-id"],
  scenes: ["scene-id"],
  session: {
	sounds: ["sound-id"],
	scenes: ["scene-id"]
  }
}
```

السلوك المثبت في `useMyLibrary.js`:

- إضافة عنصر إلى My Library تضيف ID فقط.
- إزالة عنصر من My Library تزيله أيضًا من My Session.
- إضافة عنصر إلى My Session تضيفه تلقائيًا إلى My Library إذا لم يكن موجودًا.
- إزالة عنصر من My Session لا تزيله من My Library.
- `moveAllToSession` ينسخ IDs المكتبة إلى قوائم الجلسة.
- لا يوجد Snapshot تاريخي للاسم أو النوع أو الملف.

## 5.2 تشغيل الأصوات والمشهد

- `useStudySession` يستخدم `sceneId` داخل preferences محلية.
- `useSessionTimer` يحفظ الخطة محليًا، وكل segment يحتوي `sounds` كقائمة IDs.
- `onSegmentStart` يرسل IDs إلى `useSoundMixer.setActive`.
- الأصوات المولدة تستخدم `recipe` ولا تحتاج MediaFile.
- الأصوات الملفية تستخدم `src`/Object URL أو مصدرًا محليًا مؤقتًا.
- المشاهد المدمجة قد تكون CSS أو مسارًا ثابتًا مثل `/videos/study.mp4`.

## 5.3 History والإحصائيات

الفحص الفعلي يوضح أن صفحة:

```text
src/pages/Study/History/History.jsx
```

ليست تاريخ جلسات الدراسة. هي صفحة سجل اجتماعي تحتوي:

- المنشورات المحفوظة.
- المنشورات المعجب بها.
- التعليقات.
- البثوث المسجلة المعجب بها.

أما إحصائيات الدراسة في `useSessionStats.js` فتحفظ في localStorage:

```javascript
{
  "YYYY-MM-DD": {
	minutes,
	rounds
  }
}
```

ولا تحفظ:

- SessionId.
- اسم الصوت.
- اسم المشهد.
- LibraryItemId.
- MediaFileId.
- StorageKey.
- تفاصيل المقاطع.

إذًا لا يوجد Frontend حاليًا يعرض تاريخًا دائمًا لاستخدام الوسائط في جلسة سابقة. الحاجة التاريخية محل التحليل ناتجة من Backend المستقبلي وسجل الجلسات، وليست وظيفة مكتملة في Frontend الحالي.

## 6. البيانات المطلوب حفظها تاريخيًا

## 6.1 الحد الأدنى لكل صوت أو مشهد مستخدم

لكل وسيط ظهر أو استُخدم في جلسة يجب تحديد وحفظ:

- `StudySessionId`.
- `StudySessionSegmentId` إن كان الاستخدام داخل مقطع.
- `LibraryItemId` إن كان العنصر معروفًا في مكتبة Backend.
- `MediaFileId` إن كان يعتمد على ملف خارجي.
- نوع الاستخدام: `Sound` أو `Scene`.
- مصدر العنصر: `Official` أو `User` أو مصدر مدمج/مولد إذا اعتمد المنتج هذا التمييز.
- اسم العرض وقت الاستخدام: عربي/إنجليزي عند الحاجة.
- الوصف وقت الاستخدام فقط إذا كان التاريخ يحتاجه، وإلا لا يلزم حفظه.
- `StorageKey` وقت الاستخدام إذا كان الملف الخارجي مطلوبًا للعرض التاريخي.
- `ContentType` و`SizeBytes` عند الحاجة لتفسير الملف، ويفضل أخذها من snapshot الملف لا تكرارها في كل موضع دون سبب.
- وقت الإضافة إلى السجل أو وقت بدء الاستخدام.
- هل كان مخططًا فقط أم بدأ/شُغل فعليًا.
- نسخة أو معرف immutable للملف إذا كان الملف قابلًا للاستبدال.

## 6.2 ما لا يلزم حفظه عادة

- physical path.
- Object URL.
- رابط تنزيل دائم.
- بيانات اعتماد التخزين.
- binary content داخل SQL Server.
- كل metadata الحالية إذا كان المنتج لا يعرض تفاصيل الوسائط في السجل.

## 7. هل يكفي LibraryItemId؟

لا يكفي `LibraryItemId` وحده لحفظ تاريخ قابل للعرض بثبات.

الأسباب:

1. قد يُحذف `LibraryItem`.
2. قد يتغير الاسم أو الوصف.
3. قد تتغير حالة المراجعة.
4. قد يتغير ارتباطه بـ`MediaFile`.
5. قد يُحذف `MediaFile` أو يُنظف StorageKey.
6. العنصر المدمج قد لا يكون له `LibraryItem` أصلًا.
7. ID الصوت في Frontend قد يكون recipe ID مثل `rain` وليس LibraryItemId.
8. `SceneId` قد يكون CSS scene أو path ثابتًا وليس ملفًا في MediaFile.

### التوصية

يُحفظ `LibraryItemId` كمرجع تحليلي إن وجد، لكن يجب حفظ Snapshot محدود للعرض والتفسير:

- النوع.
- المصدر.
- الاسم وقت الاستخدام.
- مرجع الملف الخارجي وقت الاستخدام عند وجوده.
- discriminator للعناصر المدمجة عند اعتماد شكل نهائي لها.

الـSnapshot لا يعني نسخ binary أو كل كيان المكتبة؛ هو نسخة تاريخية صغيرة من البيانات اللازمة للتفسير.

## 8. كيف نحافظ على مرجع الملف الخارجي؟

ينبغي الفصل بين ثلاث قيم:

### LibraryItemId

مرجع عنصر المكتبة وقت الاستخدام. يفيد في الربط والتحليل إذا بقي العنصر موجودًا.

### MediaFileId

مرجع metadata للملف الخارجي. يفيد إذا بقي سجل `MediaFile` ولم يتغير ارتباطه.

### StorageKey snapshot/version

مفتاح التخزين الذي كان يشير إلى الملف وقت الاستخدام. يجب حفظه في Snapshot تاريخي إذا كان من المطلوب إعادة عرض الملف أو إثبات أي ملف استُخدم.

لا ينبغي الاعتماد على `MediaFileId` وحده إذا كانت سياسة الحذف والتنظيف قد تزيل سجل metadata أو تغير الربط. كما لا ينبغي الاعتماد على `LibraryItemId` وحده.

عند وجود ملف تاريخي مطلوب للعرض:

- يبقى `StorageKey` التاريخي محفوظًا في سجل snapshot.
- يمنع cleanup حذف الملف طالما توجد إشارة تاريخية فعالة حسب سياسة الاحتفاظ.
- يمكن استخدام immutable storage key أو versioned object.
- إذا لم يكن عرض الملف التاريخي مطلوبًا، يمكن حفظ metadata ومرجع غير قابل للتنزيل فقط، مع إبقاء سجل الاستخدام مفهومًا.

## 9. أثر حذف LibraryItem أو MediaFile

### حذف LibraryItem من مكتبة المستخدم

هذا حذف membership فقط:

- يجب ألا يحذف `LibraryItem`.
- يجب ألا يحذف `MediaFile`.
- لا يجب أن تتأثر جلسات مكتملة سابقًا.
- `SessionLibraryItem` الخاص بجلسة جارية/مستقبلية يعالج عبر Service حسب السياسة.

### حذف LibraryItem نفسه

الحذف الفعلي سيكسر المرجع إذا كان التاريخ يعتمد على LibraryItemId وحده.

التوصية:

- Soft delete أو archival لـ`LibraryItem`.
- منع الحذف الفعلي إذا توجد مراجع تاريخية تحتاجه.
- الإبقاء على Snapshot حتى لو أصبح العنصر غير متاح في المكتبة.

### حذف MediaFile metadata

حذف سجل `MediaFile` قد يترك `LibraryItem.MediaFileId` أو المرجع التاريخي بلا تفسير.

التوصية:

- عدم حذف سجل MediaFile مباشرة عند وجود LibraryItem أو historical snapshot.
- استخدام `DeletedAtUtc` أو lifecycle state.
- إزالة الملف الفيزيائي فقط بعد تحقق شامل من انعدام المراجع.

### حذف الملف الفيزيائي

حذف object/file من Local Storage أو Cloud Storage قد يجعل السجل التاريخي غير قابل لإعادة التشغيل، لكنه لا يجب أن يمحو metadata التاريخية.

ينبغي تحديد هل المنتج يريد:

- التاريخ الوصفي فقط.
- أم إعادة تشغيل الوسيط التاريخي أيضًا.

القرار يغير سياسة الاحتفاظ جذريًا.

## 10. هل نحفظ المختار أم المستخدم فعليًا؟

يجب التمييز بين مستويين:

### العناصر المختارة للخطة

هذه تحفظ في Snapshot الخطة، وتمثل ما كان مخططًا أو محددًا للمقطع.

لا تعني بالضرورة أن الصوت بدأ أو أن المشهد ظهر فعلًا.

### العناصر المستخدمة فعليًا

هذه تحتاج سجلًا مرتبطًا بالتنفيذ الفعلي للمقطع أو الجلسة، خصوصًا إذا كان التاريخ سيجيب عن سؤال: ما الذي شُغل فعلًا؟

### التوصية

- حفظ عناصر الخطة ضمن snapshot عند بدء الجلسة.
- حفظ عناصر الاستخدام الفعلي على مستوى المقطع عند بدء المقطع/تطبيق الصوت، إذا كان المنتج يحتاج تاريخًا دقيقًا.
- عدم اعتبار كل عنصر في My Session مستخدمًا فعليًا؛ My Session مجرد قائمة اختيار.
- عدم اعتبار كل صوت في PlanSegmentsJson مستخدمًا إذا لم يبدأ المقطع أو تم تخطيه قبل التشغيل.

## 11. التعامل مع العناصر المدمجة التي لا تملك MediaFile

أمثلة Frontend الحالية:

- أصوات `SESSION_SOUNDS` التي تستخدم `recipe` مثل `rain` و`waves`.
- أصوات المجتمع التجريبية التي تستخدم recipes.
- مشاهد CSS مثل `espresso` و`aurora` و`stars`.
- مشاهد ذات path ثابت داخل التطبيق مثل `/videos/study.mp4`.

هذه العناصر لا ينبغي إجبارها على `MediaFileId`.

البدائل:

1. حفظ `LibraryItemId` إذا تم تمثيلها مستقبلًا كعناصر BuiltIn.
2. حفظ `BuiltInKey`/`RecipeKey` و`BuiltInType` في Snapshot تاريخي.
3. حفظ `Source = BuiltIn` في نموذج منفصل أو توسعة enum إذا تم اعتماد ذلك.
4. حفظ الاسم والنوع فقط إذا لم تكن إعادة التشغيل التاريخية مطلوبة.

لا يوصى بإضافة Source ثالث أو حقول جديدة في هذه المرحلة دون قرار؛ هذه نقطة اعتماد مفتوحة.

## 12. بدائل التصميم

## البديل الأول: توسيع Snapshot JSON الحالي

### الفكرة

توسيع:

- `StudySession.SceneId` أو `PlanSegmentsJson`.
- `StudySessionSegment.SoundIdsJson`.

ليحتوي JSON على objects بدل IDs فقط، مثل:

```json
{
  "id": "sound-id",
  "libraryItemId": "guid-or-null",
  "mediaFileId": "guid-or-null",
  "type": "Sound",
  "source": "User",
  "nameAr": "اسم وقت الجلسة",
  "nameEn": "Name at session time",
  "storageKey": "sound/immutable-key.mp3",
  "builtInKey": null
}
```

وللمشهد:

```json
{
  "id": "scene-id",
  "libraryItemId": null,
  "mediaFileId": null,
  "type": "Scene",
  "source": "BuiltIn",
  "nameAr": "المشهد وقت الجلسة",
  "builtInKey": "espresso"
}
```

### المزايا

- أقل عدد من الجداول.
- لا يحتاج FK تاريخي يمنع حذف الكيانات الحالية.
- مناسب إذا كان التاريخ يعرض سجلًا وصفيًا بسيطًا.
- ينسجم مع وجود `PlanSegmentsJson` و`SoundIdsJson` حاليًا.
- أقل تكلفة تنفيذية في البداية.

### العيوب

- صعوبة الاستعلام عن كل الجلسات التي استخدمت ملفًا معينًا.
- لا توجد FK أو فهارس مباشرة لـMediaFile أو LibraryItem داخل JSON.
- صعوبة منع حذف ملف مستخدم تاريخيًا اعتمادًا على JSON دون خدمة تفحصه.
- احتمال اختلاف بنية JSON بين الإصدارات.
- تكرار بيانات إذا كان نفس الصوت في عدة مقاطع.
- حجم JSON وحدوده الحالية قد تصبح مشكلة.
- يحتاج version/schema داخل JSON وترحيلًا منطقيًا بين الإصدارات.

## البديل الثاني: كيان StudySessionMediaSnapshot مستقل

### الفكرة

إضافة كيان مستقل، مثل:

```text
StudySessionMediaSnapshot
```

يرتبط بـ:

- `StudySessionId`.
- `StudySessionSegmentId` اختياري.
- `LibraryItemId` اختياري.
- `MediaFileId` اختياري.
- نوع الوسيط.
- المصدر.
- الاسم العربي والإنجليزي وقت الاستخدام.
- `StorageKey` snapshot عند الحاجة.
- مفتاح BuiltIn/Recipe عند العناصر المدمجة.
- `UsageKind`: Planned أو Started/Used.
- `CapturedAtUtc` أو `StartedAtUtc`.

### المزايا

- سجل تاريخي واضح وقابل للاستعلام.
- فهارس وقيود FK ممكنة.
- يمكن إنشاء مراجع متعددة للمقطع أو الجلسة.
- أسهل لتطبيق سياسة حماية الملف من التنظيف الفيزيائي.
- يمكن التمييز بين Planned وUsed.
- لا يعتمد على بقاء LibraryItem فعالًا.
- يسمح بالاحتفاظ Snapshot دون binary داخل SQL Server.

### العيوب

- جدول جديد وعلاقات وفهارس إضافية.
- يحتاج قرارًا واضحًا هل يسجل المخطط أم الاستخدام الفعلي أو كليهما.
- يحتاج Service لإنشاء snapshot في التوقيت الصحيح.
- يحتاج إدارة version/schema للبيانات المنسوخة.
- قد يكرر الاسم والمفتاح في صفوف متعددة إذا استخدم الصوت في عدة جلسات أو مقاطع.

## البديل الثالث: نموذج هجين

### الفكرة

- الاحتفاظ بـSnapshot الخطة في `PlanSegmentsJson` للتخطيط الكامل.
- إضافة كيان تاريخي مستقل فقط للعناصر التي بدأت/استخدمت فعليًا.
- إبقاء `SoundIdsJson` إما كقائمة تشغيل مختصرة أو إلغاؤه كمصدر حقيقة بعد قرار واضح.
- حفظ Snapshot للمشهد على مستوى الجلسة أو في الكيان التاريخي.

### المزايا

- يحافظ على الخطة الكاملة دون تحويل كل تفاصيلها إلى جداول.
- يسجل الاستخدام الفعلي بشكل قابل للاستعلام.
- يقلل عدد الصفوف مقارنة بتسجيل كل اختيار مخطط ككيان مستقل.
- يميز بين intended وactual.

### العيوب

- وجود مصدرين أو أكثر يحتاج توثيق مصدر الحقيقة.
- أكثر تعقيدًا في Services.
- قد يحدث اختلاف بين JSON والسجل الفعلي إذا لم تكن العملية Transactional.
- يحتاج قرارًا واضحًا لتجنب تكرار `SoundIdsJson`.

## 13. مقارنة البدائل

| المعيار | Snapshot JSON | كيان مستقل | هجين |
|---|---:|---:|---:|
| عدد الجداول | الأقل | الأعلى | متوسط |
| سهولة التنفيذ | الأعلى | متوسطة | متوسطة/منخفضة |
| الاستعلام التاريخي | ضعيف | قوي | قوي للاستخدام الفعلي |
| حماية الملفات من cleanup | تحتاج فحص JSON | قوية عبر مراجع/سياسة | قوية للاستخدام المسجل |
| دعم BuiltIn | جيد | جيد | جيد |
| منع فقدان اسم/نوع قديم | جيد إذا اكتمل snapshot | قوي | قوي |
| التمييز بين المخطط والمستخدم فعليًا | ممكن داخل JSON | واضح | واضح |
| قابلية التقارير والتحليلات | محدودة | عالية | عالية |
| خطر تضارب مصادر الحقيقة | متوسط | منخفض | مرتفع نسبيًا |
| ملاءمة التوسع | محدودة | عالية | عالية مع انضباط |

## 14. التوصية النهائية

أوصي بالبديل الثالث: **النموذج الهجين مع كيان تاريخي مستقل للاستخدام الفعلي**، لكن على مراحل وبقرار صريح لمصدر الحقيقة.

### السبب

1. `PlanSegmentsJson` موجود أصلًا ومناسب لحفظ الخطة التي التقطت عند بدء الجلسة.
2. التاريخ يحتاج التمييز بين ما كان مخططًا وما شُغل فعليًا.
3. كيان snapshot مستقل يوفر مراجع وفهارس وحماية أفضل للملفات من cleanup.
4. العناصر المدمجة لا تحتاج MediaFile، ويمكن تمثيلها بمفتاح BuiltIn/Recipe في snapshot.
5. حذف membership من مكتبة المستخدم لا يغير التاريخ.
6. يمكن حذف LibraryItem أو جعله غير متاح مع بقاء snapshot مفهومًا.
7. يمكن منع حذف MediaFile الفيزيائي طالما توجد snapshot تشير إلى StorageKey وفق سياسة الاحتفاظ.
8. لا يفرض تحويل كل الخطة إلى جداول منذ البداية.

### التحفظ

لا أوصي بتنفيذ الكيان أو توسيع النماذج ضمن هذه الدفعة. التوصية تحتاج اعتمادًا قبل التنفيذ، خصوصًا:

- هل التاريخ يعرض metadata فقط أم يعيد تشغيل الملف؟
- هل نحتاج تسجيل Planned وUsed معًا؟
- هل `SoundIdsJson` يبقى مصدرًا أم يستبدل بسجل snapshot؟
- كيف نمثل BuiltIn بشكل دائم؟

## 15. الحقول المقترحة للكيان التاريخي

هذه قائمة تصميمية فقط وليست تنفيذًا:

```text
Id: Guid
StudySessionId: Guid
StudySessionSegmentId: Guid?
LibraryItemId: Guid?
MediaFileId: Guid?
MediaType: Sound/Scene
Source: Official/User/BuiltIn حسب الاعتماد
UsageKind: Planned/Started/Used أو enum أبسط
NameArSnapshot: string?
NameEnSnapshot: string?
DescriptionArSnapshot: string? عند الحاجة
DescriptionEnSnapshot: string? عند الحاجة
StorageKeySnapshot: string? عند الحاجة
BuiltInKey: string? عند الحاجة
ContentTypeSnapshot: string? عند الحاجة
CapturedAtUtc: DateTime
StartedAtUtc: DateTime?
EndedAtUtc: DateTime?
```

### العلاقات المقترحة

- FK إلى `StudySession` مع Cascade إلى snapshots عند حذف سجل الجلسة، إذا كانت سياسة الحذف تسمح بحذف الجلسة نفسها.
- FK اختياري إلى `StudySessionSegment` مع Cascade عند حذف المقطع التابع للجلسة.
- FK اختياري إلى `LibraryItem` مع Restrict أو `NoAction` إذا كان وجود العنصر التاريخي مطلوبًا.
- FK اختياري إلى `MediaFile` مع Restrict أو عدم الاعتماد عليه وحده.
- `StorageKeySnapshot` يبقى قيمة تاريخية مستقلة عند الحاجة حتى لو اختفى MediaFile metadata.

### الفهارس المقترحة

- `(StudySessionId, StudySessionSegmentId)`.
- `(MediaFileId)` إذا كانت سياسة cleanup تحتاج استعلام المراجع.
- `(LibraryItemId)` للتحليل والتدقيق.
- `(StudySessionId, UsageKind)`.
- `(StorageKeySnapshot)` فقط إذا احتاج cleanup استعلامًا مباشرًا، مع دراسة uniqueness وعدم فرضه.

## 16. قواعد الحذف المنطقي والتنظيف الفيزيائي

## 16.1 UserLibraryItem

- حذفه يحذف membership فقط.
- لا يحذف LibraryItem.
- لا يحذف MediaFile.
- لا يحذف historical snapshots.

## 16.2 SessionLibraryItem

- حذفه يحذف الاختيار الحالي فقط.
- لا يحذف UserLibraryItem.
- لا يحذف LibraryItem أو MediaFile.
- لا يمس snapshots التاريخية.

## 16.3 LibraryItem

- يفضل Soft Delete/archival عند وجود مراجع تاريخية.
- يمنع الاستخدام الجديد بعد الحذف المنطقي.
- يبقى Snapshot التاريخي مستقلًا عن ظهوره الحالي في المكتبة.
- لا يُحذف فعليًا قبل فحص جميع المراجع الحالية والتاريخية.

## 16.4 MediaFile

- `DeletedAtUtc` لا يعني حذف binary مباشرة.
- يمنع حذف metadata إذا كانت هناك LibraryItem أو snapshot تحتاجها، أو يحفظ snapshot كافيًا قبل الحذف.
- لا يستدعي حذف الملف الفيزيائي تلقائيًا من EF Core.
- لا ينفذ cleanup إلا Job/Service مخصص بعد فحص المراجع.

## 16.5 Physical cleanup

يجب أن يمر التنظيف الفيزيائي بالمراحل التالية:

1. تحديد MediaFile أو StorageKey المرشح.
2. التأكد من عدم وجود LibraryItem فعال أو مؤرشف يحتاجه.
3. التأكد من عدم وجود historical snapshot تشير إليه أو إلى StorageKey الخاص به.
4. تطبيق retention period معتمدة، إن وجدت.
5. وضع الملف في حالة مرشح للحذف أو soft-deleted.
6. حذف binary من Local Storage أو Cloud Storage فقط بعد تحقق نهائي.
7. الاحتفاظ بسجل التدقيق إن كان مطلوبًا.

لا يمكن الاعتماد على FK وحده لحماية StorageKey الفيزيائي إذا كان snapshot يحتفظ بنسخة نصية منه؛ يجب أن تملك Service/cleanup job استعلامًا واضحًا عن المراجع.

## 17. أثر التصميم على الجداول والعلاقات والفهارس

### البديل JSON

- لا يضيف جدولًا.
- يبقي التعديلات في `StudySession` و`StudySessionSegment`.
- لا توجد FK مباشرة إلى MediaFile التاريخي.
- cleanup يحتاج تحليل JSON أو جدول references إضافي.

### البديل المستقل

قد يضيف جدولًا واحدًا:

```text
StudySessionMediaSnapshots
```

مع عدة FKs وفهارس، لكنه يعطي:

- استعلامات مباشرة.
- مراجع واضحة.
- قدرة أفضل على منع cleanup.
- سجلًا مستقلًا عن حالة المكتبة الحالية.

### البديل الهجين

- يبقي `PlanSegmentsJson`.
- يضيف جدول snapshot للاستخدام الفعلي.
- يزيد الحاجة إلى توثيق مصدر الحقيقة والمعاملات.
- يحقق أفضل توازن إذا كانت التقارير تحتاج actual usage لا كل الاختيارات.

## 18. نقاط تحتاج موافقة قبل التنفيذ

1. هل المطلوب عرض أسماء وأنواع الوسائط فقط، أم إعادة تشغيل الملفات القديمة؟
2. هل نحتفظ بالعناصر المخططة فقط، أم التي بدأت/شُغلت فعليًا، أم الاثنين؟
3. هل نعتمد البديل الهجين أم كيانًا مستقلًا كاملًا؟
4. هل يبقى `SoundIdsJson` بعد إضافة snapshot مستقل؟ وما مصدر الحقيقة؟
5. هل `PlanSegmentsJson` هو Snapshot نهائي immutable بعد بدء الجلسة؟
6. كيف نمثل BuiltIn/recipe/CSS رسميًا: `Source` جديد، أم `BuiltInKey` في snapshot فقط؟
7. هل يجب أن تبقى الملفات التاريخية قابلة للتشغيل بعد حذف LibraryItem؟
8. ما مدة الاحتفاظ بالملف الفيزيائي بعد الحذف المنطقي؟
9. هل يسمح بحذف جلسة مكتملة، أم التاريخ دائم؟
10. هل نحتاج الاحتفاظ بـContentType وSize وDuration في snapshot أم يكفي StorageKey؟
11. هل نحتاج version/checksum للملف الخارجي؟
12. هل يجب أن ترتبط snapshots بالمقطع الذي بدأ فعليًا أم بالجسلة فقط؟
13. هل نحتاج فصل مشهد الجلسة عن أصوات المقاطع في جدولين أم discriminator واحد؟
14. هل نحتاج API تاريخية تعرض هذه التفاصيل في Frontend لاحقًا؟

## 19. نتيجة التحليل

الوضع الحالي يحفظ IDs واختيارات محلية أكثر مما يحفظ تاريخ وسائط دائمًا. `StudySession.SceneId` و`SoundIdsJson` و`PlanSegmentsJson` لا تكفي وحدها لضمان عرض تاريخي ثابت إذا تغيرت عناصر المكتبة أو الملفات.

توصيتي هي اعتماد Snapshot تاريخي مستقل للاستخدام الفعلي، مع إبقاء Snapshot الخطة في `PlanSegmentsJson` مؤقتًا إلى أن يعتمد مصدر الحقيقة. يجب حفظ `LibraryItemId` و`MediaFileId` عند وجودهما كروابط تحليلية، مع Snapshot محدود للاسم والنوع والمصدر و`StorageKey` عند الحاجة. العناصر المدمجة تمثل بمفتاح BuiltIn/Recipe ولا تجبر على MediaFile.

هذه الدفعة تحليل فقط. لم يتم تعديل أي ملف كود أو إنشاء أي كيان أو Configuration.
