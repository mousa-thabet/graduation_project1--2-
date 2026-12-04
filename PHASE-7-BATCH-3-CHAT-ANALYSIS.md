# المرحلة السابعة — الدفعة الثالثة
## تحليل Study Room Chat & Messaging

> هذه مرحلة فحص وتحليل وتصميم فقط.
> لم يتم إنشاء أو تعديل أي كيان Backend أو Configuration أو DbSet، ولم يتم تعديل Frontend أو تنفيذ Build أو Migration أو Database Update أو Commit أو Push.

## 1. الملفات التي تم فحصها

### Frontend

- `graduation_project_frontend/graduation_project1/src/hooks/useStreams.js`
- `graduation_project_frontend/graduation_project1/src/hooks/useStudySession.js`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Streams/StreamRoom/RoomChat.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Streams/StreamRoom/StreamRoom.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Streams/StreamCard/StreamCard.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Streams/Streams.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Study/Streams/GoLiveDialog/GoLiveDialog.jsx`
- `graduation_project_frontend/graduation_project1/src/data/studyRooms.js`
- `graduation_project_frontend/graduation_project1/src/utils/streams.js`
- `graduation_project_frontend/graduation_project1/src/pages/Community/CommunityLive/CommunityLive.jsx`
- `graduation_project_frontend/graduation_project1/src/pages/Community/CommunityLive/liveUtils.js`
- `graduation_project_frontend/graduation_project1/src/pages/Community/CommunityComposer/CommunityComposer.jsx`
- `graduation_project_frontend/graduation_project1/src/data/communityLive.js`
- `graduation_project_frontend/graduation_project1/src/layouts/StudyLayout/StudyLayout.jsx`
- `graduation_project_frontend/graduation_project1/src/layouts/StudyLayout/LiveWidget/LiveWidget.jsx`

### Backend

- `graduation_project_backend/Models/Study/StudyRoom.cs`
- `graduation_project_backend/Models/Study/StudyRoomParticipant.cs`
- `graduation_project_backend/Models/User/ApplicationUser.cs`
- `graduation_project_backend/Data/ApplicationDbContext.cs`
- `graduation_project_backend/Data/Configurations/StudyRoomConfiguration.cs`
- `graduation_project_backend/Data/Configurations/StudyRoomParticipantConfiguration.cs`
- `graduation_project_backend/Models/Content/Comment.cs`
- `graduation_project_backend/Data/Configurations/CommentConfiguration.cs`
- `graduation_project_backend/Models/Content/CommentLike.cs`
- `graduation_project_backend/Data/Configurations/CommentLikeConfiguration.cs`

## 2. السلوك الفعلي لإرسال الرسائل

### Study Room Chat

المستخدم يكتب الرسالة في `RoomChat.jsx` داخل input نصي، ثم يرسلها عبر form submit.

السلوك الفعلي:

```javascript
if (!isOpen || text.trim() === "") return;
onSend(text.trim());
```

المراجع:

- `RoomChat.jsx:24-30`
- `RoomChat.jsx:61-77`

الرسالة:

- نص فقط.
- لا توجد مرفقات.
- لا توجد روابط أو نوع خاص للرسالة في النموذج.
- الحد الأقصى 200 حرف عبر `maxLength`.
- الرسالة الفارغة أو المكونة من مسافات لا تُرسل.
- زر الإرسال وinput معطلان عندما تكون المحادثة مغلقة.

يتم إرسال الرسالة إلى:

```javascript
streams.sendMessage(text, profile.me)
```

المراجع:

- `StreamRoom.jsx:409-415`
- `useStreams.js:254-261`

### Community Live Chat

يوجد مكوّن `LiveChat` مستقل داخل `CommunityLive.jsx`.

السلوك:

- نص فقط.
- حد أقصى 200 حرف.
- يمنع إرسال النص الفارغ بعد `trim()`.
- لا توجد مرفقات أو أنواع رسائل أخرى.
- المحادثة مفتوحة أثناء البث، ولا يوجد قفل مرتبط بمرحلة Focus/Break.

المراجع:

- `CommunityLive.jsx:62-113`
- `CommunityLive.jsx:269-272`

## 3. بنية الرسالة وحقولها

### Study Room

الرسالة المنشأة في `useStreams.sendMessage` هي:

```javascript
{
  id: crypto.randomUUID(),
  author: me,
  text,
  createdAt: Date.now(),
  isMine: true
}
```

المراجع:

- `useStreams.js:256-260`

الرسائل الواردة المحاكية تحتوي على:

```javascript
{
  id: crypto.randomUUID(),
  author,
  text,
  createdAt: Date.now()
}
```

المراجع:

- `useStreams.js:264-272`

### تفسير الحقول

- `id`: معرف محلي عشوائي، وليس دليلًا على معرف Backend.
- `author`: كائن عرض يحتوي بيانات المستخدم اللازمة للواجهة، وليس علاقة قاعدة بيانات مثبتة.
- `text`: نص الرسالة.
- `createdAt`: وقت محلي بصيغة timestamp في JavaScript.
- `isMine`: خاص بالواجهة فقط، ولا يجب تخزينه.

لا يوجد في Frontend:

- `MessageType`.
- `ReplyToMessageId`.
- `AttachmentId`.
- `EditedAt`.
- `DeletedAt`.
- `ModerationState`.
- `ReadAt`.

### التوصية

إذا تم اعتماد Backend لاحقًا، يكفي مبدئيًا كيان رسالة نصية يحتوي على:

- `Id: Guid`.
- `StudyRoomId: Guid`.
- `AuthorId: Guid`.
- `Text: string`، مطلوب وبحد أقصى 200 حرف.
- `CreatedAtUtc: DateTime`، مطلوب.

ولا تتم إضافة حقول واجهة مثل `isMine` أو كائن author كامل أو عدادات.

## 4. استقبال الرسائل وعرضها وترتيبها

### Study Room

الرسائل الواردة حاليًا لا تصل من Backend أو WebSocket.

في `StreamRoom.jsx`، عندما تكون المرحلة `break`، يتم تشغيل مؤقت كل 6 ثوانٍ:

```javascript
const interval = setInterval(() => streams.receiveMessage(room.id), DEMO_MESSAGE_EVERY);
```

المراجع:

- `StreamRoom.jsx:108-115`
- `StreamRoom.jsx:20-23`

`receiveMessage` يختار عشوائيًا:

- شخصًا من المشاركين.
- أو المضيف إذا لم يوجد مشاركون.
- نصًا من `DEMO_MESSAGES`.

ثم يضيف الرسالة إلى نهاية القائمة.

### الترتيب

الترتيب الحالي هو ترتيب الإضافة إلى المصفوفة، وهو عمليًا ترتيب وصول محلي.

لا توجد عملية sort واضحة حسب `createdAt`.

### العرض

`RoomChat.jsx` يعرض:

- اسم صاحب الرسالة.
- Avatar.
- نص الرسالة.
- تمييزًا بصريًا للرسائل التي تحتوي `isMine`.

يتم النزول إلى آخر القائمة عند تغير عدد الرسائل.

المراجع:

- `RoomChat.jsx:18-22`
- `RoomChat.jsx:33-47`

### الحد الأقصى

`useStreams.receiveMessage` يحتفظ بآخر 50 رسالة فقط:

```javascript
[...room.messages, message].slice(-50)
```

المراجع:

- `useStreams.js:271-273`

رسائل المستخدم المحلي المرسلة عبر `sendMessage` لا تستخدم `slice(-50)` داخل الدالة نفسها، لذلك قد تتجاوز القائمة 50 رسالة إذا أرسل المستخدم عدة رسائل دون استقبال رسالة Mock لاحقة.

هذه ملاحظة سلوكية مهمة وليست ضمانًا لتخزين دائم.

### Community Live

`CommunityLive.LiveChat` يحتفظ بآخر 60 رسالة:

```javascript
setMessages((current) => [...current, message].slice(-MAX_MESSAGES))
```

المراجع:

- `CommunityLive.jsx:27-30`
- `CommunityLive.jsx:214-218`
- `CommunityLive.jsx:269-272`

## 5. صلاحيات Host وViewer وParticipant

### Study Room Host

المثبت في الكود:

- يستطيع إرسال الرسائل عندما تكون المحادثة مفتوحة في الاستراحة.
- يستطيع رؤية الرسائل.
- يستطيع إنهاء البث.

لا يوجد:

- حذف رسالة.
- تعديل رسالة.
- حذف رسالة لمستخدم آخر.
- كتم الرسائل.
- حظر صاحب رسالة.
- إبلاغ عن رسالة محددة.

### Study Room Viewer

المثبت في الكود:

- يستطيع إرسال الرسائل عندما تكون المحادثة مفتوحة في الاستراحة.
- يستطيع رؤية الرسائل.
- لا يرسل الرسائل أثناء التركيز لأن input معطل.

### Study Room Participant

المشاركون في Frontend عناصر داخل `room.participants`، لكن لا توجد لهم واجهة مختلفة لصلاحيات الدردشة.

عمليًا لا يوجد في الكود تمييز صلاحيات الرسائل بين Participant وViewer؛ كلاهما يستخدم نفس `RoomChat` و`sendMessage`.

### غير موجود

لم يجد الفحص:

- حذف أو تعديل الرسائل.
- إبلاغ رسالة بعينها.
- حظر أو كتم المستخدمين أو الرسائل.
- رسائل خاصة بين المستخدمين.
- صلاحية Host إضافية في الدردشة سوى كونه عضوًا ومضيفًا للغرفة.

## 6. قيود إرسال الرسائل أثناء التركيز والاستراحة

### Study Room

المحادثة تفتح أثناء `break` فقط:

```javascript
isOpen={timer.phase === "break"}
```

المراجع:

- `StreamRoom.jsx:410-415`

أثناء Focus:

- input معطل.
- زر الإرسال معطل.
- تظهر رسالة قفل ووقت متبقٍ حتى تفتح المحادثة.
- لا يستطيع Host أو Viewer أو Participant الإرسال من خلال الواجهة.

أثناء Break:

- يسمح للجميع بالإرسال من خلال المكوّن نفسه.
- لا توجد صلاحية مختلفة للمضيف.

### الرسائل الواردة المحاكية

`receiveMessage` لا يعمل إلا عندما تكون مرحلة الغرفة `break` بسبب شرط الـ effect.

هذا قيد محاكاة Frontend، ويجب على Service مستقبلية إعادة فرضه من Backend إذا كان قرار المنتج أن يمنع الإرسال أثناء Focus.

### Community Live

لا يوجد Focus/Break في Community Live، لذلك الدردشة مفتوحة أثناء البث.

## 7. دورة حياة الرسائل والاحتفاظ بها

### Study Room

الرسائل محفوظة داخل:

```javascript
room.messages
```

وهذا جزء من React state داخل `useStreams` فقط.

لا يتم حفظ الرسائل في:

- `localStorage`.
- IndexedDB.
- Backend.
- ملف تسجيل.

عند إعادة تحميل الصفحة أو فقدان state تختفي الرسائل.

عند مغادرة المستخدم:

- لا يوجد حذف مباشر للرسائل.
- لكن الحالة المحلية للغرفة قد لا تستمر حسب دورة حياة التطبيق.

عند انتهاء المضيف للبث:

```javascript
setRooms((current) => current.filter((item) => item.id !== room.id));
```

المراجع:

- `useStreams.js:211-218`

فتختفي الغرفة ورسائلها من الحالة المحلية.

لا يوجد دليل Frontend على الاحتفاظ برسائل الغرفة بعد انتهاء البث.

### Pagination والتحميل التدريجي

لا توجد:

- Pagination.
- Cursor.
- Infinite scroll.
- تحميل تاريخي.
- طلب رسائل قديمة.

### منع التكرار

لا توجد آلية تحقق من تكرار الرسائل.

المعرف العشوائي المحلي يجعل احتمال التكرار منخفضًا في المحاكاة، لكنه ليس آلية idempotency أو deduplication Backend.

### الإرسال والفشل

لا يوجد:

- مؤشر إرسال.
- حالة Pending.
- حالة Failed.
- Retry.
- ACK من الخادم.
- معالجة فشل الشبكة.

## 8. التفاعلات Reactions وسلوكها

### الأنواع

القيم الحالية:

```javascript
["👏", "🔥", "💪", "❤️", "☕"]
```

المراجع:

- `studyRooms.js:129-130`

### العلاقة بالرسائل

التفاعلات ليست مرتبطة برسائل.

يتم عرضها فوق الفيديو داخل الغرفة:

```javascript
<div className="room-reactions">
```

المراجع:

- `StreamRoom.jsx:296-303`

### الإرسال

عند ضغط المستخدم على تفاعل:

```javascript
addReaction(emoji)
```

وتنشأ بنية محلية:

```javascript
{
  id,
  emoji,
  x
}
```

حيث `x` موضع عشوائي للعرض.

المراجع:

- `StreamRoom.jsx:118-121`
- `StreamRoom.jsx:357-363`

### المدة والتخزين

التفاعل يختفي بعد 2200ms:

```javascript
setTimeout(..., REACTION_TIME)
```

ولا يتم:

- حفظه في React state دائم للغرفة.
- حفظه في localStorage.
- حفظه في IndexedDB.
- إرساله إلى Backend.
- ربطه بالمستخدم.
- ربطه برسالة.
- احتساب عداد دائم له.

### التفاعلات المحاكية

كل 4500ms يتم إنشاء تفاعل عشوائي من قائمة `REACTIONS`، بغض النظر عن مستخدم محدد:

```javascript
addReaction(REACTIONS[Math.floor(Math.random() * REACTIONS.length)])
```

المراجع:

- `StreamRoom.jsx:124-132`

### التوصية

لا يُقترح إنشاء Reaction entity في هذه الدفعة؛ لا يوجد سلوك تخزين دائم أو علاقة برسالة أو مستخدم مثبتة في Frontend.

إذا تطلب المنتج لاحقًا احتساب التفاعلات أو تحليلها، يمكن تصميم كيان مستقل مرتبط بالغرفة والمستخدم ونوع التفاعل، لكن ذلك قرار لاحق.

## 9. الفرق بين Study Room Chat وCommunity Live Chat

| الجانب | Study Room Chat | Community Live Chat |
|---|---|---|
| المكون | `RoomChat.jsx` | `LiveChat` داخل `CommunityLive.jsx` |
| المصدر | `useStreams` | state محلي داخل `CommunityLive` |
| الحد الأقصى | 200 حرف | 200 حرف |
| فتح الدردشة | Break فقط | مفتوحة أثناء البث |
| Mock messages | `DEMO_MESSAGES` | `LIVE_CHAT_MESSAGES` |
| الحد المحلي | آخر 50 تقريبًا في receiveMessage | آخر 60 |
| التخزين | لا يوجد | لا يوجد |
| الرسائل الخاصة | غير موجودة | غير موجودة |
| حذف/تعديل | غير موجود | غير موجود |
| SignalR/WebSocket | غير موجود | غير موجود |
| ارتباط الغرفة | Study Stream room | Community post live room |

### هل يمكن مشاركة كيان مستقبلًا؟

يمكن تقنيًا إنشاء نموذج عام للمحادثات مستقبلًا، لكن الكود الحالي لا يثبت أن Community Live وStudy Room لهما نفس دورة الحياة أو نفس الصلاحيات.

التوصية الحالية:

- تصميم `StudyRoomMessage` خاص بغرف الدراسة.
- عدم ربطه بـ `Post` أو استخدام `Comment` الموجود.
- تأجيل أي تجريد عام حتى تتضح متطلبات Community Live الدائمة.

## 10. ما هو حقيقي وما هو Mock

### حقيقي محليًا

- إدخال النص في React state.
- التحقق المحلي من الفراغ والطول.
- إضافة رسالة المستخدم إلى مصفوفة محلية.
- عرض الرسائل والتمرير إلى آخر القائمة.
- حساب مرحلة Focus/Break من وقت الغرفة.
- ظهور التفاعل بصريًا مؤقتًا.

### Mock أو محاكاة

- الرسائل الواردة من المستخدمين الآخرين.
- `DEMO_MESSAGES`.
- `LIVE_CHAT_MESSAGES`.
- اختيار مؤلف الرسالة عشوائيًا.
- التفاعلات العشوائية.
- وصول الرسائل عبر مؤقت.
- انتقال الرسائل بين مستخدمين مختلفين.
- عدادات أو حضور مستخدمين آخرين.

### غير موجود حاليًا

- Backend persistence.
- WebSocket أو SignalR.
- ACK أو Retry.
- Moderation حقيقية.
- تاريخ رسائل بعد انتهاء الغرفة.

## 11. تصميم Backend المقترح

### الكيان المقترح: `StudyRoomMessage`

لا يوجد كيان منفذ حاليًا. التصميم المقترح مبدئي فقط:

| الحقل | النوع | Required | الملاحظات |
|---|---|---:|---|
| `Id` | `Guid` | نعم | المفتاح الأساسي |
| `StudyRoomId` | `Guid` | نعم | الغرفة |
| `AuthorId` | `Guid` | نعم | كاتب الرسالة |
| `Text` | `string` | نعم | نص الرسالة بحد أقصى 200 حرف |
| `CreatedAtUtc` | `DateTime` | نعم | وقت الإنشاء UTC |

### لا يُقترح حاليًا

- `MessageType`، لأنه لا يوجد أكثر من نوع مثبت.
- `ReplyToMessageId`، لأنه لا توجد ردود متداخلة.
- `AttachmentId`، لأنه لا توجد مرفقات.
- `EditedAtUtc`، لأنه لا يوجد تعديل.
- `DeletedAtUtc`، لأنه لا يوجد حذف أو soft delete مثبت.
- `IsMine`، لأنه حقل واجهة محسوب من المستخدم الحالي.
- `AuthorName` أو `AuthorAvatar`، لأن بيانات الكاتب تأتي من علاقة `ApplicationUser`.
- `ReactionId` أو عداد تفاعلات، لأن التفاعلات غير محفوظة.

### العلاقات

#### StudyRoom إلى StudyRoomMessage

- علاقة واحد إلى متعدد.
- `StudyRoomId` مطلوب.
- يوصى بـ `DeleteBehavior.Restrict` للحفاظ على تاريخ الرسائل بعد انتهاء الغرفة.

#### ApplicationUser إلى StudyRoomMessage

- علاقة واحد إلى متعدد منطقيًا.
- `AuthorId` مطلوب.
- يوصى بـ `DeleteBehavior.Restrict` للحفاظ على السجل التاريخي، وهو متوافق مع نمط `Comment` و`StudySession`.

لا توجد حاجة إلى علاقة مباشرة مع `StudyRoomParticipant`؛ الكاتب يرتبط بالمستخدم، ويمكن التحقق من عضويته في Service وقت الإرسال.

## 12. العلاقات والفهارس والقيود المقترحة

### الفهارس

#### ترتيب رسائل الغرفة

```text
(StudyRoomId, CreatedAtUtc, Id)
```

استخدام `Id` كعنصر إضافي يساعد في ترتيب ثابت عند تساوي أوقات الإنشاء.

#### رسائل الكاتب

```text
(AuthorId, CreatedAtUtc)
```

يضاف إذا احتاجت الخدمات أو الإدارة إلى تاريخ رسائل المستخدم.

### Check Constraints

#### النص

مع `HasMaxLength(200)` و`IsRequired()`، يمكن إضافة:

```sql
LEN(LTRIM(RTRIM([Text]))) > 0
```

لمنع الرسالة الفارغة أو المكونة من مسافات فقط.

لا يثبت Frontend الحاجة إلى قيود أخرى على النص مثل منع الروابط أو HTML، لذلك لا يقترح التقرير إضافتها.

### DeleteBehavior

- `StudyRoomMessage -> StudyRoom`: `Restrict` للحفاظ على الرسائل التاريخية.
- `StudyRoomMessage -> ApplicationUser`: `Restrict` للحفاظ على مؤلف الرسالة التاريخي.

إذا اعتمد المشروع حذف الغرفة Cascade في المستقبل، فسيجب اتخاذ قرار صريح حول حفظ الرسائل، لأن ذلك يتعارض مع هدف الاحتفاظ التاريخي.

### الاحتفاظ بعد انتهاء الغرفة

يوصى بأن تبقى الرسائل بعد تغيير حالة الغرفة إلى `Ended`.

لا يعني انتهاء الغرفة حذف الرسائل. يمكن منع الإرسال الجديد عندما تكون الغرفة منتهية عبر Service، مع السماح بالقراءة التاريخية.

## 13. المخاطر والحالات الخاصة

1. **قيد Break/Focus:** Frontend يقفل المحادثة أثناء Focus، لكن Backend المستقبلية يجب أن تعيد حساب المرحلة من وقت الغرفة بدل الثقة في قيمة يرسلها العميل.
2. **الرسالة بعد انتهاء الغرفة:** يجب منع الإرسال بعد `Status = Ended`، مع إبقاء القراءة التاريخية.
3. **العضوية:** يجب التحقق من أن الكاتب عضو فعلي أو مضيف قبل قبول الرسالة.
4. **Heartbeat:** لا يكفي وجود سجل Participant قديم؛ يجب التحقق من العضوية النشطة وفق Heartbeat/LeftAtUtc.
5. **التوقيت:** يجب استخدام UTC في Backend، لا `Date.now()` كمرجع نهائي.
6. **التكرار:** عند إضافة WebSocket/SignalR مستقبلاً، يجب استخدام معرف Message مستقل وآلية ACK أو idempotency عند الحاجة.
7. **الطول:** `maxLength` في المتصفح ليس حماية كافية؛ يجب فرض الحد في EF/SQL وService.
8. **الرسائل الواردة:** لا ينبغي اعتبار `DEMO_MESSAGES` أو المؤلف العشوائي مصدر بيانات حقيقي.
9. **التفاعلات:** لا ينبغي إنشاء Reaction entity اعتمادًا على العرض الطائر الحالي فقط.
10. **Community Live:** لا ينبغي إعادة استخدام `StudyRoomMessage` مع Community Live قبل تحديد دورة حياة وصلاحيات النظامين.
11. **حذف المستخدم:** `Restrict` يحافظ على الرسائل، لكن يلزم قرار مستقبلي بشأن عرض اسم المستخدم المحذوف.
12. **الحماية من الإساءة:** لا توجد حاليًا حدود معدل إرسال أو Moderation، وقد تحتاجها Services لاحقًا.

## 14. النقاط التي تحتاج قرارًا قبل اعتماد التصميم

1. هل يجب الاحتفاظ برسائل Study Room بعد انتهاء الغرفة؟
   - التوصية: نعم، للقراءة التاريخية.

2. هل يسمح Backend بالقراءة بعد انتهاء الغرفة؟
   - التوصية: نعم، مع منع الإرسال الجديد.

3. هل الرسالة تعتمد على العضوية الحالية فقط، أم يكفي أن يكون المستخدم قد انضم سابقًا؟
   - التوصية: الإرسال يتطلب حضورًا نشطًا، والقراءة لا تتطلب حضورًا.

4. هل يجب فرض منع الرسائل أثناء Focus في Backend؟
   - التوصية: نعم إذا كانت قاعدة المنتج، ويُحسب من وقت الغرفة على الخادم.

5. هل تريدون إضافة Moderation أو حذف إداري للرسائل مستقبلًا؟
   - غير مثبت في Frontend، ولا يقترح في هذه الدفعة.

6. هل تريدون توحيد Chat بين Study Room وCommunity Live؟
   - التوصية الحالية: لا، حتى تتضح متطلبات Community Live الدائمة.

7. هل يجب تخزين Reactions؟
   - التوصية: لا في هذه المرحلة؛ التفاعلات الحالية مؤقتة وغير مرتبطة برسائل.

8. هل يسمح النظام برسائل نصية تحتوي Markdown أو HTML أو روابط؟
   - Frontend يعرض النص مباشرة ولم يثبت سياسة خاصة؛ يلزم قرار أمان/تنسيق قبل التنفيذ.

9. هل يوجد حد معدل للإرسال؟
   - غير موجود حاليًا، ويوصى بتحديده في Service مستقبلية لمنع الإساءة.

## الخلاصة والتوصية

السلوك الحالي يثبت وجود محادثة نصية بسيطة داخل Study Room، لكنها محلية ومحاكاة بالكامل:

- النص بحد 200 حرف.
- منع الفراغ والمسافات.
- الإرسال أثناء Break فقط.
- عدم وجود مرفقات أو أنواع رسائل أو ردود أو رسائل خاصة.
- عدم وجود حذف أو تعديل أو إبلاغ للرسائل.
- الاحتفاظ المحلي محدود وغير دائم.
- التفاعلات مؤقتة وعامة على مستوى الغرفة، وليست مرتبطة برسائل.

التصميم المقترح للخطوة التالية هو كيان واحد فقط:

```text
StudyRoomMessage
```

مرتبط بـ `StudyRoom` و`ApplicationUser`، مع نص ووقت إنشاء وفهارس زمنية وقيود طول/عدم فراغ.

لا يوصى حاليًا بإنشاء:

- MessageType enum.
- Reaction entity.
- MessageLike.
- PrivateMessage.
- Attachment.
- Notification.
- كيان موحد لـ Community Live.

تم إنشاء هذا التقرير فقط، ولم يتم تعديل أي ملف آخر أو تنفيذ أي جزء من Backend.
