# المرحلة السابعة — تحليل نظام الدراسة وجلسات التركيز

## نطاق التقرير

هذا التقرير مبني على فحص Frontend الفعلي فقط. لم يتم إنشاء أو تعديل أي Model أو Configuration، ولم يتم تعديل `ApplicationDbContext` أو أي ملف Frontend.

لم تُنفذ:

- Migrations
- Database Update
- Commit أو Push

## 1. ملفات Frontend التي تمت مراجعتها

### Hooks

- `graduation_project_frontend/graduation_project1/src/hooks/useStudySession.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useSessionTimer.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useSessionStats.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useStreams.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useMyLibrary.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useMySounds.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useMyScenes.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useOfficialLibrary.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useSoundMixer.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useUploadRequests.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useSharedStorage.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useMediaUrl.js`

### Layouts وصفحات جلسات الدراسة

- `graduation_project_frontend/graduation_project1/src/layouts/StudyLayout/StudyLayout.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Session/Session.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Session/SessionScene/SessionScene.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Session/SessionPlanner/SessionPlanner.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Session/SoundMixer/SoundMixer.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/History/History.jsx`

### صفحات ومكونات الغرف والبث

- `graduation_project_frontend/graduation_project1/src/pages/Study/Streams/Streams.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Streams/StreamRoom/StreamRoom.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Streams/StreamRoom/RoomChat.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Streams/StreamReplay/StreamReplay.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Streams/StreamCard/StreamCard.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Streams/GoLiveDialog/GoLiveDialog.jsx`

### المكتبة ومكوناتها

- `graduation_project_frontend/graduation_project1/src/pages/Study/Library/Library.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Library/MyLibraryTab.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Library/MyScenes.jsx`

### بيانات وأدوات مرتبطة

- `graduation_project_frontend/graduation_project1/src/data/studyRooms.js`
- `graduation_project_frontend/graduation_project1/src/data/sessionScenes.js`
- `graduation_project_frontend/graduation_project1/src/data/sessionSounds.js`
- `graduation_project_frontend/graduation_project1/src/utils/streams.js`
- `graduation_project_frontend/graduation_project1/src/utils/mediaStore.js`
- `graduation_project_frontend/graduation_project1/src/utils/ambientSound.js`
- `graduation_project_frontend/graduation_project1/src/utils/sounds.js`
- `graduation_project_frontend/graduation_project1/src/utils/thumbnail.js`

---

# 2. جلسات الدراسة

## 2.1 دورة الحياة الفعلية

لا يوجد حاليًا كيان Backend أو API لسجل جلسة دراسة. الجلسة الحالية حالة محلية موزعة بين `useStudySession` و`useSessionTimer` و`useSessionStats` و`useSoundMixer`، وتبقى حية عند التنقل داخل قسم الدراسة لأن `StudyLayout` ينشئها على مستوى التخطيط.

### البدء

- الحالة الابتدائية للمؤقت: `idle`.
- `start()` ينقل الحالة إلى `running`.
- عند البدء تُحسب نهاية المرحلة من `Date.now()` والمدة المحددة.
- تُطبق أصوات المرحلة الحالية إن كانت محددة.
- إذا كانت الحالة `finished`، يبدأ المؤقت من المرحلة الأولى.

### الإيقاف المؤقت والاستئناف

- `pause()` يجعل الحالة `paused` ويوقف interval العد.
- لا يُحتسب زمن التوقف المؤقت ضمن وقت المرحلة، لأن `secondsLeft` يحتفظ بالباقي.
- `start()` من `paused` يعيد ضبط وقت النهاية باستخدام `secondsLeft` الحالي.
- لا يوجد حفظ دائم للحالة `paused` أو `running`.

### إكمال المرحلة

عند وصول الباقي إلى صفر:

1. تُشغّل نغمة التنبيه.
2. إذا كانت المرحلة `study`، تُسجل الدقائق.
3. تُستدعى `onStudyEnd`.
4. تنتقل الخطة إلى المرحلة التالية.
5. عند نهاية الخطة غير المتكررة تصبح الحالة `finished`.

### التخطي وإعادة الضبط

