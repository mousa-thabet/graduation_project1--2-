# تقرير المرحلة السابعة — الدفعة الثانية
## تصميم Study Rooms & Presence

> هذه مرحلة فحص وتحليل وتصميم فقط.
> لم يتم تعديل أي ملف Backend أو Frontend، ولم يتم إنشاء Migration أو تنفيذ Database Update أو Build أو Commit أو Push.

## 1. الملفات التي تم فحصها

### Frontend

#### Hooks

- `graduation_project_frontend/graduation_project1/src/hooks/useStreams.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useStudySession.js`
- لم يوجد Hook مستقل باسم `useRoom` أو `usePresence`.

#### الصفحات والمكونات

- `src/pages/Study/Streams/Streams.jsx`
- `src/pages/Study/Streams/StreamRoom/StreamRoom.jsx`
- `src/pages/Study/Streams/StreamRoom/RoomChat.jsx`
- `src/pages/Study/Streams/StreamCard/StreamCard.jsx`
- `src/pages/Study/Streams/GoLiveDialog/GoLiveDialog.jsx`
- `src/pages/Study/Streams/StreamReplay/StreamReplay.jsx`
- `src/layouts/StudyLayout/StudyLayout.jsx`
- `src/layouts/StudyLayout/LiveWidget/LiveWidget.jsx`

#### البيانات والأدوات

- `src/data/studyRooms.js`
- `src/utils/streams.js`
- `src/pages/Community/CommunityLive/liveUtils.js`
- `src/pages/Community/CommunityLive/CommunityLive.jsx`
- `src/pages/Community/CommunityComposer/CommunityComposer.jsx`

### Backend

- `Models/User/ApplicationUser.cs`
- `Data/ApplicationDbContext.cs`
- `Models/Study/StudySession.cs`
- `Models/Study/StudySessionSegment.cs`
- `Models/Study/StudySessionStatus.cs`
- `Models/Study/StudySegmentKind.cs`
- `Data/Configurations/StudySessionConfiguration.cs`
- `Data/Configurations/StudySessionSegmentConfiguration.cs`
- `graduation_project_backend.csproj`

## 2. السلوك الفعلي في Frontend

### 2.1 إنشاء الغرفة وبدء البث

يبدأ المستخدم البث من `GoLiveDialog`. البيانات المرسلة هي:

```javascript
{
  title,
  thumbnail,
  planId,
  isRecorded,
  stream
}
```

عند بدء البث ينشئ `useStreams.goLive()` كائن غرفة محليًا يحتوي على:

```javascript
{
  id,
  title,
  thumbnail,
  host,
  startedAt,
  timer,
  isRecorded,
  isMine,
  video,
  viewers,
  participants,
  messages
}
```

الغرفة لا تُرسل إلى Backend؛ بل تحفظ في React state محليًا.

### 2.2 إنهاء البث

المضيف لا يستخدم `leave()` لإنهاء غرفته، بل يستخدم `endStream()`.

عند إنهاء البث:

1. تحسب مدة البث.
2. إذا كان التسجيل مفعّلًا، ينشأ Recording محلي.
3. يوقف `MediaRecorder`.
4. تحفظ أجزاء الفيديو في IndexedDB.
5. تحذف الغرفة من React state.
6. تلغى `activeRoom`.

انتهاء الغرفة حاليًا حذف محلي من الحالة، وليس تحديثًا لسجل دائم في Backend.

### 2.3 بيانات الغرفة وقيود العنوان والمؤقت

العنوان مطلوب، والحد الأقصى له 80 حرفًا:

```javascript
const MAX_TITLE = 80;
```

يمنع النموذج الإرسال إذا كان العنوان فارغًا بعد `trim()`.

خطط المؤقت الحالية:

- 25 دقيقة تركيز / 5 دقائق استراحة.
- 50 دقيقة تركيز / 10 دقائق استراحة.
- 90 دقيقة تركيز / 15 دقيقة استراحة.

يحسب المؤقت من `startedAt` وليس من عداد محلي، وتستنتج منه المرحلة والوقت المتبقي ورقم الجولة.

### 2.4 Host وParticipant وViewer

#### Host

