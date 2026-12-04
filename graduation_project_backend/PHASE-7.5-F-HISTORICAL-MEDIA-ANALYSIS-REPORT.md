# تقرير Phase 7.5-F
## تنفيذ كيان المراجع التاريخية لوسائط جلسات الدراسة

## 1. ملخص التنفيذ

تم تنفيذ Phase 7.5-F في Backend لمشروع AreaTk بهدف حفظ الاستخدام الفعلي للوسائط داخل جلسات الدراسة، مع فصل السجل التاريخي عن عضوية المستخدم الحالية في المكتبة.

تمت إضافة كيان `StudySessionMediaSnapshot` لحفظ بيانات الوسيط وقت الاستخدام، بحيث يبقى السجل التاريخي مفهومًا حتى عند:

- حذف `UserLibraryItem`.
- حذف `SessionLibraryItem`.
- تغيير بيانات `LibraryItem` لاحقًا.
- أرشفة أو حذف منطقي لـ`LibraryItem`.
- تغيير حالة أو metadata ملف `MediaFile`.

لم يتم تعديل Frontend أو `MediaFile` أو `LibraryItem` أو جداول العضوية، ولم يتم إنشاء Services أو Controllers أو DTOs.

## 2. الملفات الجديدة

### الكيان

```text
graduation_project_backend/Models/Study/StudySessionMediaSnapshot.cs
```

### Enums

```text
graduation_project_backend/Models/Study/StudySessionMediaSnapshotSource.cs
graduation_project_backend/Models/Study/StudySessionMediaSnapshotUsageKind.cs
```

### Configuration

```text
graduation_project_backend/Data/Configurations/StudySessionMediaSnapshotConfiguration.cs
```

## 3. الملفات المعدلة

```text
graduation_project_backend/Models/Study/StudySession.cs
graduation_project_backend/Models/Study/StudySessionSegment.cs
graduation_project_backend/Data/Configurations/StudySessionSegmentConfiguration.cs
graduation_project_backend/Data/ApplicationDbContext.cs
```

اقتصر تعديل `StudySession` و`StudySessionSegment` على إضافة Navigation collections اللازمة، مع إضافة Alternate Key مركب للمقطع.

لم يتم تعديل:

- Frontend.
- `MediaFile`.
- `LibraryItem`.
- `UserLibraryItem`.
- `SessionLibraryItem`.
- `PostMedia`.

## 4. الحقول المنفذة

يحتوي `StudySessionMediaSnapshot` على الحقول التالية:

| الحقل | النوع | الوصف |
|---|---|---|
| `Id` | `Guid` | المعرف الأساسي للسجل التاريخي |
| `StudySessionId` | `Guid` | الجلسة التي استخدم فيها الوسيط |
| `StudySessionSegmentId` | `Guid?` | المقطع المرتبط، ويكون مطلوبًا للصوت فقط |
| `LibraryItemId` | `Guid?` | مرجع اختياري لعنصر المكتبة |
| `MediaFileId` | `Guid?` | مرجع اختياري للملف الخارجي |
| `MediaType` | `LibraryMediaType` | `Sound` أو `Scene` |
| `Source` | `StudySessionMediaSnapshotSource` | `Official` أو `User` أو `BuiltIn` |
| `NameArSnapshot` | `string` | الاسم العربي وقت الاستخدام، مطلوب |
| `NameEnSnapshot` | `string?` | الاسم الإنجليزي وقت الاستخدام |
| `StorageKeySnapshot` | `string?` | مفتاح التخزين التاريخي للملف الخارجي |
| `BuiltInKey` | `string?` | مفتاح الصوت المولد أو المشهد المدمج |
| `UsageKind` | `StudySessionMediaSnapshotUsageKind` | `Started` أو `Used` |
| `CapturedAtUtc` | `DateTime` | وقت إنشاء Snapshot |
| `StartedAtUtc` | `DateTime?` | وقت بدء الاستخدام الفعلي |
| `EndedAtUtc` | `DateTime?` | وقت انتهاء الاستخدام |

لم تتم إضافة أي من الحقول التالية إلى Snapshot:

- الوصف.
- `SizeBytes`.
- `ContentType`.
- `DurationSeconds`.
- Binary.
- Physical path.
- Object URL.

## 5. Enums

### `StudySessionMediaSnapshotSource`

```csharp
public enum StudySessionMediaSnapshotSource
{
	Official,
	User,
	BuiltIn
}
```

تم إنشاء enum مستقل لأن `LibraryItemSource` الحالي لا يحتوي على `BuiltIn،` ولا يجوز تعديله في هذه المرحلة.

### `StudySessionMediaSnapshotUsageKind`

```csharp
public enum StudySessionMediaSnapshotUsageKind
{
	Started,
	Used
}
```

يميز هذا enum بين Snapshot تم إنشاؤه عند بدء الاستخدام، وسجل استخدام اكتمل أو أصبح مؤكدًا.