- `skip()` ينهي المرحلة فورًا ويحسب الزمن المنقضي فقط.
- وقت الدراسة عند التخطي هو `Math.floor(elapsedSeconds / 60)`.
- إذا كان الوقت أقل من دقيقة فلا تُضاف جولة.
- `reset()` يعيد المرحلة الأولى والحالة `idle` ويمسح `sessionMinutes` و`lastRound` من الحالة الحالية.
- إعادة الضبط لا تنشئ أو تغلق سجلًا دائمًا.

## 2.2 أنواع المراحل والخطة

الأنواع الموجودة فعليًا:

- `study`: تركيز.
- `break`: استراحة.

الخطة الافتراضية:

- دراسة 25 دقيقة.
- استراحة 5 دقائق.
- `repeat: true`.

الجداول الجاهزة:

- 25 / 5.
- 50 / 10.
- 90 / 15.

قيود الواجهة:

- مدة المرحلة من 5 إلى 180 دقيقة.
- عدد المراحل لا يتجاوز 8 في محرر الخطة.
- لا يمكن حذف آخر مرحلة `study`.
- يمكن تبديل النوع وتعديل المدة أثناء تشغيل المؤقت.
- لكل مرحلة قائمة معرفات أصوات.

هذه القيود يجب تكرارها في Backend عند استقبال بيانات غير موثوقة من العميل.

## 2.3 الحقول الفعلية المحفوظة

### `areatk-session`

يحفظ تفضيلات الجلسة:

- `sceneId`: معرف الخلفية الحالية.
- `goal`: هدف الجلسة، وواجهة الإدخال تحده إلى 80 حرفًا.
- `taskId`: معرف مهمة من نظام الخطة أو `null`.

### `areatk-session-plan`

يحفظ خطة المؤقت:

- `repeat`.
- `segments`.
- كل Segment يحتوي:
  - `id`.
  - `kind` بقيمة `study` أو `break`.
  - `minutes`.
  - `sounds`: مصفوفة معرفات الأصوات.

### حالة تشغيل غير محفوظة دائمًا

- `status`: `idle`, `running`, `paused`, `finished`.
- `index`.
- `secondsLeft`.
- `sessionMinutes`.
- `lastRound` ويحتوي `minutes` و`at`.

لا يوجد حاليًا حفظ دائم للحقول التالية:

- معرف جلسة.
- `StartedAt` أو `EndedAt`.
- مدة التوقف المؤقت.
- المقاطع المنفذة فعليًا.
- سبب الإنهاء أو التخطي.
- آخر اتصال أو heartbeat.

## 2.4 وقت الدراسة الفعلي والانقطاع

وقت الدراسة الفعلي لا يُحسب من مدة الخطة الإجمالية:

- المرحلة المكتملة تسجل كامل دقائقها.
- المرحلة المتخطاة تسجل الدقائق المنقضية فقط، مقربة إلى الأسفل.
- الاستراحات لا تدخل في الإحصائيات.
- لا تُسجل الجولة إلا عند وصول الحدث إلى `onStudyEnd` داخل نفس تشغيل الصفحة.

عند إعادة تحميل الصفحة أو إغلاقها أو انقطاع الاتصال:

- تبقى التفضيلات والخطة فقط.
- لا توجد آلية استئناف لجلسة `running` أو `paused`.
- لا تُغلق الجلسة على الخادم لأن الخادم غير موجود لهذا الجزء.
- لا يظهر سجل للجلسة غير المكتملة.

في Backend يجب استخدام حالة واضحة مثل `Running`, `Paused`, `Completed`, `Abandoned`، مع `LastHeartbeatAtUtc` أو سياسة timeout إذا كان الاستئناف أو اكتشاف الانقطاع مطلوبًا.

---

# 3. الإحصائيات والمنطقة الزمنية

## 3.1 التخزين والحساب

`useSessionStats` يحفظ في `areatk-session-stats` كائنًا بالشكل:

```json
{
  "YYYY-MM-DD": {
	"minutes": 25,
	"rounds": 1
  }
}
```