- صاحب الغرفة.
- يرى كاميرته المحلية.
- يستطيع تشغيل وإيقاف الكاميرا والمايك.
- يستطيع إنهاء البث.
- لا يغادر الغرفة باستخدام `leave()`.
- لا يظهر داخل `room.participants`.

#### Participant

في Frontend هو شخص موجود داخل `room.participants`، وتظهر له حالة `mic` و`cam`.

#### Viewer

المستخدم الذي يفتح الغرفة دون تشغيل الكاميرا أو المايك.

فتح صفحة الغرفة يؤدي إلى الانضمام تلقائيًا. المشاهد لا يضاف إلى `participants`، بل يزيد `viewers` فقط. إذا شغل الكاميرا أو المايك يظهر محليًا كعنصر إضافي في واجهة المشاركين.

التمييز الحالي بين Viewer وParticipant محلي ومبني على حالة الأجهزة، وليس على Presence مركزي حقيقي.

### 2.5 الانضمام والخروج وتبديل الغرف

عند فتح غرفة غير مملوكة للمستخدم، ينفذ Frontend `join(roomId)`.

`join()`:

1. يمنع الانضمام المتكرر لنفس الغرفة.
2. يخرج من الغرفة السابقة إذا كانت هناك غرفة نشطة.
3. يزيد عدد المشاهدين محليًا.
4. يضع الغرفة كـ `activeRoom`.

عند الخروج:

- ينقص العدد المحلي للمشاهدين.
- يوقف MediaStream المحلي.
- تطفأ حالة الكاميرا والمايك.
- تلغى الغرفة النشطة.

يوجد `activeRoomId` واحد في `useStreams`، لذلك يمنع Frontend المستخدم من امتلاك أكثر من غرفة نشطة داخل نفس حالة المتصفح.

لكن هذا لا يثبت منع الغرف المتعددة عبر أجهزة أو تبويبات أو جلسات دخول مختلفة، ولذلك لا يقترح التقرير قيدًا عالميًا على `UserId`.

### 2.6 حساب المشاهدين والمشاركين

`viewers` قيمة محلية:

- الغرف التجريبية تبدأ بأرقام ثابتة.
- الانضمام يزيد العدد محليًا.
- الخروج ينقص العدد محليًا.
- `DEMO_JOINERS` تزيد العدد محليًا.

عدد الأشخاص المعروض يحسب بالصيغة:

```javascript
1 + room.participants.length + (isInRoom && !isHost ? 1 : 0)
```

وهذا يعني:

- واحد للمضيف.
- عدد المشاركين الموجودين في القائمة المحلية.
- المستخدم الحالي إذا كان داخل الغرفة ومشغلًا الكاميرا أو المايك.

لا يوجد Presence حقيقي أو Heartbeat حالي.

### 2.7 الكاميرا والمايك

تُحفظ حالة المستخدم محليًا في:

```javascript
{
  mic,
  cam,
  stream
}
```

الكاميرا والمايك يستخدمان `getUserMedia` محليًا. لا يوجد WebRTC أو SFU أو نقل حقيقي للصوت والفيديو إلى الآخرين.

يمكن تخزين حالتي الكاميرا والمايك كـ metadata للحضور مستقبلًا، لكن لا يجوز اعتبارهما دليلًا على أن الوسائط تُبث فعلًا.

لا يتم تخزين:

- `MediaStream`.
- MediaStream Tracks.
- WebRTC PeerConnection.
- SFU identifiers.
- Object URLs.

### 2.8 التسجيل

التسجيل اختياري عبر `isRecorded`.

في Study Streams:

- يستخدم Frontend `MediaRecorder`.
- تحفظ البيانات كـ Blob في IndexedDB.
- تحفظ metadata في localStorage.

في Community Live يوجد تدفق مستقل مرتبط بمنشور، ويستخدم أيضًا `MediaRecorder` وتخزينًا محليًا.

لا توجد حاليًا خدمة تخزين ملفات Backend أو كيان Recording معتمد. لذلك لا يقترح التقرير إنشاء كيان Recording في هذه الدفعة.

يمكن حفظ `IsRecorded` كخيار اختاره المستخدم، لكن لا يعني ذلك أن ملف تسجيل موجود في Backend.

### 2.9 عامة أم خاصة؟

لم يجد الفحص في Frontend:

- `Visibility`.
- `IsPrivate`.
- دعوات.
- Access Code.
- Membership Request.
- صلاحيات خاصة للمشاهدة.

الغرف تظهر ضمن قائمة البثوث المباشرة ويمكن فتحها من مسار الغرفة.

لذلك لا يقترح التقرير إضافة Visibility أو نظام دعوات أو سياسة Private/Public جديدة غير مثبتة في الكود.

### 2.10 الصلاحيات

#### Host

المثبت فعليًا:

- بدء الغرفة.
- إنهاء الغرفة.
- التحكم بالكاميرا والمايك.
- استخدام الدردشة أثناء الاستراحة.
- مشاهدة الأشخاص.
- إرسال التفاعلات.

#### Viewer وParticipant

المثبت فعليًا:

- الانضمام عند فتح الغرفة.
- مغادرة الغرفة.
- التحكم بالكاميرا والمايك محليًا.
- إرسال الدردشة أثناء الاستراحة.
- إرسال التفاعلات.
- الإبلاغ.

لا يوجد في Frontend تحكم للمضيف في الطرد أو الكتم أو قبول المشاركين أو ترقيتهم عبر Backend.

### 2.11 انتهاء الغرفة عند خروج المضيف

في Study Streams، المضيف ينهي الغرفة من زر صريح.

لا يثبت الكود أن مجرد مغادرة الصفحة أو فقد الاتصال يجب أن ينهي الغرفة فورًا.

Community Live مختلف؛ فقدان صفحة المضيف لا ينهي البث فورًا، إذ يبقى `MediaStream` في Map محلية حتى ينفذ المضيف الإنهاء الصريح.

التوصية هي عدم اعتماد الإنهاء التلقائي عند انقطاع المضيف في هذه الدفعة.

## 3. السلوك المحاكى أو Mock

الأجزاء التالية Mock أو محلية:

- `LIVE_ROOMS`.
- `RECORDED_STREAMS`.
- `DEMO_JOINERS`.
- `DEMO_MESSAGES`.
- عدد المشاهدين.
- المشاركون الآخرون.
- رسائل الدردشة الواردة.
- التفاعلات العشوائية.
- الفيديوهات التجريبية.
- حالة حضور المستخدمين الآخرين.

الأجزاء الحقيقية محليًا في المتصفح:

- `getUserMedia`.
- `MediaStream`.
- `MediaRecorder`.
- إيقاف Tracks.
- حفظ Blob في IndexedDB.
- حفظ metadata في localStorage.

هذه العمليات لا تعني وجود بث حقيقي بين المستخدمين.

## 4. تصميم Backend المقترح

### 4.1 StudyRoom

يمثل الغرفة ودورة حياتها.

| الحقل | النوع | Required | الملاحظات |
|---|---|---|---|
| `Id` | `Guid` | نعم | المفتاح الأساسي |
| `HostUserId` | `Guid` | نعم | المضيف |
| `Title` | `string` | نعم | حد أقصى مقترح 80 |
| `StartedAtUtc` | `DateTime` | نعم | وقت بدء الغرفة |
| `EndedAtUtc` | `DateTime?` | لا | فارغ أثناء البث |
| `FocusMinutes` | `int` | نعم | مدة التركيز |
| `BreakMinutes` | `int` | نعم | مدة الاستراحة |
| `IsRecorded` | `bool` | نعم | خيار التسجيل فقط |
| `Status` | `StudyRoomStatus` | نعم | `Live` أو `Ended` |
| `CreatedAtUtc` | `DateTime` | نعم | وقت الإنشاء |
| `UpdatedAtUtc` | `DateTime?` | لا | وقت التحديث الأخير |

لا يقترح التقرير إضافة `ViewerCount`؛ لأنه ليس مصدرًا موثوقًا.

لا يقترح تخزين `MediaStream` أو Data URL أو Thumbnail داخل قاعدة البيانات. الصورة تحتاج لاحقًا إلى نظام Media Storage، ويمكن دراسة `ThumbnailMediaId` فقط بعد اعتماد كيان Media مناسب.

لا يقترح `RecordingId` حاليًا لعدم وجود Backend Recording.

### 4.2 StudyRoomStatus

```csharp
public enum StudyRoomStatus
{
	Live = 1,
	Ended = 2
}
```

