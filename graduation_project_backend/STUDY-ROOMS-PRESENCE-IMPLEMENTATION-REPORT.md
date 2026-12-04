# تقرير تنفيذ المرحلة السابعة — الدفعة الثانية
## Study Rooms & Presence

## نطاق التنفيذ

تم تنفيذ تصميم قاعدة البيانات الخاص بغرف الدراسة والمشاركين والحضور ضمن Backend فقط.

لم يتم:

- تعديل Frontend.
- إنشاء Services أو Interfaces أو Controllers أو DTOs.
- تنفيذ SignalR أو WebRTC أو SFU.
- إنشاء نظام رسائل أو تسجيل فيديو أو رفع ملفات.
- تخزين MediaStream أو الفيديو أو الصور داخل SQL Server.
- إنشاء Migration.
- تنفيذ Database Update.
- تنفيذ Commit أو Push.

## الملفات التي أُنشئت

### Models وEnums

- `graduation_project_backend/Models/Study/StudyRoom.cs`
- `graduation_project_backend/Models/Study/StudyRoomParticipant.cs`
- `graduation_project_backend/Models/Study/StudyRoomStatus.cs`
- `graduation_project_backend/Models/Study/StudyRoomParticipantRole.cs`

### EF Core Configurations

- `graduation_project_backend/Data/Configurations/StudyRoomConfiguration.cs`
- `graduation_project_backend/Data/Configurations/StudyRoomParticipantConfiguration.cs`

## الملفات التي عُدّلت

- `graduation_project_backend/Data/ApplicationDbContext.cs`

تمت إضافة DbSets:

```csharp
public DbSet<StudyRoom> StudyRooms => Set<StudyRoom>();
public DbSet<StudyRoomParticipant> StudyRoomParticipants => Set<StudyRoomParticipant>();
```

وتستمر التهيئات في التطبيق تلقائيًا عبر:

```csharp
builder.ApplyConfigurationsFromAssembly(
	typeof(ApplicationDbContext).Assembly);
```

## StudyRoom

تم إنشاء الكيان بالحقول التالية:

- `Id: Guid`
- `HostUserId: Guid`
- `Title: string`، مطلوب، بحد أقصى 80 حرفًا
- `StartedAtUtc: DateTime`
- `EndedAtUtc: DateTime?`
- `FocusMinutes: int`
- `BreakMinutes: int`
- `IsRecorded: bool`
- `Status: StudyRoomStatus`
- `CreatedAtUtc: DateTime`
- `UpdatedAtUtc: DateTime?`

تمت إضافة Navigation Properties إلى:

- `ApplicationUser` عبر `HostUser`.
- مجموعة المشاركين عبر `Participants`.

لا يحتوي الكيان على:

- `ViewerCount`.
- `ParticipantsCount`.
- `MediaStream`.
- `RecordingId`.
- بيانات واجهة مثل `isMine`.

## StudyRoomStatus

```csharp
public enum StudyRoomStatus
{
	Live = 1,
	Ended = 2
}
```

يتم تخزين الـ Enum كنص باستخدام `HasConversion<string>()`.

## StudyRoomParticipant

تم إنشاء الكيان بالحقول التالية:

- `Id: Guid`
- `StudyRoomId: Guid`
- `UserId: Guid`
- `Role: StudyRoomParticipantRole`
- `JoinedAtUtc: DateTime`
- `LeftAtUtc: DateTime?`
- `LastHeartbeatAtUtc: DateTime`
- `IsCameraEnabled: bool`
- `IsMicrophoneEnabled: bool`
- `CreatedAtUtc: DateTime`

`LastHeartbeatAtUtc` مطلوب وغير قابل لـ `null`، وتكون قيمته الابتدائية عند الانضمام مساوية لـ `JoinedAtUtc` وفق قواعد الخدمة المستقبلية.

تمت إضافة Navigation Properties إلى:

- `StudyRoom` عبر `StudyRoom`.
- `ApplicationUser` عبر `User`.

## StudyRoomParticipantRole

```csharp
public enum StudyRoomParticipantRole
{
	Host = 1,
	Participant = 2,
	Viewer = 3
}
```

يتم تخزين الـ Enum كنص باستخدام `HasConversion<string>()`.

## العلاقات وDeleteBehavior

### ApplicationUser إلى StudyRoom

- المفتاح الأجنبي: `HostUserId`.
- `DeleteBehavior.Restrict`.
- لا يتم حذف الغرف تلقائيًا عند حذف المستخدم.

### StudyRoom إلى StudyRoomParticipant

- علاقة واحد إلى متعدد.
- `DeleteBehavior.Cascade`.
- سجلات المشاركين تابعة للغرفة من ناحية العلاقة، مع بقاء الحذف الفعلي للغرف قرارًا خدميًا مستقبلًا.

### ApplicationUser إلى StudyRoomParticipant

- المفتاح الأجنبي: `UserId`.
- `DeleteBehavior.Restrict`.
- لا يتم حذف السجلات التاريخية تلقائيًا عند حذف المستخدم.

## Check Constraints — StudyRoom

تمت إضافة القيود التالية في `StudyRoomConfiguration`:

### الحالة

```sql
[Status] IN ('Live', 'Ended')
```

### العنوان