- `today`: قيمة اليوم الحالي.
- `week`: آخر 7 أيام، من الأقدم إلى الأحدث، والأيام الفارغة بصفر.
- `streak`: عد الأيام المتتالية ذات دقائق أكبر من صفر، ويبدأ من اليوم أو أمس إذا لم تتم دراسة اليوم.
- `totalMinutes`: مجموع دقائق جميع الأيام الموجودة.
- لا يوجد حساب شهري مستقل في Frontend الحالي، ويمكن اشتقاقه فقط من مفاتيح الأيام.

الإحصائيات الحالية مخزنة محليًا، بينما الأسبوع والسلسلة والإجمالي محسوبة من ذلك التخزين. لا توجد جلسات مصدرية يمكن إعادة بناء الإحصائيات منها.

## 3.2 المنطقة الزمنية

- مفتاح اليوم ينتج من `date.toLocaleDateString("en-CA")`.
- التقسيم اليومي يعتمد على المنطقة الزمنية المحلية للمتصفح.
- `Date.now()` يمثل وقتًا مطلقًا، لكن تحويله إلى يوم يتم محليًا.
- لا توجد منطقة زمنية محفوظة للمستخدم.

التصميم المقترح:

- حفظ كل التواريخ في Backend بصيغة UTC.
- حساب اليوم المحلي عند الاستعلام باستخدام منطقة المستخدم إذا كانت التقارير المحلية مطلوبة.
- لا يُستبدل اليوم المحلي تلقائيًا بيوم UTC، لأن ذلك يسبب اختلافًا حول منتصف الليل.

---

# 4. غرف الدراسة والبث

## 4.1 بيانات الغرفة

الغرفة المحلية تحتوي فعليًا على:

- `id`.
- `title` بحد أقصى 80 حرفًا.
- `host` مع `id`, `name`, `handle`, و`avatar` اختياريًا.
- `startedAt`.
- `timer.focus` و`timer.break` بالدقائق.
- `isRecorded`.
- `thumbnail` قد تكون data URL.
- `video` تجريبي أو `null`.
- `viewers`.
- `participants`.
- `messages`.
- `isMine` للعرض المحلي فقط.

المؤقت المشترك في `getRoomTimer` يُحسب من `startedAt` ومدة التركيز والاستراحة. المرحلة ورقم الجولة والثواني المتبقية ليست حقولًا مستقلة موثوقة، بل قيم محسوبة.

## 4.2 الانضمام والمشاركون

- فتح صفحة غرفة غير مملوكة يستدعي `join`.
- `join` يزيد `viewers` محليًا ويحدد الغرفة النشطة.
- الانتقال إلى غرفة أخرى يغادر الغرفة السابقة محليًا.
- `leave` ينقص المشاهدين ويوقف MediaStream المحلي.
- المضيف ينهي البث عبر `endStream`، وليس `leave`.
- المشاركون هم من لديهم كاميرا أو مايك في النموذج المحلي، بينما `viewers` عداد مشاهدة منفصل.
- قائمة المشاركين وعداد المشاهدين محليان ومحاكاة، ولا يوجد presence حقيقي بين المستخدمين.

## 4.3 الرسائل والتحديثات

- `RoomChat` يسمح بالإرسال أثناء الاستراحة فقط.
- النص لا يكون فارغًا وحده، والحد الأقصى 200 حرف.
- الرسالة المحلية تحتوي `id`, `author`, `text`, `createdAt`, و`isMine`.
- الرسائل التجريبية تصل عبر `receiveMessage` أثناء الاستراحة.
- يحتفظ Frontend بآخر 50 رسالة في الغرفة المحلية.
- لا يوجد SignalR أو WebSocket حاليًا.

## 4.4 البث والتسجيلات والإعجابات

### حقيقي في المتصفح

- `getUserMedia` يطلب الكاميرا أو المايك عند اختيار المستخدم.
- `MediaRecorder` يسجل MediaStream محليًا عند تفعيل التسجيل.
- التسجيل يُجمع في chunks كل ثانية.
- Blob التسجيل يُحفظ في IndexedDB عند إنهاء البث.

### محاكاة أو بيانات محلية

- وصول فيديو المضيف إلى الآخرين غير منفذ.
- `LIVE_ROOMS` و`RECORDED_STREAMS` بيانات mock.
- المشاركون والرسائل والتفاعلات العائمة محاكاة محلية.
- عدد المشاهدين والإعجابات ليسا عدادات خادم.
- التسجيلات المنشورة الرسمية تستخدم بيانات mock أو ملفات `public`.