الحالتان مثبتتان مبدئيًا من Frontend: غرفة مباشرة أو غرفة انتهت وتحولت إلى Replay محلي.

لا تقترح هذه المرحلة حالات `Scheduled` أو `Cancelled` أو `Paused` أو `Processing`.

### 4.3 StudyRoomParticipant

يمثل عضوية المستخدم في الغرفة، ويوصى بأن يكون سجلًا تاريخيًا لكل دخول.

| الحقل | النوع | Required | الملاحظات |
|---|---|---|---|
| `Id` | `Guid` | نعم | المفتاح الأساسي |
| `StudyRoomId` | `Guid` | نعم | الغرفة |
| `UserId` | `Guid` | نعم | المستخدم |
| `Role` | `StudyRoomParticipantRole` | نعم | `Host` أو `Participant` أو `Viewer` |
| `JoinedAtUtc` | `DateTime` | نعم | وقت الدخول |
| `LeftAtUtc` | `DateTime?` | لا | وقت المغادرة |
| `LastHeartbeatAtUtc` | `DateTime?` | لا | آخر حضور معروف |
| `IsCameraEnabled` | `bool` | نعم | metadata فقط |
| `IsMicrophoneEnabled` | `bool` | نعم | metadata فقط |
| `CreatedAtUtc` | `DateTime` | نعم | وقت إنشاء السجل |

### 4.4 StudyRoomParticipantRole

```csharp
public enum StudyRoomParticipantRole
{
	Host = 1,
	Participant = 2,
	Viewer = 3
}
```

يبدأ المستخدم العادي غالبًا بدور `Viewer`، ويمكن للخدمة تحويله إلى `Participant` عند تشغيل الكاميرا أو المايك.

يوصى بتسجيل المضيف أيضًا داخل Participants بدور `Host` لتوحيد منطق Heartbeat والحضور، مع الاحتفاظ بـ `HostUserId` في `StudyRoom`.

## 5. العلاقات وDeleteBehavior

### ApplicationUser إلى StudyRoom

- مستخدم واحد يمكنه إنشاء غرف متعددة عبر الزمن.
- كل غرفة لها مضيف واحد.
- التوصية: `DeleteBehavior.Restrict`.

السبب هو الحفاظ على السجل التاريخي، وهو متوافق مع علاقة `StudySession` الحالية.

### ApplicationUser إلى StudyRoomParticipant

- المستخدم يمكن أن يمتلك سجلات عضوية متعددة.
- التوصية: `DeleteBehavior.Restrict`.

### StudyRoom إلى StudyRoomParticipant

- الغرفة لها مشاركون متعددون.
- التوصية المبدئية: `DeleteBehavior.Cascade` لأن Participant تابع للغرفة.
- لا ينبغي توفير حذف عادي للغرف المنتهية في Service المستقبلية إذا كان الاحتفاظ التاريخي مطلوبًا.

## 6. الفهارس المقترحة

### StudyRoom

للغرف النشطة:

```sql
(Status, StartedAtUtc)
```

ويمكن إضافة:

```sql
(HostUserId, StartedAtUtc)
```

لاستخدامات تاريخ غرف المضيف.

إذا تم إنشاء فهرس مفلتر، يمكن أن يكون شرطه:

```sql
[Status] = 'Live'
```

مع الانتباه إلى أن Enum سيخزن كنص باستخدام `HasConversion<string>()` وفق نمط المشروع.

### StudyRoomParticipant

فهارس مقترحة:

```sql
(StudyRoomId, Role)
```

للاستعلام عن المشاركين حسب الدور، و:

```sql
(UserId, JoinedAtUtc)
```

لتاريخ عضوية المستخدم.

وللحضور الحالي:

```sql
(StudyRoomId, LastHeartbeatAtUtc)
```

حسب طريقة الاستعلام التي ستعتمدها Service.

### منع تكرار العضوية النشطة داخل الغرفة

فهرس فريد مفلتر مقترح:

```sql
(StudyRoomId, UserId)
WHERE [LeftAtUtc] IS NULL
```

هذا يمنع وجود سجلين نشطين للمستخدم نفسه داخل الغرفة، مع السماح بسجلات تاريخية متعددة بعد المغادرة.

### عدم إضافة قيد عالمي على UserId

