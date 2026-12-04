# المرحلة السابعة — مراجعة Frontend وتنفيذ الدفعة الأولى

## النطاق

تم فحص Frontend لنظام الدراسة وجلسات التركيز، ثم تنفيذ الدفعة الأولى المعتمدة في Backend فقط.

لم يتم تنفيذ:

- غرف الدراسة أو البث.
- التسجيلات أو الإعجابات.
- `StudyDailyStat`.
- SignalR أو WebRTC.
- Migrations أو Database Update أو Commit أو Push.

## ملفات Frontend الرئيسية التي تمت مراجعتها

### Hooks

- `src/hooks/useStudySession.js`
- `src/hooks/useSessionTimer.js`
- `src/hooks/useSessionStats.js`
- `src/hooks/useStreams.js`
- `src/hooks/useMyLibrary.js`
- `src/hooks/useMySounds.js`
- `src/hooks/useMyScenes.js`
- `src/hooks/useOfficialLibrary.js`
- `src/hooks/useSoundMixer.js`
- `src/hooks/useUploadRequests.js`

### الصفحات والمكونات

- `src/layouts/StudyLayout/StudyLayout.jsx`
- `src/pages/Study/Session/Session.jsx`
- `src/pages/Study/Session/SessionScene/SessionScene.jsx`
- `src/pages/Study/Session/SessionPlanner/SessionPlanner.jsx`
- `src/pages/Study/Session/SoundMixer/SoundMixer.jsx`
- `src/pages/Study/History/History.jsx`
- `src/pages/Study/Streams/Streams.jsx`
- `src/pages/Study/Streams/StreamRoom/StreamRoom.jsx`
- `src/pages/Study/Streams/StreamRoom/RoomChat.jsx`
- `src/pages/Study/Streams/StreamReplay/StreamReplay.jsx`
- `src/pages/Study/Streams/GoLiveDialog/GoLiveDialog.jsx`
- `src/pages/Study/Library/Library.jsx`
- `src/pages/Study/Library/MyLibraryTab.jsx`
- `src/pages/Study/Library/MyScenes.jsx`

### البيانات والأدوات

- `src/data/studyRooms.js`
- `src/data/sessionScenes.js`
- `src/data/sessionSounds.js`
- `src/utils/streams.js`
- `src/utils/mediaStore.js`
- `src/utils/ambientSound.js`

## خلاصة فحص Frontend

### جلسة الدراسة

الجلسة الحالية حالة محلية داخل React وليست سجلًا دائمًا. المؤقت يدعم الحالات:

- `idle`
- `running`
- `paused`
- `finished`

ومراحل:

- `study`
- `break`

الخطة الافتراضية 25 دقيقة دراسة و5 دقائق استراحة، مع دعم التكرار. محرر الخطة يسمح بمدة من 5 إلى 180 دقيقة وبحد أقصى 8 مراحل، مع مرحلة دراسة واحدة على الأقل.

البيانات المحفوظة حاليًا:

- `sceneId`
- `goal`
- `taskId`
- `repeat`
- `segments`، وكل Segment يحتوي `id`, `kind`, `minutes`, `sounds`

حالة التشغيل مثل `secondsLeft` و`status` ووقت البدء لا تُحفظ كسجل دائم. عند الانقطاع أو إعادة تحميل الصفحة لا توجد آلية استئناف أو heartbeat.

### حساب الوقت والإحصائيات

- المرحلة المكتملة تسجل كامل دقائقها.
- المرحلة المتخطاة تسجل الدقائق المنقضية فقط بعد التقريب للأسفل.
- الاستراحة لا تدخل في وقت الدراسة.
- الإحصائيات اليومية تحفظ محليًا بالشكل:

```json
{
  "YYYY-MM-DD": {
    "minutes": 25,
    "rounds": 1
  }
}
```

الأسبوع والسلسلة والإجمالي تحسب من البيانات اليومية. لا يوجد حساب شهري مستقل حاليًا.

مفتاح اليوم يستخدم `toLocaleDateString("en-CA")`، لذلك يعتمد على المنطقة الزمنية المحلية للمتصفح. يوصى بتخزين التواريخ UTC في Backend وحساب اليوم وفق المنطقة الزمنية المطلوبة عند العرض.

### الغرف والبث

الغرف والمشاركون والرسائل والتفاعلات الحالية Mock ومحلية. الكاميرا والمايك حقيقيان عبر `getUserMedia`، والتسجيل المحلي حقيقي عبر `MediaRecorder` ويحفظ Blob في IndexedDB.

غير منفذ حاليًا:

- نقل الصوت والفيديو إلى مستخدمين آخرين.
- حضور مشترك حقيقي.
- رسائل فورية بين المستخدمين.
- إعجابات مشتركة عبر الخادم.

تحتاج هذه الوظائف لاحقًا إلى:

- SignalR للحضور والرسائل والتحديثات.
- WebRTC أو SFU لنقل الصوت والفيديو.
- تخزين ملفات خارجي للتسجيلات.

### المكتبة والأصوات والخلفيات

المكتبة تفصل بين:

- العناصر الموجودة في `my library`.
- العناصر المنقولة إلى `session`.

حذف العنصر من المكتبة يزيله من الجلسة، ونقله إلى الجلسة يضيفه إلى المكتبة. الجلسة تحفظ `sceneId` وخطة الأصوات، بينما عناصر المكتبة نفسها مستقلة عن سجل الجلسة.