التسجيل المحلي يتضمن:

- `id`.
- `title`.
- `thumbnail`.
- `host`.
- `endedAt`.
- `duration` بالدقائق.
- `views`.
- `likes`.
- `isMine`.
- `mediaId`.
- `isReady`.

الإعجاب يحفظ معرف التسجيل داخل `areatk-streams.liked`، ولا يوجد قيد خادم يمنع تكراره بين طلبات متعددة.

## 4.5 وظائف مؤجلة

| الوظيفة | وضعها الحالي | التقنية المطلوبة لاحقًا |
|---|---|---|
| حفظ الغرف ومعلوماتها | محلي/mock | API |
| الحضور والمشاهدون | محاكاة | SignalR أو Presence service |
| الرسائل | محلية وتجريبية | SignalR |
| تحديث المشاركين وحالة الأجهزة | محلي | SignalR |
| نقل الفيديو والصوت للآخرين | غير موجود | WebRTC أو SFU |
| التسجيل المشترك والتخزين | IndexedDB محلي | Media storage أو Blob service |
| الإعجاب المشترك | localStorage | API + Unique constraint |
| التفاعلات المشتركة | محاكاة | SignalR إذا أصبحت مشتركة |
| المؤقت المشترك | محسوب محليًا من وقت البداية | API وSignalR للتغييرات |

لا تُعتبر هذه الوظائف منفذة حاليًا في Backend.

---

# 5. المكتبة والأصوات والخلفيات

## 5.1 العلاقة بالجلسة

المكتبة تفصل بين مستويين:

- `sounds` و`scenes`: عناصر موجودة في مكتبتي.
- `session.sounds` و`session.scenes`: عناصر منقولة إلى جلستي.

القواعد الفعلية:

- حذف عنصر من مكتبتي يزيله من جلستي أيضًا.
- نقله إلى جلستي يضيفه إلى مكتبتي إذا لم يكن موجودًا.
- الجلسة تعرض العناصر الموجودة في `session` فقط.
- `sceneId` الحالي يحفظ في تفضيلات الجلسة.
- خطة المؤقت تحفظ معرفات الأصوات لكل مرحلة.
- الصوت الجاري وحجوم الأصوات ليست سجلًا تاريخيًا لكل جلسة.

## 5.2 الأصوات

المصادر الموجودة:

- أصوات منصة مولدة داخل المتصفح من `recipe`.
- أصوات مجتمع تجريبية.
- أصوات رسمية يرفعها الأدمن.
- أصوات المستخدم المقبولة بعد مراجعة الإدارة.

طلب رفع الصوت يحتوي فعليًا على:

- معرف الطلب.
- الاسم.
- اسم الملف.
- الحجم.
- المدة بالثواني.
- الرافع.
- `status`: `pending`, `approved`, `rejected`.
- `reason`.
- `createdAt`.
- `reviewedAt` عند المراجعة.

التحقق الحالي:

- نوع الملف يبدأ بـ `audio/`.
- الحد الأقصى في واجهة المكتبة 15 MB.
- يجب قراءة مدة الصوت بنجاح.
- الاسم مطلوب وحده 40 حرفًا.

## 5.3 الخلفيات

المصادر:

- خلفيات CSS أو فيديو منصة.
- خلفيات رسمية.
- خلفيات يرفعها المستخدمون وتُراجع قبل اعتمادها.

بيانات الخلفية المرفوعة:

- معرف الطلب.
- الاسم.
- `mediaType`: `image` أو `video`.
- اسم الملف والحجم.
- الرافع.
- حالة المراجعة وسبب الرفض.
- تواريخ الإنشاء والمراجعة.

التحقق الحالي:

- النوع صورة أو فيديو.
- الاسم مطلوب وحده 40 حرفًا.
- لا يوجد حد حجم لرفع خلفيات المستخدم في Frontend الحالي.

## 5.4 الملكية والخصوصية

يجب أن تكون خاصة بالمستخدم:

- جلساته وأهدافه ومهامه المرتبطة.
- وقت الدراسة والإحصائيات والسلسلة.
- خطته وتفضيلاته.
- مكتبته وقائمة العناصر داخل جلسته.
- طلبات رفع أصوات وخلفيات وملفاتها قبل النشر.
- تسجيلاته الخاصة وإعجاباته.

يمكن أن تكون عامة حسب سياسة المنتج:

- الغرفة العامة.
- عنوان البث وصورة الغلاف.
- اسم المضيف العام.
- المشاركون الحاليون بموافقتهم.
- رسائل الغرفة.
- التسجيل العام وعدد المشاهدات والإعجابات.

---

# 6. مفاتيح التخزين وبيانات IndexedDB

## 6.1 مفاتيح localStorage

| المفتاح | البيانات |
|---|---|
| `areatk-session` | `sceneId`, `goal`, `taskId` |
| `areatk-session-plan` | `repeat` و`segments` ومراحلها وأصواتها |
| `areatk-session-stats` | دقائق وجولات لكل مفتاح يوم محلي |
| `areatk-streams` | `myRecordings` و`liked` |
| `areatk-my-library` | الأصوات والخلفيات في المكتبة والجلسة |
| `areatk-my-sounds` | طلبات رفع الأصوات وحالاتها وبياناتها الوصفية |
| `areatk-my-scenes` | طلبات رفع الخلفيات وحالاتها وبياناتها الوصفية |
| `areatk-official-library` | قائمة عناصر المكتبة الرسمية وبياناتها الوصفية |

## 6.2 IndexedDB

- اسم قاعدة البيانات: `areatk-media`.
- اسم Object Store: `files`.
- لا توجد جداول أو علاقات؛ المفتاح هو المعرف الذي يمرره التطبيق.
- تخزن الملفات الكبيرة وBlobs، ومنها:
  - ملفات الأصوات.
  - صور وفيديوهات الخلفيات.
  - تسجيلات `MediaRecorder`.
- localStorage يحتوي المعرفات والبيانات الوصفية، وIndexedDB يحتوي الملف نفسه.
- روابط التشغيل `Object URL` مؤقتة ولا تُخزن كروابط دائمة.

## 6.3 Mock data

- `LIVE_ROOMS`.
- `RECORDED_STREAMS`.
- `DEMO_JOINERS`.
- `DEMO_MESSAGES`.
- `REACTIONS`.
- `SESSION_SOUNDS`.
- `SESSION_SCENES`.

---

# 7. تصميم Backend النهائي المقترح

## 7.1 `StudySession`

### الحاجة

مطلوب عند نقل جلسات الدراسة من الحالة المحلية إلى Backend.

### الحقول

- `Id: Guid`.
- `UserId: Guid`.
- `Status: StudySessionStatus` بقيم `Running`, `Paused`, `Completed`, `Abandoned`.
- `StartedAtUtc: DateTime`.
- `EndedAtUtc: DateTime?`.
- `LastHeartbeatAtUtc: DateTime?`.
- `Goal: string?` بحد 80.
- `TaskId: Guid?` إذا كان نظام الخطة يستخدم GUID.
- `SceneId: string?` أو معرف أصل مكتبة بعد اعتماد تصميم المكتبة.
- `RepeatPlan: bool`.
- `CreatedAtUtc: DateTime`.
- `UpdatedAtUtc: DateTime?`.

يفضل حفظ Snapshot للخطة عند بدء الجلسة أو الاعتماد على المقاطع حتى لا يتغير التاريخ عند تعديل الخطة لاحقًا.

### العلاقات

- `ApplicationUser 1 -> many StudySessions`.
- `StudySession 1 -> many StudySessionSegments`.
- المهمة اختيارية، ولا يجب أن يؤدي حذفها إلى حذف الجلسة.

### الفهارس والقيود

- فهرس `(UserId, StartedAtUtc)`.
- فهرس `(UserId, Status)` للجلسة النشطة.
- `EndedAtUtc` لا يسبق `StartedAtUtc`.
- عدم السماح بأكثر من جلسة `Running` للمستخدم إذا لم يدعم المنتج التوازي.
- التحقق من طول الهدف وعدم كونه أكبر من 80.