## 6. العلاقات وسلوك الحذف

### 6.1 StudySession

العلاقة:

```text
StudySession 1 -> many StudySessionMediaSnapshot
```

سلوك الحذف:

```text
DeleteBehavior.Cascade
```

حذف الجلسة يحذف Snapshots التابعة لها، ولا يترك Snapshots مرتبطة بجلسة غير موجودة.

### 6.2 StudySessionSegment

العلاقة اختيارية على مستوى Snapshot، لكنها إلزامية عندما يكون `MediaType = Sound`.

تمت إضافة Alternate Key إلى `StudySessionSegment` على:

```text
(StudySessionId, Id)
```

ثم تم إنشاء Composite FK من Snapshot على:

```text
(StudySessionId, StudySessionSegmentId)
```

إلى:

```text
(StudySessionId, Id)
```

هذا يمنع ربط Snapshot بمقطع تابع لجلسة أخرى؛ فوجود `StudySessionSegmentId` وحده لا يكفي، ويجب أن يتطابق معه `StudySessionId` نفسه.

سلوك حذف المقطع:

```text
DeleteBehavior.Restrict
```

تم اختيار `Restrict` حتى لا يؤدي حذف المقطع إلى ترك Snapshot يتيمًا. أما حذف الجلسة فيحذف Snapshots عبر علاقة الجلسة.

### 6.3 LibraryItem

العلاقة اختيارية لأن العناصر المدمجة قد لا تملك `LibraryItem`:

```text
StudySessionMediaSnapshot.LibraryItemId -> LibraryItem.Id
```

سلوك الحذف:

```text
DeleteBehavior.Restrict
```

لا يسمح ذلك بحذف `LibraryItem` إذا كانت هناك Snapshots تشير إليه.

### 6.4 MediaFile

العلاقة اختيارية لأن العناصر المدمجة لا تحتاج ملفًا خارجيًا:

```text
StudySessionMediaSnapshot.MediaFileId -> MediaFile.Id
```

سلوك الحذف:

```text
DeleteBehavior.Restrict
```

لا يسمح ذلك بحذف سجل `MediaFile` إذا كانت هناك Snapshots تشير إليه.

### 6.5 عضوية المكتبة

لا توجد علاقة من Snapshot إلى:

- `UserLibraryItem`.
- `SessionLibraryItem`.

لذلك فإن حذف عضوية المستخدم أو إزالة العنصر من جلسة حالية لا يحذف Snapshot التاريخي.

## 7. الاستخدام الفعلي فقط

لا يتم إنشاء Snapshot لمجرد أن الوسيط موجود في:

- `PlanSegmentsJson`.
- `SoundIdsJson`.
- `SessionLibraryItem`.
- My Session في Frontend.

يتم إنشاء Snapshot عند بدء التشغيل الفعلي بواسطة Service مستقبلية.

تظل مسؤولية Service المستقبلية هي:

- إنشاء Snapshot عند بدء الاستخدام.
- تحديد `UsageKind`.
- تسجيل `StartedAtUtc`.
- تحديث `UsageKind` أو `EndedAtUtc` عند انتهاء الاستخدام.
- منع التكرار غير المقصود.

لم يتم إنشاء هذه Service في Phase 7.5-F حسب القيود المعتمدة.

## 8. التعامل مع الصوت والمشهد

### الصوت

- يجب أن يكون `MediaType = Sound`.
- يجب أن يحتوي على `StudySessionSegmentId`.
- يربط Composite FK المقطع بالجلسة نفسها.
- يمكن أن يكون من `LibraryItem` أو `MediaFile` أو BuiltIn.

### المشهد

- يجب أن يكون `MediaType = Scene`.
- لا يرتبط بمقطع.
- يرتبط مباشرة بـ`StudySessionId`.
- يمكن تمثيله عبر `LibraryItemId` أو `MediaFileId` أو `BuiltInKey`.

## 9. Check Constraints

تمت إضافة القيود التالية:

### نوع الوسيط

```text
MediaType IN ('Sound', 'Scene')
```

### مصدر الوسيط

```text
Source IN ('Official', 'User', 'BuiltIn')
```

### نوع الاستخدام

```text
UsageKind IN ('Started', 'Used')
```

### الاسم

- `NameArSnapshot` لا يمكن أن يكون فارغًا أو مسافات فقط.
- `NameEnSnapshot`، عند وجوده، لا يمكن أن يكون فارغًا أو مسافات فقط.

### التواريخ

```text
EndedAtUtc IS NULL OR StartedAtUtc IS NULL OR EndedAtUtc >= StartedAtUtc
```

### الملف الخارجي

إذا وجد `MediaFileId`، يجب أن يوجد `StorageKeySnapshot`.

### العنصر المدمج

إذا كان `Source = BuiltIn`، يجب أن يوجد `BuiltInKey`.

### وجود مرجع

يجب أن يوجد مرجع واحد على الأقل من:

- `LibraryItemId`.
- `MediaFileId`.
- `BuiltInKey`.

### ربط المشهد بالمقطع

```text
MediaType <> 'Scene' OR StudySessionSegmentId IS NULL
```

المشهد لا يرتبط بمقطع.

### ربط الصوت بالمقطع

```text
MediaType <> 'Sound' OR StudySessionSegmentId IS NOT NULL
```

الصوت يجب أن يرتبط بمقطع.

### دورة الاستخدام

- `Started` يتطلب `StartedAtUtc`، ولا يسمح بوجود `EndedAtUtc`.
- `Used` يتطلب وجود `StartedAtUtc`.

## 10. الفهارس

تمت إضافة الفهارس التالية:

```text
(StudySessionId, StudySessionSegmentId)
LibraryItemId
MediaFileId
StorageKeySnapshot
(StudySessionId, UsageKind)
```

الغرض منها:

- جلب وسائط جلسة محددة.
- جلب وسائط مقطع محدد.
- فحص مراجع `LibraryItem` قبل الحذف.
- فحص مراجع `MediaFile` قبل التنظيف الفيزيائي.
- البحث باستخدام StorageKey التاريخي.
- تحليل حالات الاستخدام داخل جلسة.

## 11. كيف تم ضمان تبعية المقطع للجلسة نفسها؟

تم استخدام Composite FK بدل FK بسيط:

```text
Snapshot: (StudySessionId, StudySessionSegmentId)
Segment:  (StudySessionId, Id)
```

وتم تعريف Alternate Key على المقطع:

```text
(StudySessionId, Id)
```

بذلك لا يستطيع Snapshot أن يشير إلى `StudySessionSegmentId` تابع لجلسة مختلفة، لأن قيمة `StudySessionId` يجب أن تطابق في طرفي العلاقة.

هذه الحماية تتم على مستوى قاعدة البيانات، وليست مجرد تحقق داخل Service.

## 12. القيود التي لا يمكن فرضها بالكامل بقاعدة البيانات

لا يمكن للـFK والـCheck Constraints وحدها ضمان ما يلي:

1. أن `LibraryItem.MediaType` يطابق `Snapshot.MediaType`.
2. أن `Snapshot.Source` يطابق مصدر `LibraryItem` الحالي.
3. أن `MediaFileId` هو الملف المرتبط حاليًا بنفس `LibraryItemId`.
4. أن `StorageKeySnapshot` يشير فعليًا إلى ملف موجود في Local Storage أو Cloud Storage.
5. أن التشغيل بدأ فعليًا من التطبيق؛ إنشاء Snapshot مسؤولية Service مستقبلية.
6. أن `BuiltInKey` يمثل Recipe أو Scene صالحًا في Frontend.
7. أن Snapshot لم يتكرر لنفس عملية التشغيل.
8. أن `UsageKind = Used` يعني أن الوسيط استُخدم لمدة معينة؛ قاعدة البيانات تتحقق من وقت البدء فقط.
9. أن العضو الذي سجل الاستخدام كان يملك صلاحية استخدام الوسيط في تلك اللحظة.
10. أن الملف الفيزيائي لم يُحذف من التخزين الخارجي؛ ذلك يحتاج Cleanup Service أو Job.

## 13. Build والتحقق

تم تنفيذ Build للمشروع بنجاح بعد إضافة الكيان والتهيئات:

```text
Build successful
```

## 14. ما لم يتم تنفيذه

لم يتم تنفيذ أي من العناصر التالية:

- Frontend changes.
- Services.
- Controllers.
- DTOs.
- Migration.
- Database Update.
- تعديل `MediaFile`.
- تعديل `LibraryItem`.
- تعديل `UserLibraryItem`.
- تعديل `SessionLibraryItem`.
- تعديل `PostMedia`.
- Commit.
- Push.

## 15. الخلاصة

تم إنشاء أساس Backend لحفظ الاستخدام الفعلي التاريخي للوسائط دون ربطه بعمر عضوية المستخدم في المكتبة.

التصميم يحفظ metadata العرض الأساسية وقت الاستخدام، ويدعم:

- الأصوات المرتبطة بالمقاطع.
- المشاهد المرتبطة بالجلسة مباشرة.
- الملفات الخارجية عبر `MediaFileId` و`StorageKeySnapshot`.
- الأصوات والمشاهد المدمجة عبر `BuiltInKey`.
- منع حذف `LibraryItem` أو `MediaFile` المشار إليهما من Snapshot.
- منع ربط صوت بمقطع تابع لجلسة مختلفة.
- منع ترك Snapshot يتيمًا عند حذف جلسة أو مقطع.

تسجيل وإنهاء الاستخدام الفعلي ما زال مسؤولية Service مستقبلية، ولم يتم تنفيذ هذه الطبقة في Phase 7.5-F.

تم التأكيد: لم يتم تنفيذ Migration أو Database Update أو Commit أو Push.