لا يقترح التقرير فهرسًا فريدًا عالميًا على `UserId`؛ لأن Frontend يثبت غرفة نشطة واحدة داخل حالة المتصفح فقط، ولا يثبت قاعدة عالمية عبر الأجهزة أو التبويبات.

## 7. تاريخ Participant والحضور الحالي

التوصية هي استخدام سجل تاريخي لكل دخول، وليس صفًا واحدًا دائمًا لكل مستخدم.

هذا يسمح بتتبع:

- وقت الدخول.
- وقت الخروج.
- مدة العضوية.
- إعادة الدخول.
- آخر Heartbeat.

يعتبر السجل حاضرًا بشكل مشتق عندما يتحقق:

```text
LeftAtUtc IS NULL
AND LastHeartbeatAtUtc >= CurrentUtc - PresenceTimeout
```

لكن Frontend الحالي لا ينفذ Heartbeat حقيقيًا. لذلك هذا تصميم لتكامل مستقبلي مع SignalR أو آلية اتصال أخرى، وليس تنفيذًا للحضور في هذه المرحلة.

## 8. Check Constraints المقترحة

### StudyRoom

#### الحالة

```sql
[Status] IN ('Live', 'Ended')
```

#### العنوان

مع `HasMaxLength(80)` يمكن فرض:

```sql
LEN(LTRIM(RTRIM([Title]))) > 0
```

#### التاريخ

```sql
[EndedAtUtc] IS NULL OR [EndedAtUtc] >= [StartedAtUtc]
```

#### دورة الحياة

```sql
([Status] = 'Live' AND [EndedAtUtc] IS NULL)
OR
([Status] = 'Ended' AND [EndedAtUtc] IS NOT NULL)
```

#### مدد الخطة

قيود حدود عامة مقترحة:

```sql
[FocusMinutes] BETWEEN 5 AND 180
```

```sql
[BreakMinutes] BETWEEN 1 AND 180
```

لا يوصى بفرض أزواج 25/5 أو 50/10 أو 90/15 داخل Check Constraint قبل التأكد من أنها قاعدة منتج ثابتة وليست خيارات الواجهة الحالية فقط.

### StudyRoomParticipant

#### الدور

```sql
[Role] IN ('Host', 'Participant', 'Viewer')
```

#### وقت المغادرة

```sql
[LeftAtUtc] IS NULL OR [LeftAtUtc] >= [JoinedAtUtc]
```

#### وقت Heartbeat

```sql
[LastHeartbeatAtUtc] IS NULL OR [LastHeartbeatAtUtc] >= [JoinedAtUtc]
```

لا تحتاج حالات Boolean الخاصة بالكاميرا والمايك إلى Check Constraints إضافية.

القواعد التالية يجب أن تفرض في Service لأنها تعتمد على أكثر من جدول:

- `Host` يجب أن يطابق `StudyRoom.HostUserId`.
- لا يجوز لمستخدم عادي امتلاك دور `Host`.
- العضوية لا تبدأ قبل `StudyRoom.StartedAtUtc`.
- لا تبدأ عضوية جديدة بعد انتهاء الغرفة.

## 9. قواعد العمل المستقبلية

### إنشاء الغرفة

- التحقق من العنوان بعد `trim()`.
- تطبيق حد 80 حرفًا.
- تسجيل UTC.
- حفظ مدد التركيز والاستراحة.
- حفظ `IsRecorded` كخيار.
- عدم تخزين MediaStream أو Data URL.

### إنهاء الغرفة

- السماح للمضيف فقط.
- ضبط `Status = Ended`.
- ضبط `EndedAtUtc = UtcNow`.
- إغلاق المشاركين النشطين.
- الاحتفاظ بالسجلات التاريخية.
- عدم إنشاء Recording entity في هذه الدفعة.

### الانضمام

- التحقق من أن الغرفة `Live`.
- إنشاء سجل تاريخي.
- منع سجلين نشطين لنفس المستخدم داخل الغرفة.
- تحديث `LastHeartbeatAtUtc`.
- بدء المستخدم العادي بدور `Viewer`.

### التحول إلى Participant

عند تشغيل الكاميرا أو المايك:

- تحديث الدور إلى `Participant`.
- تحديث حالات الأجهزة.
- عدم اعتبار ذلك دليلًا على نقل فيديو حقيقي.