### DeleteBehavior

- المستخدم إلى الجلسات: `Restrict` أو سياسة Soft Delete.
- الجلسة إلى المقاطع: `Cascade`.
- المهمة إلى الجلسة: `SetNull` أو `Restrict`، وليس `Cascade`.

### المحسوب

لا يُعامل `TotalMinutes` و`CompletedRounds` و`Percentage` كمصدر مستقل؛ تُحسب من المقاطع المكتملة، ويمكن تخزينها فقط كـ cache قابلة لإعادة البناء.

### الخصوصية

`UserId` هو مالك الجلسة، ولا يسمح بالقراءة أو التعديل إلا للمالك أو صلاحية إدارية صريحة.

## 7.2 `StudySessionSegment`

### الحقول

- `Id: Guid`.
- `StudySessionId: Guid`.
- `Sequence: int`.
- `Kind: StudySegmentKind` بقيم `Study` و`Break`.
- `PlannedMinutes: int`.
- `StartedAtUtc: DateTime`.
- `EndedAtUtc: DateTime?`.
- `ActualSeconds: int`.
- `CompletionState: StudySegmentCompletionState` مثل `Completed`, `Skipped`, `Interrupted`.
- `SoundIdsJson: string?` أو جدول ربط عند اعتماد كيانات أصوات Backend.
- `CreatedAtUtc: DateTime`.

### العلاقات

- FK إلى `StudySession`.

### الفهارس والقيود

- Unique `(StudySessionId, Sequence)`.
- فهرس `(StudySessionId, Kind, StartedAtUtc)`.
- `PlannedMinutes` بين 5 و180.
- `ActualSeconds >= 0`.
- `EndedAtUtc` لا يسبق `StartedAtUtc`.
- `ActualSeconds` لا يتجاوز المدة المخططة إلا إذا سُمح بالتعديل أثناء التشغيل.

### DeleteBehavior

- `StudySession -> StudySessionSegment`: `Cascade`.

### المحسوب

دقائق الدراسة الفعلية = مجموع `ActualSeconds` للمقاطع من نوع `Study`، ولا يلزم تخزين مجموع آخر في كل مقطع.

## 7.3 `StudyDailyStat`

### القرار

مؤجل، وليس مطلوبًا في الإصدار الأول. يمكن حساب الإحصائيات من المقاطع المكتملة.

### الحقول عند الحاجة

- `Id: Guid`.
- `UserId: Guid`.
- `LocalDate: DateOnly` أو النوع المعتمد في المشروع.
- `TimeZoneId: string`.
- `StudyMinutes: int`.
- `CompletedRounds: int`.
- `CreatedAtUtc: DateTime`.
- `UpdatedAtUtc: DateTime`.

### الفهارس والقيود

- Unique `(UserId, LocalDate, TimeZoneId)`.
- فهرس `(UserId, LocalDate)`.
- القيم الرقمية غير سالبة.

### DeleteBehavior

- المستخدم إلى الإحصائيات: `Cascade` أو `Restrict` حسب سياسة الاحتفاظ.

يجب أن تكون هذه الإحصائية Snapshot مشتقة قابلة لإعادة البناء، لا مصدرًا وحيدًا للحقيقة.

## 7.4 `StudyRoom`

### الحقول

- `Id: Guid`.
- `HostUserId: Guid`.
- `Title: string` بحد 80 وغير فارغ.
- `StartedAtUtc: DateTime`.
- `EndedAtUtc: DateTime?`.
- `FocusMinutes: int`.
- `BreakMinutes: int`.
- `IsRecorded: bool`.
- `Status: StudyRoomStatus` مثل `Live` و`Ended`.
- `ThumbnailMediaId: Guid?` أو معرف أصل ملفات.
- `CreatedAtUtc: DateTime`.
- `UpdatedAtUtc: DateTime?`.

لا يُضاف `IsPublic` أو صلاحيات غرف خاصة إلا بعد اعتمادها؛ Frontend الحالي يعرض غرف الدراسة العامة فقط.

### العلاقات

- المضيف إلى الغرف.
- الغرفة إلى المشاركين والرسائل.
- الغرفة إلى التسجيل الاختياري.