الأصوات والخلفيات المرفوعة تمر بحالات:

- `pending`
- `approved`
- `rejected`

## التخزين الحالي

### localStorage

- `areatk-session`: تفضيلات الجلسة.
- `areatk-session-plan`: خطة المراحل.
- `areatk-session-stats`: الإحصائيات اليومية.
- `areatk-streams`: التسجيلات المحلية والإعجابات.
- `areatk-my-library`: عناصر المكتبة والجلسة.
- `areatk-my-sounds`: طلبات رفع الأصوات.
- `areatk-my-scenes`: طلبات رفع الخلفيات.
- `areatk-official-library`: بيانات المكتبة الرسمية.

### IndexedDB

- قاعدة البيانات: `areatk-media`.
- Object Store: `files`.
- تحفظ ملفات الأصوات والصور والفيديوهات وتسجيلات `MediaRecorder`.
- البيانات الوصفية والمعرفات تحفظ في `localStorage`.

## تصميم Backend المنفذ

### StudySession

الملفات:

- `graduation_project_backend/Models/Study/StudySession.cs`
- `graduation_project_backend/Models/Study/StudySessionStatus.cs`
- `graduation_project_backend/Data/Configurations/StudySessionConfiguration.cs`

الحقول الأساسية:

- `Id: Guid`
- `UserId: Guid`
- `Status`
- `StartedAtUtc`
- `EndedAtUtc`
- `LastHeartbeatAtUtc`
- `Goal` بحد 80 حرفًا
- `TaskId: Guid?`
- `SceneId: string?` بحد 100 حرف
- `RepeatPlan`
- `PlanSegmentsJson` بحد 4000 لحفظ Snapshot تاريخي للخطة
- `CreatedAtUtc`
- `UpdatedAtUtc`

العلاقة مع `ApplicationUser` واحد إلى متعدد، مع `DeleteBehavior.Restrict`.

### StudySessionSegment

الملفات:

- `graduation_project_backend/Models/Study/StudySessionSegment.cs`
- `graduation_project_backend/Models/Study/StudySegmentKind.cs`
- `graduation_project_backend/Models/Study/StudySegmentCompletionState.cs`
- `graduation_project_backend/Data/Configurations/StudySessionSegmentConfiguration.cs`

الحقول الأساسية:

- `Id: Guid`
- `StudySessionId: Guid`
- `Sequence`
- `Kind`
- `PlannedMinutes`
- `StartedAtUtc`
- `EndedAtUtc`
- `ActualSeconds`
- `CompletionState`
- `SoundIdsJson` بحد 2000 حرف
- `CreatedAtUtc`

العلاقة مع `StudySession` واحد إلى متعدد، مع `DeleteBehavior.Cascade`.

## Enums

### `StudySessionStatus`

- `Running`
- `Paused`
- `Completed`
- `Abandoned`

### `StudySegmentKind`

- `Study`
- `Break`

### `StudySegmentCompletionState`

- `Completed`
- `Skipped`
- `Interrupted`

## الفهارس والقيود

### StudySession

- فهرس `(UserId, StartedAtUtc)`.
- Filtered Unique Index على `UserId` للحالات `Running` و`Paused`، لمنع أكثر من جلسة نشطة للمستخدم.
- فهرس على `(UserId, Status)` للحالات النشطة.
- Status محصور في القيم الأربع المعتمدة.
- `EndedAtUtc >= StartedAtUtc` أو Null.
- `Goal` بحد 80.
- `SceneId` بحد 100.
- `PlanSegmentsJson` مطلوب بحد 4000.

### StudySessionSegment

- Unique Index على `(StudySessionId, Sequence)`.
- فهرس `(StudySessionId, StartedAtUtc)`.
- `Sequence >= 0`.
- `PlannedMinutes` بين 5 و180.
- `ActualSeconds >= 0`.
- `EndedAtUtc >= StartedAtUtc` أو Null.
- `Kind` محصور في `Study` و`Break`.
- `CompletionState` محصور في `Completed` و`Skipped` و`Interrupted`.

## DbContext

تم تعديل:

- `graduation_project_backend/Data/ApplicationDbContext.cs`

بإضافة:

```csharp
public DbSet<StudySession> StudySessions => Set<StudySession>();
public DbSet<StudySessionSegment> StudySessionSegments => Set<StudySessionSegment>();
```

## Build

تم تنفيذ:

```powershell
dotnet build graduation_project_backend.csproj --no-restore
```

النتيجة:

```text
Build succeeded
graduation_project_backend net10.0 succeeded
```

## نقاط مؤجلة

- Services وControllers.
- التحقق من قيم الوقت والدقائق القادمة من العميل.
- التحقق من بنية `PlanSegmentsJson` و`SoundIdsJson`.
- إنشاء `StudyDailyStat`.
- غرف الدراسة والبث والمشاركون والرسائل والتسجيلات والإعجابات.
- SignalR وWebRTC.
- ترحيل المكتبة وملفات الوسائط إلى Backend.
- لا توجد Migrations أو Database Update حتى الآن.

## الحالة النهائية

تم تنفيذ الدفعة الأولى فقط، وهي جاهزة للمراجعة البرمجية. لا ينبغي البدء في دفعة الغرف أو البث أو الإحصائيات قبل اعتماد هذه الدفعة.