### الخروج

- ضبط `LeftAtUtc`.
- إيقاف اعتبار السجل حضورًا نشطًا.
- عدم حذف السجل التاريخي.

### Heartbeat

- تحديث `LastHeartbeatAtUtc`.
- استخدام مهلة حضور محددة.
- عدم اعتبار السجل القديم حضورًا حاليًا.
- يمكن لاحقًا استخدام SignalR لتوزيع تحديثات الحضور.

## 10. ما يدخل في الدفعة وما يؤجل

### يدخل في التصميم

- `StudyRoom`.
- `StudyRoomParticipant`.
- `StudyRoomStatus`.
- `StudyRoomParticipantRole`.
- العلاقات والفهارس والقيود.
- حقل Heartbeat ضمن تصميم Participant.
- سجل Participant التاريخي.

### يؤجل

- Services.
- Controllers.
- SignalR.
- WebRTC.
- SFU.
- `StudyRoomMessage`.
- حفظ Reactions.
- Recording entity.
- تخزين الفيديو الخارجي.
- رفع Thumbnail إلى Media Storage.
- Presence مستقل دائم.
- الدعوات والغرف الخاصة.
- الطرد والكتم.
- التزامن الحقيقي لعداد المشاهدين.
- Migrations وDatabase Update.

## 11. المخاطر والنقاط التي تحتاج قرارًا

### تسجيل المضيف داخل Participant

التوصية: نعم، يسجل المضيف بدور `Host` لتوحيد Heartbeat والحضور، مع عرضه منفصلًا في الواجهة عند الحاجة.

### Viewer وParticipant

التوصية: استخدام Role في Backend:

- يبدأ المستخدم `Viewer`.
- يتحول إلى `Participant` عند تشغيل الكاميرا أو المايك.

الانتقال مسؤولية Service.

### دخول المستخدم أكثر من غرفة

لا يثبت Frontend قاعدة Backend عالمية تمنع ذلك. التوصية عدم إضافة قيد عالمي على `UserId`.

### خروج المضيف

لا يثبت Frontend أن فقد اتصال المضيف يجب أن ينهي الغرفة فورًا. التوصية أن الإنهاء يكون صريحًا من المضيف، مع تأجيل سياسة timeout.

### Thumbnail

لا تخزن Data URL داخل `StudyRoom`. تؤجل الصورة إلى Media Storage أو مرجع Media معتمد.

### Recording

`IsRecorded` خيار فقط، ولا يثبت وجود ملف Backend. يؤجل `RecordingId` وكيان التسجيل.

## 12. التوصية النهائية

أوصي بالتصميم التالي:

1. إنشاء `StudyRoom` لبيانات الغرفة ودورة حياتها.
2. إنشاء `StudyRoomParticipant` كسجل تاريخي لكل دخول.
3. تسجيل المضيف داخل Participants بدور `Host` مع إبقاء `HostUserId` في الغرفة.
4. استخدام الأدوار `Host` و`Participant` و`Viewer`.
5. استخدام `LastHeartbeatAtUtc` لاشتقاق الحضور الحالي مستقبلًا.
6. عدم تخزين `ViewerCount` كقيمة موثوقة دائمة.
7. عدم إضافة قيد عالمي يمنع المستخدم من غرف متعددة.
8. عدم إضافة Visibility أو Private/Public أو دعوات.
9. عدم إنشاء `StudyRoomMessage` أو Recording أو Presence entity في هذه الدفعة.
10. عدم تخزين MediaStream أو الفيديو أو Data URLs في قاعدة البيانات.
11. إنهاء الغرفة صراحة بواسطة المضيف، وعدم اعتماد الإنهاء التلقائي قبل قرار مستقل.

## القرار

التصميم مناسب للانتقال إلى مرحلة تنفيذ مستقلة بعد الموافقة، بشرط اعتماد القرارين التاليين:

1. تسجيل المضيف كسجل `StudyRoomParticipant` بدور `Host`.
2. اعتماد Participant كسجل تاريخي مع اشتقاق الحضور الحالي من `LastHeartbeatAtUtc`، بدل تخزين الحضور الحالي فقط.

لم يتم تعديل أي ملف أو إنشاء Migration أو تحديث قاعدة البيانات في هذه المرحلة.
