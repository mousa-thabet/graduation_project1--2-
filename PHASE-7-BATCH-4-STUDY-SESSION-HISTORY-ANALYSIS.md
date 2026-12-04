# المرحلة السابعة — الدفعة الرابعة
## تحليل Study Session History & Statistics

> هذا التقرير ناتج عن فحص قراءة فقط. لم يتم تعديل Frontend أو Backend، ولم يتم إنشاء كيانات أو Configurations أو Migration، ولم يتم تنفيذ Database Update أو Build.

## الملخص التنفيذي

- Frontend الحالي لا يعرض سجلًا تفصيليًا لجلسات الدراسة.
- صفحة `/study/history` الموجودة ليست سجل جلسات؛ هي سجل اجتماعي للمحفوظات والإعجابات والتعليقات والبثوث المسجلة التي أعجب بها المستخدم.
- إحصائيات الدراسة الحالية تُحفظ محليًا في `localStorage` على شكل تجميع يومي فقط:
  - دقائق كل يوم.
  - عدد الجولات كل يوم.
- لا يوجد في Frontend معرف جلسة دائم، أو سجل مقاطع، أو حالات محفوظة مثل Completed/Skipped/Interrupted.
- `StudySession` و`StudySessionSegment` الحاليان يغطيان أساسًا البيانات اللازمة لتخزين تاريخ الجلسات التفصيلي واشتقاق الإحصائيات، بشرط أن تُنشئ Service مستقبلية سجلات صحيحة للمقاطع وتطبق قواعد الحالة والزمن.
- لا توجد حاجة مثبتة إلى `StudyDailyStat` في هذه المرحلة؛ يمكن اشتقاق اليوم والأسبوع وStreak من المقاطع أو الجلسات المكتملة.
- الفجوة المهمة الفعلية هي المنطقة الزمنية: Frontend ينسب اليوم حسب المنطقة المحلية للمتصفح، بينما Backend يخزن UTC ولا يحتوي حاليًا على timezone للمستخدم أو للجلسة.

## 1. الملفات التي تم فحصها

### Frontend