### الفهارس والقيود

- `(Status, StartedAtUtc)`.
- `(HostUserId, StartedAtUtc)`.
- مدة التركيز والاستراحة ضمن الخطط المعتمدة أو نطاق مضبوط.
- عدم السماح بأكثر من غرفة Live للمضيف إذا بقي سلوك Frontend الحالي.

### DeleteBehavior

- المستخدم إلى الغرف: `Restrict` أو Soft Delete.
- الغرفة إلى المشاركين والرسائل: `Cascade` إذا كانت بيانات مؤقتة.
- الغرفة إلى التسجيل: `SetNull` أو `Restrict` حتى لا يختفي التسجيل العام بحذف الغرفة.

### المحسوب

المرحلة، الثواني المتبقية، الجولة الحالية، وعدد المشاهدين ليست حقولًا ثابتة؛ تحسب من وقت البدء والخطة أو من خدمة presence.

## 7.5 `StudyRoomParticipant`

### الحقول

- `Id: Guid`.
- `StudyRoomId: Guid`.
- `UserId: Guid`.
- `JoinedAtUtc: DateTime`.
- `LeftAtUtc: DateTime?`.
- `IsCameraEnabled: bool`.
- `IsMicrophoneEnabled: bool`.
- `Role: StudyRoomParticipantRole` بقيم المضيف أو المشارك أو المشاهد.
- `LastSeenAtUtc: DateTime?`.

### الفهارس والقيود

- `(StudyRoomId, LeftAtUtc)` للموجودين حاليًا.
- `(UserId, JoinedAtUtc)`.
- Unique filtered `(StudyRoomId, UserId)` حيث `LeftAtUtc IS NULL` لمنع الانضمام النشط المكرر.
- لا يُعتمد على عداد `viewers` القادم من العميل.

### DeleteBehavior

- الغرفة إلى المشاركين: `Cascade` أو احتفاظ تاريخي حسب القرار.
- المستخدم إلى المشاركة: `Restrict` أو `Cascade` حسب سياسة حذف بيانات المستخدم.

### الخصوصية

لا تُخزن MediaStream أو معلومات الجهاز. حالات الكاميرا والمايك تعرض للمشاركين المسموح لهم فقط.

## 7.6 `StudyRoomMessage`

### الحقول

- `Id: Guid`.
- `StudyRoomId: Guid`.
- `AuthorUserId: Guid`.
- `Text: string` بحد 200 وغير فارغ.
- `CreatedAtUtc: DateTime`.
- `DeletedAtUtc: DateTime?` فقط إذا كانت moderation مطلوبة فعليًا.

### الفهارس والقيود

- `(StudyRoomId, CreatedAtUtc)`.
- منع إرسال رسالة إلى غرفة منتهية.
- منع الرسائل خارج الاستراحة إذا كان هذا الشرط سيبقى جزءًا من عقد المنتج.
- حد 200 حرف يفرض في Backend، لا في Frontend فقط.

### DeleteBehavior

- الغرفة إلى الرسائل: `Cascade` إذا كانت مؤقتة.
- المستخدم إلى الرسائل: `Restrict` أو anonymization عند حذف المستخدم.

### التحديث الفوري

- SignalR للرسائل.
- Query أولي أو REST لتحميل آخر الرسائل.
- حد آخر 50 رسالة يمكن تطبيقه في الاستعلام أو العرض، وليس بالضرورة حذف الرسائل القديمة.

## 7.7 `StudyRecording`

### الحقول

- `Id: Guid`.
- `OwnerUserId: Guid`.
- `StudyRoomId: Guid?`.
- `Title: string` بحد 80.
- `ThumbnailMediaId: Guid?`.
- `VideoMediaId: Guid?`.
- `StartedAtUtc: DateTime?`.
- `EndedAtUtc: DateTime`.
- `DurationSeconds: int`.
- `ViewsCount: int` إذا احتاج المنتج عدادًا دائمًا.
- `Visibility: RecordingVisibility` فقط عند اعتماد النشر العام.
- `Status: RecordingStatus` مثل `Processing`, `Ready`, `Failed`, `Deleted`.
- `CreatedAtUtc: DateTime`.
- `DeletedAtUtc: DateTime?`.

