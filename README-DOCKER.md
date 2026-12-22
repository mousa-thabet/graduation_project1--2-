# AreaTk – دليل تشغيل نسخة الواجهة الأمامية باستخدام Docker

هذا الدليل مخصّص لشخص لم يعمل على المشروع من قبل، ويشرح خطوة بخطوة كيفية تشغيل الواجهة الأمامية (Frontend) لتطبيق **AreaTk** على جهاز Windows باستخدام Docker.

> **ملاحظة مهمة:** الخادم الخلفي (Backend) وقاعدة البيانات مستضافان مسبقًا على MonsterASP (`https://areatk-api.runasp.net`). لا تحتاج إلى تثبيت **SQL Server** أو **.NET** أو **Node.js**، ولا تحتاج إلى إعداد **Connection String** أو **API Keys** أو أي كلمات مرور.

---

## 1. متطلبات التشغيل

قبل البدء، تأكد من توفر الآتي على جهازك:

1. نظام **Windows 10** أو **Windows 11** (64-bit).
2. **اتصال بالإنترنت** (لأن التطبيق يتصل بالخادم المنشور).
3. تثبيت برنامج **[Docker Desktop](https://www.docker.com/products/docker-desktop/)**.
4. **تفعيل WSL 2** (عند الحاجة فقط):
   - إذا طلب منك Docker Desktop أثناء التثبيت تفعيل WSL 2، افتح PowerShell كمسؤول (Run as Administrator) ونفّذ:
     ```powershell
     wsl --install
     ```
   - ثم أعد تشغيل الجهاز، وافتح Docker Desktop وتأكد من تفعيل خيار **Use the WSL 2 based engine** من `Settings → General`.

### كيف تتأكد أن Docker يعمل بشكل صحيح؟
1. افتح برنامج **Docker Desktop** وانتظر حتى يظهر في الزاوية السفلية عبارة **Engine running**.
2. افتح **PowerShell** ونفّذ الأمرين التاليين:
   ```powershell
   docker --version
   docker info
   ```
   - إذا ظهر رقم الإصدار ومعلومات Docker دون رسالة خطأ، فـ Docker جاهز للعمل.

---

## 2. تنزيل المشروع وفك الضغط

1. نزّل ملف **`AreaTk-Frontend-Partner.zip`** (من GitHub أو من زميلك مباشرةً).
2. اضغط بزر الفأرة الأيمن على الملف واختر **Extract All...** (استخراج الكل) في مجلد بسيط، مثل: `C:\AreaTk`.
3. افتح المجلد المستخرج، وتأكد أنك ترى الملف **`docker-compose.frontend.yml`** مباشرةً داخله (وبجانبه `README-DOCKER.md` ومجلد `graduation_project_frontend`).
4. افتح **PowerShell داخل هذا المجلد**:
   - اضغط على شريط العنوان في مستكشف الملفات (File Explorer)، اكتب `powershell`، ثم اضغط **Enter**.

---

## 3. تشغيل المشروع

داخل نافذة PowerShell المفتوحة في مجلد `docker-compose.frontend.yml`، نفّذ:

```powershell
docker compose -f docker-compose.frontend.yml up --build -d
```

- في المرة الأولى قد يستغرق البناء بضع دقائق لتنزيل صور Docker وبناء الواجهة.
- بعد انتهاء الأمر بنجاح، افتح المتصفح وانتقل إلى الرابط:

```text
http://localhost:3000
```

ستظهر واجهة **AreaTk** ويمكنك تسجيل الدخول واستخدام التطبيق مباشرةً.

> **ماذا يحدث في الخلفية؟**
> يعمل خادم **Nginx** داخل الحاوية لتقديم ملفات الواجهة الأمامية وتحويل طلبات `/api/*` تلقائيًا إلى `https://areatk-api.runasp.net` عبر **HTTPS** مع التحقق من شهادة SSL، ومع تمرير:
> - ترويسة `Authorization` (لتسجيل الدخول والصلاحيات).
> - ترويستَي `Range` و`If-Range` (لتشغيل الفيديوهات والتقديم والرجوع داخلها بسلاسة).
> - رفع الصور والفيديوهات حتى **65MB**.

---

## 4. إيقاف المشروع وإعادة تشغيله وعرض السجلات

نفّذ الأوامر التالية من نفس المجلد الذي يحتوي على `docker-compose.frontend.yml`:

- **إيقاف المشروع:**
  ```powershell
  docker compose -f docker-compose.frontend.yml down
  ```

- **إعادة التشغيل لاحقًا دون إعادة البناء (أسرع):**
  ```powershell
  docker compose -f docker-compose.frontend.yml up -d
  ```

- **عرض سجلات التشغيل (Logs) عند حدوث مشكلة:**
  ```powershell
  docker compose -f docker-compose.frontend.yml logs -f
  ```
  *(لإيقاف متابعة السجلات اضغط `Ctrl + C`.)*

---

## 5. استكشاف الأخطاء الشائعة

### Docker Desktop غير مشغّل
- **الأعراض:** رسالة مثل `failed to connect to the docker API` أو `cannot find the file specified`.
- **الحل:** افتح **Docker Desktop**، انتظر حتى تصبح الحالة **Engine running**، ثم أعد تنفيذ أمر التشغيل.

### المنفذ 3000 مستخدم بالفعل
- **الأعراض:** رسالة مثل `port is already allocated` أو `address already in use`.
- **الحل:** أوقف البرنامج الآخر الذي يستخدم المنفذ `3000`، **أو** غيّر المنفذ مؤقتًا:
  1. انسخ `.env.frontend.example` إلى ملف جديد باسم `.env.frontend`.
  2. افتح `.env.frontend` وغيّر السطر التالي إلى منفذ فارغ (مثل `3001`):
     ```text
     FRONTEND_PORT=3001
     ```
  3. شغّل بالأمر:
     ```powershell
     docker compose --env-file .env.frontend -f docker-compose.frontend.yml up -d
     ```
  4. افتح `http://localhost:3001`.

### فشل الاتصال بالخادم (Backend)
1. تأكد أن لديك اتصالًا بالإنترنت.
2. افتح السجلات لمراجعة أي أخطاء Proxy أو SSL:
   ```powershell
   docker compose -f docker-compose.frontend.yml logs -f
   ```
3. جرّب فتح رابط الخادم للتأكد من أنه يعمل: `https://areatk-api.runasp.net/health`.
4. إذا استمرت المشكلة، أعد تشغيل الحاوية عبر `down` ثم `up -d`.

### إعادة بناء الحاوية بعد تحديث الملفات
عند استلام نسخة محدّثة من الملفات واستبدالها، نفّذ:

```powershell
docker compose -f docker-compose.frontend.yml up --build -d
```

ثم حدّث صفحة المتصفح (`Ctrl + Shift + R`).

---

## 6. تنبيه مهم بشأن البيانات والحسابات

- هذه النسخة تتصل بقاعدة البيانات المشتركة الخاصة بالمشروع.
- أي منشورات أو تعليقات أو تعديلات أو عمليات حذف تقوم بها ستؤثر على البيانات المشتركة وتظهر لجميع المستخدمين.
- حافظ على بيانات حسابك ولا تشاركها مع آخرين.

---

**AreaTk – Graduation Project**  
نوع الحزمة: Frontend-only Docker (`docker-compose.frontend.yml`)  
الخادم الخلفي: `https://areatk-api.runasp.net`