- `graduation_project_frontend/graduation_project1/src/hooks/useSessionStats.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useStudySession.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useSessionTimer.js`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Session/Session.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Session/SessionScene/SessionScene.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Session/SessionPlanner/SessionPlanner.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/History/History.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Profile/Profile.jsx`
- `graduation_project_frontend/graduation_project1/src/layouts/StudyLayout/StudyLayout.jsx`
- `graduation_project_frontend/graduation_project1/src/layouts/StudyLayout/SessionWidget/SessionWidget.jsx`
- `graduation_project_frontend/graduation_project1/src/hooks/useNow.js`
- `graduation_project_frontend/graduation_project1/src/App.jsx`

### Backend

- `graduation_project_backend/Models/Study/StudySession.cs`
- `graduation_project_backend/Models/Study/StudySessionSegment.cs`
- `graduation_project_backend/Models/Study/StudySessionStatus.cs`
- `graduation_project_backend/Models/Study/StudySegmentKind.cs`
- `graduation_project_backend/Models/Study/StudySegmentCompletionState.cs`
- `graduation_project_backend/Data/Configurations/StudySessionConfiguration.cs`
- `graduation_project_backend/Data/Configurations/StudySessionSegmentConfiguration.cs`
- `graduation_project_backend/Models/Study/StudyRoom.cs`
- `graduation_project_backend/Models/Study/StudyRoomParticipant.cs`
- `graduation_project_backend/Models/Study/StudyRoomMessage.cs`
- `graduation_project_backend/Data/Configurations/StudyRoomConfiguration.cs`
- `graduation_project_backend/Data/Configurations/StudyRoomParticipantConfiguration.cs`
- `graduation_project_backend/Data/Configurations/StudyRoomMessageConfiguration.cs`
- `graduation_project_backend/Data/ApplicationDbContext.cs`

## 2. السلوك الفعلي في Frontend

### 2.1 إنشاء الجلسة وتشغيلها

`StudyLayout.jsx` يستدعي `useStudySession` مرة واحدة داخل التخطيط، لذلك تبقى الجلسة والمؤقت والإحصائيات في الذاكرة أثناء التنقل بين صفحات قسم الدراسة.

`useStudySession.js` يدير:

- تفضيلات الجلسة.
- المؤقت.
- الأصوات.
- الإحصائيات.
- دقائق الجلسة الحالية منذ آخر reset.
- آخر جولة انتهت لعرض رسالة النجاح.

تفضيلات الجلسة نفسها تحفظ في `localStorage` تحت:

```text
areatk-session
```

وتحتوي، حسب الكود الحالي، على:

- `sceneId`.
- `goal`.
- `taskId`.

هذه ليست سجلات جلسات تاريخية.

### 2.2 خطة الجلسة

`useSessionTimer.js` يحفظ خطة المؤقت في `localStorage` تحت:

```text
areatk-session-plan
```

كل Segment في الخطة المحلية يحتوي:

- `id` محلي.
- `kind`: `study` أو `break`.
- `minutes`.
- `sounds`.

الخطة قابلة للتعديل أثناء المؤقت، ويمكن تكرارها أو إنهاؤها عند عدم التكرار.

`SessionPlanner.jsx` يفرض في الواجهة:

- الحد الأدنى للمقطع: 5 دقائق.
- الحد الأقصى للمقطع: 180 دقيقة.
- حد أقصى للعرض/التخطيط: 8 مقاطع.
- لا يمكن حذف آخر مقطع دراسة.

هذه قيود واجهة الخطة، وليست سجلًا تاريخيًا بحد ذاتها.

## 3. هل يوجد سجل جلسات سابق في Frontend؟

### النتيجة

لا يوجد سجل جلسات دراسة تفصيلي.

البيانات المستمرة الوحيدة المرتبطة بالإحصائيات هي كائن الأيام في `useSessionStats.js`، مثل:

```javascript
{
  "2026-11-07": {
	"minutes": 25,
	"rounds": 1
  }
}
```

لا يوجد فيه:

- `SessionId`.
- وقت بداية أو نهاية الجلسة.
- الهدف.
- الخطة المستخدمة.
- قائمة المقاطع.
- حالة الجلسة.
- نوع المقطع.
- وقت التنفيذ الفعلي لكل مقطع.
- سبب التوقف.

### صفحة `/study/history`

`History.jsx` تستورد `History` في `App.jsx` تحت المسار `/study/history`، لكنها تعرض تبويبات اجتماعية فقط:

- `saved`: المنشورات المحفوظة.
- `liked`: المنشورات التي أعجب بها المستخدم.
- `comments`: تعليقات المستخدم على المنشورات.
- `streams`: البثوث المسجلة التي أعجب بها المستخدم.

لا تعرض StudySession أو StudySessionSegment ولا دقائق الدراسة السابقة.

لذلك يجب عدم تفسير اسم History على أنه Session History.

## 4. البيانات المعروضة لكل جلسة

لا توجد بطاقة أو قائمة جلسات سابقة في الواجهة الحالية، وبالتالي لا توجد مجموعة حقول معروضة لكل جلسة.

المعروض أثناء الجلسة أو بعد انتهاء جولة هو:

- هدف الجلسة الحالي `goal`.
- المرحلة الحالية: دراسة أو استراحة.
- الوقت المتبقي.
- رقم المرحلة الحالية.
- المرحلة التالية.
- عدد دقائق الجلسة الحالية منذ آخر reset عبر `sessionMinutes`.
- رسالة نجاح بعد انتهاء جولة.
- زر مشاركة الإنجاز.
- إحصائيات اليوم.
- عدد جولات اليوم.
- Streak.
- مخطط آخر 7 أيام.

هذه بيانات شاشة الجلسة والإحصائيات، وليست سجلًا تاريخيًا منفصلًا.

## 5. كيف تُحسب دقائق الدراسة؟

### مصدر الحساب

في `useSessionTimer.js`، عند انتهاء مرحلة من نوع `study`، يحسب المؤقت عدد الدقائق التي دُرست:

- إذا انتهت المرحلة طبيعيًا: تُحسب كامل `segment.minutes`.
- إذا تم تخطيها: تُحسب الدقائق الفعلية السابقة للتخطي باستخدام `Math.floor(skippedSeconds / 60)`.
- إذا كانت الدقائق المحسوبة صفرًا: لا يُستدعى `onStudyEnd`.

ثم يستدعي:

```javascript
onStudyEnd(minutes)
```

وفي `useStudySession.js`:

```javascript
stats.addRound(minutes);
setSessionMinutes((current) => current + minutes);
```

### طبيعة الدقائق

الدقائق أعداد صحيحة؛ الثواني الجزئية تُهمل عند التخطي. لا يتم الاحتفاظ في Frontend بدقة الثواني داخل الإحصائية اليومية.

### الإجمالي

`totalMinutes` هو مجموع `minutes` من جميع مفاتيح الأيام في `areatk-session-stats`.

لا يعتمد على مجموع Session records لأنها غير موجودة في Frontend الحالي.

## 6. كيف تُحسب الجولات المكتملة؟

كل استدعاء ناجح لـ`stats.addRound(minutes)` يزيد `rounds` بمقدار 1.

يحدث ذلك عند انتهاء مرحلة دراسة وبشرط أن تكون الدقائق الفعلية أكبر من صفر، سواء:

- انتهت المرحلة طبيعيًا.
- تم تخطي المرحلة بعد دراسة دقيقة أو أكثر.

إذًا تسمية `rounds` في Frontend تعني عمليًا عدد مراحل الدراسة التي تم احتساب دقائق موجبة لها، وليس بالضرورة عدد الجلسات الكاملة أو عدد مراحل الدراسة المكتملة 100%.

لا يتم احتساب:

- مرحلة break.
- تخطي قبل مرور دقيقة كاملة.
- reset قبل نهاية مرحلة؛ لا توجد عملية تضيف الدقائق التي مضت قبل reset.
- pause وحده.

## 7. الإحصائيات اليومية والأسبوعية

### اليومية

`today` يقرأ اليوم الحالي من `days`، أو يرجع:

```javascript
{ minutes: 0, rounds: 0 }
```

ويعرض في `Session.jsx`:

- دقائق اليوم.
- جولات اليوم.
- Streak.

### الأسبوعية

`week` ينشئ دائمًا سبعة أيام، من الأقدم إلى الأحدث، باستخدام اليوم الحالي ناقص 6 أيام حتى اليوم الحالي.

لكل يوم يعرض:

- التاريخ المحلي للعرض.
- دقائق ذلك اليوم.
- ارتفاع العمود = `day.minutes / weekMax`.

`weekMax` هو أكبر قيمة بين 60 ودقائق الأيام السبعة، ولذلك الحد الأدنى لمقياس الرسم هو 60 دقيقة.

لا يتم تخزين Weekly aggregate مستقل؛ يتم اشتقاقه من daily dictionary.

### إجمالي الحساب

`totalMinutes` يجمع دقائق كل الأيام الموجودة في `days`، ويُستخدم في صفحة Profile كـ`studyMinutes`.

لا يوجد إجمالي جولات تاريخي عام ظاهر في Profile ضمن الكود المفحوص.

## 8. كيف يُحسب Streak؟

الخوارزمية:

1. إذا كان اليوم الحالي يحتوي `minutes > 0`، يبدأ العد من اليوم.
2. إذا لم يدرس المستخدم اليوم، يبدأ العد من أمس.
3. يتحرك للخلف يومًا بعد يوم.
4. يزيد Streak لكل يوم يحتوي `minutes > 0`.
5. يتوقف عند أول يوم غير موجود أو دقائق تساوي صفرًا.

المهم:

- Streak يعتمد على دقائق موجبة، وليس على عدد الجولات.
- دراسة دقيقة واحدة تكفي حسب منطق Frontend لاعتبار اليوم نشطًا.
- لا توجد قاعدة حد أدنى يومية أخرى.
- لا توجد منطقة زمنية مخصصة.
- لا يوجد تخزين لقيمة Streak نفسها؛ تُحسب عند الطلب من الأيام.

## 9. التعامل مع الحالات المختلفة

### Completed / الانتهاء الطبيعي

Frontend لا يملك enum `Completed` للجلسة أو للمقطع. لكنه يضيف الجولة عندما ينتهي مقطع دراسة طبيعيًا.

في Backend المقترح/الحالي توجد:

- `StudySessionStatus.Completed`.
- `StudySegmentCompletionState.Completed`.

وهذا يسمح بتمثيل أدق من Frontend الحالي، بشرط أن تحدد Service مستقبلية متى يكون السجل Completed.

### Skipped / التخطي

في Frontend، `timer.skip()` ينهي المرحلة الحالية فورًا ويحسب الزمن الذي مر قبل التخطي.

إذا كان المقطع دراسة:

- دقائق موجبة: تضاف كجولة.
- أقل من دقيقة: لا تضاف.

Backend يحتوي `StudySegmentCompletionState.Skipped`، وهو مناسب لتمييز التخطي عن الإكمال الطبيعي.

ملاحظة: Frontend الحالي لا يحفظ هذا الفرق في `localStorage`، لكن Backend يستطيع حفظه في `CompletionState`.

### Paused / التوقف المؤقت

`pause()` يغير حالة المؤقت إلى `paused`، ويحافظ على `secondsLeft` لاستكماله لاحقًا.

لا يتم عند pause:

- إضافة جولة.
- إضافة دقائق للإحصائيات.
- حفظ سجل مقطع.

Backend لديه `StudySessionStatus.Paused`، لكنه لا يملك في الكيان الحالي سجل أحداث pause/resume منفصلًا. ويمكن عادة تمثيل الحالة الحالية في الجلسة، بينما تُحفظ مدة العمل الفعلية في Segment عند انتهائه.

### Reset / إعادة الضبط

`reset()` يعيد المؤقت إلى البداية ويصفر:

- `sessionMinutes` في الجلسة الحالية.
- `lastRound` في واجهة الجلسة.

لا توجد عملية Frontend تضيف الزمن المنقضي قبل reset إلى الإحصائيات. لذلك لا يمكن اعتبار reset في الواجهة إكمالًا أو توقفًا محفوظًا.

### Finished / انتهاء الخطة

عند عدم تكرار الخطة ووصول المؤقت إلى نهاية آخر Segment، تصبح حالة المؤقت المحلية `finished`.

هذا ليس نفس `StudySessionStatus.Completed` في Backend بالضرورة؛ ربطهما يحتاج قرار Service:

- هل نهاية الخطة تعني جلسة Completed؟
- أم الجلسة تبقى Running/Paused حتى ينهيها المستخدم؟

### Interrupted / Abandoned

Frontend لا يملك حالات صريحة باسم Interrupted أو Abandoned.

Backend يملك:

- `StudySegmentCompletionState.Interrupted`.
- `StudySessionStatus.Abandoned`.

وهذه حالات مناسبة لتسجيل إغلاق التطبيق أو انقطاع heartbeat أو إنهاء الجلسة قبل اكتمالها، لكنها ليست ناتجة حاليًا عن سجل Frontend دائم.

## 10. المنطقة الزمنية واليوم المنسوبة إليه الدقائق

### Frontend

`useSessionStats.toDayKey` يستخدم:

```javascript
date.toLocaleDateString("en-CA")
```

وبما أنه لا يمرر `timeZone`، فالنتيجة تعتمد على المنطقة الزمنية المحلية للمتصفح/الجهاز.

`addRound` ينشئ مفتاح اليوم وقت انتهاء مرحلة الدراسة، وليس وقت بدايتها:

```javascript
const key = toDayKey(new Date());
```

بالتالي:

- الجلسة التي تبدأ قبل منتصف الليل وتنتهي بعده تُنسب إلى يوم الانتهاء في Frontend.
- جلسة طويلة تعبر منتصف الليل لا تُقسّم تلقائيًا بين يومين.
- لا يوجد حفظ صريح للمنطقة الزمنية أو Offset مع الإحصائية.
- لا يوجد تحويل UTC في هذا المسار.

### Backend الحالي

الكيانات تستخدم أسماء UTC مثل:

- `StartedAtUtc`.
- `EndedAtUtc`.
- `CreatedAtUtc`.
- `LastHeartbeatAtUtc`.

لكن لا توجد خاصية `TimeZoneId` على `ApplicationUser` أو `StudySession` ضمن الملفات المفحوصة.

### التوصية

يجب اعتماد قاعدة واضحة قبل تنفيذ Services:

1. تخزن كل الأوقات الفعلية في Backend كـUTC `DateTime`.
2. يحدد استعلام الإحصائيات المنطقة الزمنية المقصودة.
3. يحول Backend `StartedAtUtc`/`EndedAtUtc` أو وقت إكمال المقطع إلى التاريخ المحلي المطلوب قبل التجميع.
4. لا يعتمد Backend على مفتاح يوم يرسله Frontend دون تحقق.

الأفضل وظيفيًا أن يكون اليوم منسوبًا إلى وقت إكمال/احتساب مقطع الدراسة، لأن ذلك يطابق Frontend الحالي، مع توثيق هذه القاعدة. وإذا تطلب المنتج تقسيم المقطع الذي يعبر منتصف الليل، فهذا قرار مختلف يحتاج تجميعًا بالمدة على حدود الأيام.

## 11. مقارنة Frontend مع Backend الحالي

### StudySession

الكيان الحالي يحتوي:

- `Id`.
- `UserId`.
- `Status`.
- `StartedAtUtc`.
- `EndedAtUtc`.
- `LastHeartbeatAtUtc`.
- `Goal` اختياري.
- `TaskId` اختياري.
- `SceneId` اختياري.
- `RepeatPlan`.
- `PlanSegmentsJson` كسجل Snapshot للخطة.
- `CreatedAtUtc`.
- `UpdatedAtUtc`.
- Navigation إلى المستخدم والمقاطع.

يغطي هذا:

- هوية الجلسة.
- مالك الجلسة.
- دورة الحياة العامة.
- الهدف والمهمة والمشهد.
- الخطة التاريخية.
- وقت البداية والنهاية.
- وجود heartbeat للجلسة النشطة.

### StudySessionSegment

الكيان الحالي يحتوي:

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

يغطي هذا:

- ترتيب المقاطع.
- Study/Break.
- المدة المخططة.
- وقت التنفيذ.
- الزمن الفعلي بالثواني.
- Completed/Skipped/Interrupted/InProgress.
- Snapshot أصوات المقطع.

ومن هذه البيانات يمكن اشتقاق دقائق الدراسة والجولات، مثلًا:

- مجموع `ActualSeconds` للمقاطع `Kind = Study` مع الحالة المعتمدة للإحصاء.
- عدد المقاطع الدراسية التي تحققت فيها قاعدة الجولة.
- الأيام من أوقات UTC بعد تحويلها للمنطقة الزمنية.

### StudyRoom وStudyRoomParticipant وStudyRoomMessage

هذه الكيانات تخص غرف الدراسة والبث والحضور والمحادثة، وليست مصدر إحصائيات جلسة المستخدم الفردية.

- `StudyRoom` يحتوي خطة Focus/Break للغرفة، لكنه لا يمثل جلسة المؤقت الشخصية في `useStudySession`.
- `StudyRoomParticipant` يمثل العضوية والحضور وHeartbeat للغرفة، وليس دقائق دراسة المستخدم الفردية داخل جلسة المؤقت.
- `StudyRoomMessage` يمثل رسائل الغرفة، ولا يدخل في حساب دقائق أو جولات أو Streak.

لا توجد علاقة مطلوبة بين `StudySession` وكيانات Study Room بناءً على Frontend المفحوص.

### ApplicationDbContext

يسجل DbSets لـ:

- `StudySessions`.
- `StudySessionSegments`.
- `StudyRooms`.
- `StudyRoomParticipants`.
- `StudyRoomMessages`.

ويستخدم:

```csharp
builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
```

لذلك تكتشف Configurations تلقائيًا.

## 12. النواقص الفعلية فقط

### 12.1 لا يوجد سجل Frontend دائم للجلسات

هذه فجوة بين Frontend الحالي وهدف Backend التاريخي، وليست بالضرورة فجوة في كيانات Backend؛ Backend صُمم بالفعل ليخزن السجل.

يلزم مستقبلًا ربط المؤقت بخدمات Backend لإنشاء `StudySession` وتسجيل `StudySessionSegment`، لكن ذلك خارج هذه المرحلة.

### 12.2 لا توجد منطقة زمنية محفوظة أو متفق عليها

هذه فجوة تصميمية حقيقية إذا كان المطلوب أن تطابق الإحصائيات اليومية سلوك جهاز المستخدم عند اختلاف المنطقة الزمنية.

لا يلزم إنشاء كيان يومي لهذا السبب وحده. يلزم اختيار مصدر timezone:

- منطقة زمنية محفوظة في ملف المستخدم.
- منطقة زمنية للجلسة وقت إنشائها.
- أو timezone يمرره الاستعلام مع تحقق/سياسة واضحة.

### 12.3 قواعد احتساب الجولة غير ممثلة صراحة في Backend

Backend يملك `ActualSeconds` و`CompletionState`، لكن لا يوجد حقل `CountedAsRound`، وهذا جيد مبدئيًا لأن القيمة يمكن اشتقاقها من القواعد.

لكن يجب اعتماد القاعدة في Service، مثل:

- هل كل Study Segment بـ`ActualSeconds > 0` يعد جولة؟
- هل يجب أن يكون `Completed` فقط؟
- هل `Skipped` بعد دقيقة واحدة يحتسب كما في Frontend؟

لا يوصى بإضافة عداد دائم قبل حسم القاعدة.

### 12.4 عدم وجود دقة كافية لتقسيم الدقائق عبر منتصف الليل

`ActualSeconds` موجود، لكن لا توجد حاجة لكيان جديد إذا كان الحساب سيُنسب كامل المقطع إلى تاريخ الإكمال.

إذا أُريد توزيع الثواني على يومين أو أكثر، يمكن اشتقاق ذلك من `StartedAtUtc` و`EndedAtUtc` وtimezone دون `StudyDailyStat`، لكن يجب تنفيذ خوارزمية حدود الأيام في Service.

### 12.5 حالات دورة الحياة تحتاج Service

الكيانات تحتوي الحالات والقيود، لكنها لا تنفذ وحدها:

- متى تصبح الجلسة Abandoned؟
- متى يصبح المقطع Interrupted؟
- كيف يتعامل النظام مع إغلاق المتصفح؟
- كيف يثبت heartbeat أن الجلسة ما زالت حية؟

هذه فجوات تنفيذية مستقبلية، وليست سببًا لإضافة حقول جديدة الآن.

## 13. هل نحتاج إلى StudyDailyStat؟

### التوصية الحالية: لا

يمكن اشتقاق الإحصائيات من:

- `StudySessionSegment.ActualSeconds`.
- `StudySessionSegment.Kind`.
- `StudySessionSegment.CompletionState`.
- `StudySessionSegment.EndedAtUtc` أو وقت الإكمال المعتمد.
- `StudySession.UserId`.
- timezone المعتمدة.

### متى قد يصبح مفيدًا؟

قد يُدرس لاحقًا إذا ظهرت حاجة مثبتة إلى:

- آلاف أو ملايين المقاطع مع استعلامات إحصائية مكلفة.
- تقارير تاريخية ثابتة بعد تعديل قواعد الحساب.
- snapshots أو materialized aggregates.
- مؤشرات يومية جاهزة للتطبيق على نطاق كبير.

حتى عند الحاجة، يجب معالجة مشكلة التزامن وإعادة البناء وتصحيح البيانات قبل جعله مصدرًا وحيدًا للحقيقة.

## 14. ما يجب تخزينه وما يجب حسابه عند الطلب

### يجب تخزينه

في `StudySession`:

- هوية الجلسة والمستخدم.
- الحالة العامة.
- StartedAtUtc وEndedAtUtc.
- الهدف والمهمة والمشهد عند الحاجة التاريخية.
- RepeatPlan.
- Snapshot الخطة `PlanSegmentsJson`.
- CreatedAtUtc وUpdatedAtUtc.

في `StudySessionSegment`:

- هوية الجلسة.
- الترتيب.
- نوع المقطع.
- PlannedMinutes.
- StartedAtUtc وEndedAtUtc.
- ActualSeconds.
- CompletionState.
- Snapshot الأصوات عند الحاجة التاريخية.
- CreatedAtUtc.

### لا يجب تخزينه حاليًا

- `TotalMinutes` على مستوى الجلسة إذا كان يمكن جمعه من المقاطع.
- `CompletedRounds` كعداد دائم.
- `TodayMinutes`.
- `WeeklyMinutes`.
- `Streak`.
- `StudyDailyStat`.
- `isMine` أو أي حقل عرض.
- قيمة رسم العمود أو `weekMax`.

### يُحسب عند الطلب

- إجمالي الدقائق.
- جولات اليوم أو الفترة.
- إجمالي الجولات.
- آخر 7 أيام.
- Streak.
- النسب والرسوم.
- اليوم المحلي لكل مقطع.
- الأوقات المعروضة للمستخدم.

## 15. الفهارس والقيود الحالية واحتياجاتها

### StudySession

الموجود حاليًا:

- `(UserId, StartedAtUtc)` للاستعلام الزمني للمستخدم.
- `(UserId, Status)` مع filtered index للجلسات Running/Paused.
- فهرس فريد للمستخدم على الجلسات Running/Paused.
- قيود الحالة ودورة الحياة والتاريخ وJSON.

هذه مناسبة مبدئيًا لسجل المستخدم والجلسة النشطة الوحيدة.

### StudySessionSegment

الموجود حاليًا:

- فهرس فريد `(StudySessionId, Sequence)`.
- `(StudySessionId, StartedAtUtc)` للاستعلام الزمني داخل الجلسة.
- قيود Kind وCompletionState وLifecycle وSequence وPlannedMinutes وActualSeconds وDateRange وJSON.

لا يظهر من المتطلبات الحالية فهرس إضافي مؤكد. إذا أصبحت إحصائيات المستخدم عبر المقاطع استعلامًا متكررًا، يمكن دراسة فهرس يبدأ بـ:

```text
(StudySessionId, Kind, CompletionState, EndedAtUtc)
```

لكن لا يوصى بإضافته الآن دون قياس Query Plan وحجم البيانات.

### StudyRoom وStudyRoomParticipant وStudyRoomMessage

تهيئاتها الحالية تغطي الفهارس والقيود الخاصة بالغرفة والحضور والرسائل. لا توجد حاجة إلى تغييرها من أجل Session History Statistics.

## 16. قواعد احتساب مقترحة قبل التنفيذ

يلزم اعتماد قواعد صريحة في Service مستقبلية:

1. **الدقائق:** هل تعرض بالدقائق الصحيحة، أم تُحوّل `ActualSeconds` إلى دقائق مقربة؟
   - مطابقة Frontend الحالي: `floor(ActualSeconds / 60)` عند التخطي، وكامل PlannedMinutes عند الإكمال الطبيعي.
2. **الجولة:** يفضل احتساب Study Segment واحد مرة واحدة إذا اجتاز حدًا أدنى معتمدًا.
3. **Skipped:** يجب تحديد هل التخطي بعد دقائق موجبة يعد جولة كما في Frontend الحالي.
4. **Interrupted:** يفضل عدم احتسابه تلقائيًا كجولة كاملة؛ يمكن احتساب زمنه الفعلي في إجمالي الدقائق فقط إذا قرر المنتج ذلك.
5. **Break:** لا يدخل في دقائق الدراسة أو عدد الجولات.
6. **Paused:** لا يضيف جولة بحد ذاته؛ الزمن الفعلي يظل داخل المقطع عند استكماله أو إغلاقه.
7. **Abandoned session:** لا تُحتسب جلسة مكتملة؛ ويجب تحديد ما إذا كانت المقاطع الدراسية السابقة تبقى ضمن الإحصائيات.
8. **اليوم:** يجب تحديد هل ينسب المقطع إلى وقت انتهائه أو يوزع حسب أجزاء المقطع عبر الأيام.
9. **Streak:** يحدد من الأيام التي تحقق حد الدراسة المعتمد، وليس بالضرورة من وجود أي Segment فقط.
10. **Timezone:** يجب أن تكون المنطقة الزمنية ثابتة ومعلومة أثناء الاستعلام، لا قيمة عشوائية من العميل.

## 17. المخاطر والحالات الخاصة

- جلسة تعبر منتصف الليل.
- تغيير المنطقة الزمنية للمستخدم بين تسجيل الجلسة وقراءة التقرير.
- تغيير التوقيت الصيفي.
- إغلاق المتصفح أو فقد الاتصال قبل إغلاق Segment.
- وجود Segment بحالة `InProgress` قديم.
- تكرار أحداث إنهاء المقطع، مما قد يسبب احتساب الجولة مرتين إن لم تستخدم Service idempotency.
- تعديل خطة المؤقت أثناء التشغيل؛ لذلك أهمية `PlanSegmentsJson` وSnapshot المقاطع.
- تخطي مقطع بعد أقل من دقيقة.
- إيقاف reset قبل إكمال المقطع؛ Frontend الحالي يفقد زمنه من الإحصاء.
- اختلاف قاعدة حساب الدقائق بين Frontend وBackend بعد الانتقال إلى التخزين الدائم.
- الحساب المباشر من المقاطع قد يصبح مكلفًا مع نمو البيانات، لكن لا يوجد دليل حالي يبرر daily aggregate.

## 18. القرارات المطلوبة قبل اعتماد التنفيذ المستقبلي

1. هل اليوم الإحصائي يعتمد على timezone محفوظة للمستخدم أم timezone ثابتة للجلسة؟
2. هل ينسب المقطع كاملًا إلى يوم نهايته أم يوزع عبر حدود منتصف الليل؟
3. هل `Skipped` بعد دقيقة موجبة يحسب جولة؟
4. هل `Interrupted` يدخل في دقائق الدراسة أم يستبعد بالكامل؟
5. هل المقاطع السابقة لجلسة `Abandoned` تدخل في الإحصائيات؟
6. ما الحد الأدنى للدقائق الذي يجعل اليوم نشطًا في Streak؟
7. هل نهاية الخطة غير المتكررة تعني `StudySession.Completed` تلقائيًا؟
8. هل ينبغي أن يكون سجل `/study/history` المستقبلي منفصلًا عن صفحة History الاجتماعية الحالية؟
9. هل يلزم عرض تفاصيل الهدف والخطة والمقاطع للمستخدم، أم تكفي إحصائيات مجمعة؟
10. هل سيتم دعم تغيير timezone مع الحفاظ على نتائج تاريخية ثابتة؟

## الخلاصة

السلوك الحالي في Frontend هو تجميع يومي محلي، وليس Session History حقيقيًا. يعرض التطبيق إحصائيات اليوم وآخر 7 أيام وStreak والإجمالي، لكنه لا يحتفظ بجلسات أو مقاطع تاريخية.

كيانات Backend الحالية `StudySession` و`StudySessionSegment` مناسبة كأساس لتاريخ الجلسات، وتحتوي بيانات أغنى من Frontend الحالي: الحالة، الخطة التاريخية، المقاطع، الزمن الفعلي، وحالات Completed/Skipped/Interrupted.

لا توجد حاجة مثبتة إلى إنشاء كيان جديد أو `StudyDailyStat` الآن. التوصية هي:

- الاحتفاظ بالمقاطع كبيانات المصدر.
- اشتقاق الإحصائيات عند الطلب.
- توحيد قواعد احتساب الجولة والدقائق والحالات.
- اعتماد timezone واضحة وتحويل UTC في طبقة الاستعلام/الخدمة.
- فصل سجل جلسات الدراسة المستقبلي عن صفحة History الاجتماعية الحالية.