### الفهارس والقيود

- `(OwnerUserId, EndedAtUtc)`.
- `(Status, EndedAtUtc)`.
- `DurationSeconds >= 0`.
- `ViewsCount >= 0`.
- التسجيل لا يعرض قبل `Ready`.
- عند `Ready` يجب توفر ملف الفيديو إذا كان التسجيل يحتوي فيديو.

### DeleteBehavior

- المالك إلى التسجيلات: `Restrict` أو Soft Delete.
- الغرفة إلى التسجيل: `SetNull`.
- التسجيل إلى الإعجابات: `Cascade`.

### المحسوب

- مدة الفيديو تعتمد على معالجة ملف الوسائط، ولا يُوثق بقيمة العميل وحدها.
- مجموع الإعجابات مشتق من جدول الإعجاب أو cache قابل لإعادة البناء.
- معنى المشاهدة يجب تعريفه قبل زيادة `ViewsCount`.

## 7.8 `StudyRecordingLike`

### الحقول

- `Id: Guid`.
- `StudyRecordingId: Guid`.
- `UserId: Guid`.
- `CreatedAtUtc: DateTime`.

### الفهارس والقيود

- Unique `(StudyRecordingId, UserId)` لمنع تكرار إعجاب المستخدم.
- `(UserId, CreatedAtUtc)` لسجل الإعجابات.

### DeleteBehavior

- التسجيل إلى الإعجابات: `Cascade`.
- المستخدم إلى الإعجابات: `Cascade` أو `Restrict` وفق سياسة حذف المستخدم.

### الخصوصية

- إجمالي العدد يمكن أن يكون عامًا.
- قائمة التسجيلات التي أعجب بها المستخدم خاصة بصاحب الحساب.

---

# 8. ملاحظات نطاق المكتبة

الكيانات الثمانية وحدها لا تمثل كامل مكتبة Frontend. عند تنفيذ Backend للمكتبة ستحتاج موافقة مستقلة على كيانات أو جداول لـ:

- عناصر المكتبة الرسمية.
- طلبات رفع الأصوات والخلفيات.
- ملفات الوسائط.
- ربط المستخدم بعناصر مكتبته.
- ربط المستخدم بالعناصر المنقولة إلى جلسته.

هذه ليست وظائف منفذة في Backend حاليًا، ولا تُضاف ضمن هذه المرحلة دون اعتماد نطاقها.

# 9. التوصية النهائية

## الأولوية الأولى

تنفيذ جلسات الدراسة:

1. `StudySession`.
2. `StudySessionSegment`.
3. حساب الإحصائيات من المقاطع المكتملة.
4. تأجيل `StudyDailyStat` حتى تظهر حاجة أداء أو تقارير ثابتة.

## الأولوية الثانية

عند اعتماد البث الحقيقي:

1. `StudyRoom`.
2. `StudyRoomParticipant`.
3. SignalR للحضور والرسائل والتحديثات.
4. WebRTC أو SFU لنقل الصوت والفيديو.
5. `StudyRecording` مع تخزين ملفات خارجي.
6. `StudyRecordingLike` مع Unique constraint.

## النتيجة

- جلسة Frontend الحالية مؤقت محلي وليست سجلًا دائمًا.
- الإحصائيات اليومية محلية، والأسبوع والسلسلة والإجمالي مشتقة منها.
- لا يوجد حساب شهري مستقل حاليًا.
- المنطقة الزمنية تعتمد على الجهاز المحلي.
- الغرف والرسائل والمشاركون ووصول البث محاكاة محلية.
- الكاميرا والمايك حقيقيان محليًا، والتسجيل محلي عبر MediaRecorder وIndexedDB.
- المكتبة مستقلة عن الجلسة، مع قائمة منفصلة للعناصر المحفوظة والمنقولة إلى الجلسة.
- `StudySession` و`StudySessionSegment` هما النواة المناسبة لبدء Backend.
- وظائف SignalR وWebRTC والتسجيل المشترك مؤجلة وليست منفذة حاليًا.

**حالة التقرير:** مكتمل وينتظر موافقة المستخدم قبل أي تنفيذ Backend.