```sql
LEN(LTRIM(RTRIM([Title]))) > 0
```

بالإضافة إلى `HasMaxLength(80)` و`IsRequired()`.

### النطاق الزمني

```sql
[EndedAtUtc] IS NULL OR [EndedAtUtc] >= [StartedAtUtc]
```

### دورة حياة الغرفة

```sql
([Status] = 'Live' AND [EndedAtUtc] IS NULL) OR
([Status] = 'Ended' AND [EndedAtUtc] IS NOT NULL)
```

### خطط التركيز والاستراحة

تم فرض الخطط الثلاث المعتمدة فقط:

```sql
([FocusMinutes] = 25 AND [BreakMinutes] = 5) OR
([FocusMinutes] = 50 AND [BreakMinutes] = 10) OR
([FocusMinutes] = 90 AND [BreakMinutes] = 15)
```

## Check Constraints — StudyRoomParticipant

تمت إضافة القيود التالية في `StudyRoomParticipantConfiguration`:

### الدور

```sql
[Role] IN ('Host', 'Participant', 'Viewer')
```

### وقت المغادرة

```sql
[LeftAtUtc] IS NULL OR [LeftAtUtc] >= [JoinedAtUtc]
```

### Heartbeat

```sql
[LastHeartbeatAtUtc] >= [JoinedAtUtc]
```

## الفهارس — StudyRoom

تمت إضافة:

### الغرف الحية

```sql
(Status, StartedAtUtc)
WHERE [Status] = 'Live'
```

### غرف المضيف

```sql
(HostUserId, StartedAtUtc)
```

## الفهارس — StudyRoomParticipant

### منع المشاركة النشطة المكررة

تمت إضافة فهرس فريد مفلتر:

```sql
(StudyRoomId, UserId)
WHERE [LeftAtUtc] IS NULL
```

يسمح ذلك بسجلات تاريخية متعددة بعد المغادرة، ويمنع وجود أكثر من مشاركة نشطة للمستخدم نفسه داخل الغرفة نفسها.

### فهارس إضافية

```sql
(StudyRoomId, Role)
```

```sql
(UserId, JoinedAtUtc)
```

```sql
(StudyRoomId, LastHeartbeatAtUtc)
```

لم تتم إضافة فهرس فريد عالمي على `UserId`؛ إذ يمكن للمستخدم المشاركة في غرف مختلفة.

## قواعد التنفيذ المؤجلة إلى Services

لم يتم تنفيذ Services، لكن التصميم يدعم القواعد التالية مستقبلًا:

1. إنشاء الغرفة وسجل المضيف بدور `Host` داخل Transaction واحدة.
2. مطابقة سجل `Host` مع `StudyRoom.HostUserId`.
3. منع المستخدم العادي من إنشاء سجل بدور `Host`.
4. تسجيل `JoinedAtUtc` و`LastHeartbeatAtUtc` بقيمة UTC الحالية عند الانضمام.
5. فحص Heartbeat القديم قبل إنشاء مشاركة نشطة جديدة.
6. إغلاق السجل القديم بتعيين `LeftAtUtc` عند تجاوز Presence Timeout.
7. إنشاء سجل تاريخي جديد عند إعادة الانضمام.
8. عدم حذف سجلات المشاركين عند المغادرة.
9. إغلاق جميع المشاركات النشطة عند انتهاء الغرفة، بما فيها مشاركة المضيف.
10. تحويل `Viewer` إلى `Participant` عند تفعيل الكاميرا أو الميكروفون.
11. إعادة `Participant` إلى `Viewer` عند إيقاف الجهازين.
12. إبقاء المضيف بدور `Host` بغض النظر عن حالة الكاميرا والميكروفون.
13. تنفيذ Heartbeat وPresence Timeout مستقبلًا عبر Services أو SignalR.

## التحقق من النطاق

تم الالتزام بالنطاق المطلوب:

- Models الخاصة بالغرف والمشاركين فقط.
- Enums اللازمة فقط.
- Configurations الخاصة بالكيانات الجديدة فقط.
- DbSets المطلوبة فقط.
- لم تتم إضافة رسائل أو تسجيلات أو Presence entity مستقل.
- لم تتم إضافة عدادات حضور دائمة.
- لم تتم إضافة خصائص واجهة المستخدم.

## نتيجة Build

تم تنفيذ الأمر التالي من مجلد Backend:

```powershell
dotnet build graduation_project_backend.csproj --no-restore
```

النتيجة:

```text
Build succeeded
Target framework: net10.0
```

لم تظهر أخطاء أو تحذيرات مرتبطة بتغييرات هذه الدفعة.

## التأكيد النهائي

- تم إنشاء ملفات Study Rooms وPresence المطلوبة.
- تم تعديل `ApplicationDbContext` لإضافة DbSets فقط.
- لم يتم تعديل Frontend.
- لم يتم إنشاء Services أو Controllers أو DTOs.
- لم يتم تنفيذ SignalR أو WebRTC أو SFU.
- لم يتم إنشاء نظام رسائل.
- لم يتم إنشاء نظام تسجيل أو رفع ملفات.
- لم يتم إنشاء Migration.
- لم يتم تنفيذ Database Update.
- لم يتم تنفيذ Commit أو Push.
