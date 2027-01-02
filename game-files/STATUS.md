# Football Career Mobile / FOOTBALL EMPIRE — حالة التنفيذ
آخر تحديث: 2026-12-30 ~17:42 Africa/Cairo. كل اللي اتعمل مجاني ومن مصادر رسمية، من غير أي دفع، ومن غير استخدام بيانات حسابات محمد.

## ✅ اتعمل واتحقق منه
1. **Unity Hub اتثبّت** بعد موافقة محمد الصريحة 2026-12-30 14:35:
   - الحزمة الرسمية `UnityHubSetup-4.0.4-amd64.deb` اتثبّتت على النظام.
   - التحقق: `dpkg -s unityhub` → `Status: install ok installed`، `Version: 4.0.4`؛ و`/usr/bin/unityhub --version` → `Unity Hub 4.0.4 (fafa115)`.
   - ملحوظة: سكربت ما بعد التثبيت علق في `apt-get update` بسبب الشبكة، اتوقفت الخطوة العالقة دي بس وكملت الإعدادات (`Repository configured successfully`).
2. **Unity CLI الرسمي اتثبّت** (Hub الجديد ما بقاش يدعم أوامر headless وبيوجّه للـCLI):
   - من `https://unity.com/install.sh` (السكربت اتراجع قبل التشغيل)، الإصدار 1.4.0 في `~/.local/bin/unity`، التحقق `--version` → `1.4.0`.
   - الحالة عند التثبيت: `Account signed out`، `License unknown`، `Editors none installed`.
3. **أصول Kenney المجانية CC0** في `assets/kenney/` (Sports/UI/Interface Sounds/Impact Sounds)، التراخيص في `LICENSES.md`.

## ⏳ شغال دلوقتي
- **تنزيل/تثبيت Unity 6 LTS ‏(6000.0.85f2) + Android Build Support** شغال في الخلفية بأولوية منخفضة من غير تسجيل دخول:
  - الأمر: `unity install 6000.0.85f2 -m android --cm --accept-eula -y`
  - الحجم الكلي من dry-run: 6,477,789,483 بايت (~6.5GB) شامل Android Build Support + OpenJDK 17 + Android NDK r27c + SDK Build/Platform Tools + Platforms 34–37 + CMake.
  - المحاولة الأولى وقفت عند 17% والعملية ماتت؛ أُعيد التشغيل ~16:27 (لوج `logs/unity-editor-install2.log`) ووصلت **95%** ثم وقفت تاني بنفس رسالة «Download failed; retrying» والعملية ماتت (اتأكد ~16:54: مفيش عملية Unity حية).
  - أُعيد التشغيل مرة تالتة 2026-12-30 ~16:54 بنفس الأمر في الخلفية (nohup + nice)، اللوج `logs/unity-editor-install3.log` وبيتكتب فيه `DONE` أو `FAILED rc=...` في الآخر. النسبة بتبدأ من الصفر في العرض (الكاش الجزئي بيُستخدم جزئياً): وصل 12% في أول دقيقة و17% بعد دقيقة تانية (~5%/دقيقة وقت القياس)، والعملية حية واتأكدت مرتين. التقدير لو المعدل ثبت: ~15–20 دقيقة للباقي، لكن المحاولتين اللي فاتوا وقفوا فجأة فمش مضمون.
  - متابعة 17:08: المحاولة التالتة وصلت **97%** (تنزيل المحرّك نفسه) والعملية حية، بس آخر 1% خدت كذا دقيقة فالمعدل بطّأ في الآخر؛ التقدير الحذر: دقايق لحد ~15 دقيقة للباقي + وقت التثبيت، ومش مضمون بعد وقفتين قبل كده. متابعة مجدولة 17:40.
  - متابعة 17:40: المحاولة التالتة وصلت **100%** تنزيل وValidating، وبعدين **فشلت** (`FAILED rc=6` في `logs/unity-editor-install3.log`): «No space left on device» وهي بتنسخ ملف التثبيت لمجلد مؤقت — `/tmp` حجمه 512MB بس، بينما مساحة الـhome فاضية 83GB. مفيش عملية حية و`unity editors -i` لسه فاضي.
  - أُعيد التشغيل مرة رابعة 17:40 بنفس الأمر الرسمي مع `TMPDIR=~/workspace/football-career/tmp` (مساحة واسعة) عشان النسخ ما يخبطش في `/tmp` الصغير، اللوج `logs/unity-editor-install4.log` وبيتكتب فيه `DONE` أو `FAILED rc=...`. وصل **5%** في أول دقيقتين والعملية حية (~2.5–4%/دقيقة)؛ التقدير الحذر ~25–40 دقيقة للباقي + التثبيت، ومش مضمون. متابعة مجدولة بعد ~30 دقيقة (~18:12).
  - `unity editors -i` لسه فاضي (مفيش محرّك متثبّت لحد دلوقتي)؛ اللي فاضل هو المحرّك 6000.0.85f2 + كل موديولات Android، واللي اتثبّت فعلاً: Unity Hub 4.0.4 + Unity CLI 1.4.0 بس.
  - لسه ما اتأكدش اكتمال التثبيت؛ ما يتدّعاش نجاح قبل ما اللوج يقول خلص و`unity editors -i` يوري المحرّك.

## ⛔ واقف وليه
1. **رخصة Personal المجانية:** بعد اكتمال تنزيل المحرّك، تشغيله/بناء APK بيحتاج تسجيل دخول محمد بحساب Unity بتاعه وتفعيل الرخصة. ما اتعملش حساب باسمه وما اتدخلتش أي بيانات.
2. **كود اللعبة من GitHub:** الريبو `kamhaa92-lgtm/football-career-mobile` خاص. محمد حفظ دخول GitHub في Secure Vault والتحقق بالمتصفح شغال منفصل؛ ما اتستخدمش توكن ولا بيانات هنا.
3. **Mixamo / Sketchfab / Unity Asset Store / Freesound:** محتاجة حسابات محمد.
4. **Blender (اختياري):** ما اتثبّتش.

## 👉 الخطوة الجاية الواحدة من محمد
لما تنزيل المحرّك يخلص: يسجّل دخول بحساب Unity بتاعه (أو يعمل حساب مجاني بنفسه) لتفعيل رخصة Personal، وبعدها نكمل فتح المشروع وبناء APK.

## 🔁 حلقة إعادة محاولة تلقائية (2026-12-30 ~17:48)
- المحاولة الرابعة وقفت عند **9%** («Download failed; retrying») والعملية ماتت (اتأكد ~17:48).
- اتعملت حلقة إعادة محاولة تلقائية `unity-install-loop.sh` شغالة في الخلفية (nohup، PID 1845): بتعيد نفس أمر التثبيت الرسمي مع `TMPDIR=~/workspace/football-career/tmp` لحد 20 محاولة، 20 ثانية بين كل محاولة، وبتكتب `DONE` عند النجاح أو `FAILED` بعد 20 محاولة في `logs/unity-install-loop.log` (كل محاولة برقمها ووقتها).
- أول محاولة في الحلقة شغالة وحية: وصلت **15%** في مرحلة Validating (بتتحقق من الكاش اللي اتحمل قبل كده) بعد ~دقيقتين.
- المساحة فاضية 83GB على الـhome؛ `/tmp` لسه 512MB بس عشان كده TMPDIR موجّه لمكان واسع. `unity editors -i` لسه فاضي.
- كل محاولة بتستعمل الكاش، فالتقدم بيتراكم بدل ما يبدأ من الصفر؛ ومع إعادة المحاولة التلقائية المفروض يخلص في الآخر، بس مش مضمون لو الشبكة فضلت تقطع.

## 2026-12-30 ~18:06 Cairo — loop restarted after VM restart
- VM restart killed loop at Installing 12%. Cache intact: ~/Unity/Hub/Editor/6000.0.85f2 partial 4.4G, disk 80G free, editors -i still empty.
- systemd unit created (unity-install.service, canonical copy in workspace) and verified active+enabled, BUT downloads fail under systemd: it lacks the authenticated egress proxy env that tool shells have, and proxy credentials must not be copied into unit files. Unit stopped+disabled to avoid burning attempts.
- Real runner: loop relaunched via nohup inheriting proxy env, flock guard + already-installed check added, 20 attempts, DONE/FAILED in logs/unity-install-loop.log. At ~18:08 validating cached files (8%), process alive using CPU.
- Durability gap: if VM restarts again, loop dies; needs cron check (~every 20-30m) to relaunch loop script if no process and no DONE. Systemd route blocked by proxy credential rule.

## 2026-12-30 ~18:12 Cairo — متابعة التثبيت
- المحاولة الرابعة الأصلية (`logs/unity-editor-install4.log`) وقفت عند 9% من غير DONE/FAILED، وحلقة إعادة المحاولة هي اللي شغالة دلوقتي (`logs/unity-install-loop.log`).
- آخر سطر في اللوج: `Installing 6000.0.85f2-x86_64...` عند **12%** (مرحلة تثبيت/فك ملفات المحرّك، بعد Validating 15% من الكاش) — يعني عدى مرحلة تنزيل المحرّك نفسه.
- العملية حية: حلقة إعادة المحاولة + `unity install 6000.0.85f2 -m android` + `tar` بيفك `Unity-6000.0.85f2.tar.xz` في `~/Unity/Hub/Editor/6000.0.85f2`. حجم مجلد المحرّك كبر من ~3.73GB لـ~3.95GB في 20 ثانية (~10MB/ثانية فك ملفات)، فالتقدم فعلي مش عالق.
- `unity editors -i` لسه فاضي (التثبيت ما كملش)، والمساحة الفاضية على الـhome ~80GB و`/tmp` لسه 512MB (TMPDIR موجّه لمجلد واسع في الحلقة).
- التقدير الحذر: فك ملفات المحرّك دقايق، وبعده موديولات Android تنزيل/تثبيت ممكن تاخد وقت أطول وتتأثر بالشبكة؛ متابعة مجدولة بعد ~30 دقيقة (~18:42). لو العملية ماتت من غير DONE، المتابعة تعيد تشغيل حلقة إعادة المحاولة.

## 2026-12-30 ~18:42 Cairo — ✅ التثبيت خلص
- اللوج `logs/unity-install-loop.log` آخره `Install complete` ثم `DONE` (Attempt 1 finished rc=0، 2026-12-30 16:19:46 UTC = 18:19 Cairo).
- التحقق: `~/.local/bin/unity editors -i` بيوري المحرّك **6000.0.85f2** (x86_64) في `/home/hatch/Unity/Hub/Editor/6000.0.85f2/Editor/Unity` بموديولات Android + Android SDK & NDK Tools + OpenJDK. اللوج بيأكد كمان: Android Build Support، OpenJDK 17، NDK r27c، CMake، SDK Build/Platform Tools، Platforms 34–37، Command Line Tools — كلها installed.
- مفيش عملية تثبيت حية (خلصت)، المساحة الفاضية ~81GB.
- الخطوة الجاية الواحدة من محمد: يسجّل دخول بحساب Unity بتاعه لتفعيل رخصة Personal المجانية، وبعدها نكمل فتح المشروع وبناء APK. ما اتعملش تسجيل دخول ولا أي دفع.

## 2026-12-30 ~18:45 Cairo — التحقق من التثبيت والرخصة وفتح المشروع
- التثبيت متأكد: `unity editors -i` = 6000.0.85f2 x86_64 في ~/Unity/Hub/Editor/6000.0.85f2/Editor/Unity بموديولات Android, Android SDK & NDK Tools, OpenJDK (واللوج: NDK r27c, CMake, SDK tools/platforms 34-37 كلها installed).
- الرخصة: `unity license status` = none active. أمر `unity license activate --personal --accept-eula` رد: لازم تسجيل دخول الأول (`unity auth login`) أو سيريال.
- `unity auth login` (بيفتح متصفح) فشل مرتين: "Unable to reach the sign-in service" من بيئة الجهاز — ما اتدخلش أي باسورد.
- تجربة فتح المشروع batchmode: المحرّك وقف برسالة "No valid Unity Editor license found. Please activate your license." (لوج: logs/unity-batchmode-open.log). ملحوظة: مجلد المشروع فيه Assets+Packages بس (8 ملفات C#) من غير ProjectSettings أصلاً — ProjectSettings اللي اتولدت من التجربة اتشالت والريبو نضيف (git status فاضي).
- الخطوة الجاية الواحدة: تسجيل دخول تفاعلي بحساب محمد kamhaa92@gmail.com (من متصفح/Hub) لتفعيل Personal المجانية، وبعدها فتح المشروع وبناء APK. مفيش دفع.

## 2026-12-30 ~19:10 Cairo — حل تسجيل دخول Unity (رابط للموبايل)
- `unity auth login --help`: تسجيل الدخول بيفتح متصفح؛ مفيش خيار كود منفصل، لكن الأمر بيطبع Sign-in URL صريح لأجهزة remote/headless: انسخه في متصفح على جهاز تقدر تسجل دخول منه.
- التشخيص: متغيرات البروكسي موجودة في شيل الأدوات (https_proxy/HTTPS_PROXY إلخ، من غير نسخ قيمها)؛ المحاولة دلوقتي وصلت لخدمة تسجيل الدخول وطبعت الرابط وبتستنى التأكيد — فشل "Unable to reach the sign-in service" السابق ما اتكررش في المحاولة دي.
- عملية `unity auth login` شغالة في الخلفية ومستنية (لوج logs/unity-auth-login.log)؛ الرابط الحي اتبعت لمحمد يفتحه على موبايله ويسجل دخول بحسابه kamhaa92@gmail.com. الرابط مرتبط بالعملية دي؛ لو العملية ماتت/اتلغت لازم توليد رابط جديد بإعادة الأمر.
- بعد ما محمد يكمل تسجيل الدخول: التأكد بـ `unity auth status` ثم `unity license activate --personal --accept-eula`. مفيش باسورد اتعامل معاه هنا ومفيش دفع.

## 2026-12-30 ~19:11 Cairo — تسجيل الدخول نجح على الموبايل لكن حفظ التوكن فشل (keyring)
- محمد وافق على الرابط وظهر عنده "Login completed successfully"، لكن `unity auth status` = not signed in.
- السبب من logs/unity-auth-login.log: "Unity CLI couldn't save your sign-in tokens. The system keyring is locked or unavailable" — واقترح الأمر نفسه `--insecure-storage` (حفظ في ملف عادي).
- اتشغل `unity auth login --insecure-storage` في الخلفية (PID 2609، لوج logs/unity-auth-login2.log) وطبع رابط تسجيل دخول جديد ومستني تأكيد محمد على موبايله مرة تانية.
- بعد تأكيده: `unity auth status` ثم `unity license activate --personal --accept-eula` ثم فتح المشروع batchmode. مفيش باسورد اتعامل معاه ومفيش دفع.

## 2026-12-30 ~19:12-19:20 Cairo — ✅ الرخصة اتفعلت والمشروع فتح واتجمع
- محمد أكد رابط تسجيل الدخول التاني («عملتها»)؛ `unity auth status` = Signed in as Mohammed kamhaa92@gmail.com (insecure storage شغال عشان keyring مقفول).
- `unity license activate --personal --accept-eula` نجح: activated=true، Unity Personal + Asset Store. `unity license status` بيوريهم Assigned. مفيش دفع.
- فتح المشروع batchmode أول مرة: compiler errors — نواة FootballCareer.Core مش مربوطة (كل الأخطاء CS0234/CS0246 على FootballCareer.Core وأنواعها). حسب UNITY_SETUP_GUIDE خطوة 5: اتنسخت ملفات src/FootballCareer.Core (16 ملف C#) إلى Assets/Scripts/Core/.
- بعد النسخ فضل خطأ واحد بس: System.Text.Json مش موجود (DatabaseLoader + LocalSaveService). اتجاب رسمياً مجاناً من NuGet (system.text.json 8.0.5، lib/netstandard2.0/System.Text.Json.dll) واتحط في Assets/Plugins/.
- إعادة الفتح: rc=0، "Exiting batchmode successfully now!" — المشروع بيفتح والكود كله بيجمع من غير أخطاء (لوج logs/unity-batchmode-open4.log).
- APK لسه مش ممكن: مفيش أي Scene في Assets (لا .unity ولا prefabs للعبة) وEditorBuildSettings m_Scenes فاضية؛ المشروع سكربتات + لوجو بس. اللي ناقص لبناء APK: إنشاء Scene (ملعب/لاعبين/UI) وربط السكربتات بيها وإضافتها للـBuild Settings، وبعدها Build Android.
- ملحوظة: Unity ولّد ProjectSettings/ و.meta files وعدّل Packages/manifest.json + packages-lock.json (git status ~26 ملف) — دي ملفات مشروع طبيعية، ما اتعملش commit ولا push.

## 2026-12-30 ~19:25-20:00 Cairo — المشهد اتبنى، APK واقف على Gradle
- اتبنى مشهد لعب أساسي برمجياً (Assets/Editor/SceneAndBuild.cs + MatchBootstrap.cs): Assets/Scenes/MatchScene.unity — ملعب 105×68 بخطوط ودائرة منتصف ومناطق جزاء، مرميان بقوائم وعارضة وشبك شفاف، 22 لاعب كبسولات (أحمر/أزرق، حراس أصفر/أخضر) بتشكيل 4-4-2، كرة بفيزياء BallPhysicsController، كاميرا بث + CameraRig، إضاءة، Canvas بنتيجة وساعة وأزرار PASS/SHOOT/SWITCH مربوطة بـFCMobileControlsController، وربط GameManager/PitchInput/MatchAI (22 لاعب) بالمراجع. SCENE_BUILD_OK في اللوج.
- أصول Kenney CC0 دخلت المشروع: Art/Kenney/groundGrass_mown.png (أرضية)، Audio/Kenney/impactSoft_medium_000.ogg (ركلة) + impactMetal_medium_000.ogg (عارضة).
- إصلاح مكتبات: System.Text.Json كان ناقص تبعياته؛ اتجابت رسمياً مجاناً من NuGet (Encodings.Web, Bcl.AsyncInterfaces, Buffers, Memory, Unsafe, Threading.Tasks.Extensions, Numerics.Vectors — netstandard2.0) في Assets/Plugins/، وبعدها الكود جمع نضيف.
- إعدادات أندرويد: package com.footballempire.career، minSdk 24، targetSdk 34، Landscape. IL2CPP/ARM64 اتجرب واتوقف (تجميع C بطيء جداً على الجهاز، 360/1563 في ~17 دقيقة) واتبدل Mono/ARMv7 لنسخة التجربة.
- ⛔ APK ما اتبناش: Gradle daemon بيموت فوراً بعد ما يبدأ في بيئة الجهاز («Could not dispatch a message to the daemon» / Broken pipe) في كل المحاولات (Unity batchmode ويدوي، daemon/no-daemon، ذاكرة 512M-4G، GRADLE_USER_HOME بديل). قبله اتحل عائق sdkmanager --list (فشل تحديث قائمة الحزم عبر البروكسي) بغلاف مؤقت اتشال بعدها ورجع الأصلي. اللوجات logs/unity-build-apk*.log وgradle-manual.log.
- اللي ناقص: (1) بناء APK — يحتاج بيئة Gradle شغالة (جهاز محمد أو إصلاح بيئة الجهاز)؛ المشروع جاهز للبناء بضغطة من Unity Hub. (2) Mixamo/Sketchfab/Freesound محتاجة حسابات محمد وموافقته — ما اتعملش أي حساب. (3) دفع التعديلات لـGitHub محتاج دخول مصادق.
- كل التعديلات محلية في repo/، ما اتعملش commit ولا push ولا أي دفع.

## 2026-12-30 ~20:28-20:32 Cairo — ✅ أصول Sketchfab/Mixamo/Freesound اتجمعت محلياً
- محمد عمل حساب Sketchfab بنفسه ونزّل النماذج التلاتة من موبايله (المتصفح عندنا اترفض كروبوت في تحقق Epic/hCaptcha)، ورفعها على Drive (فولدر 1jIkSSSP6OjZxRxavROTZcXiR4Y--S79i). اتنزّلت بـhatch_gws_cli لـ`assets/sketchfab/` واتأكدت بـ`unzip -l` و`unzip -t` (من غير أخطاء):
  - `euro_arena_stadium.zip` — 78,944,943 بايت — Euro Arena Soccer Stadium (Euro 2020) by alplaleli (CC BY) — جواه `source/EuroArena.rar` + 9 textures.
  - `football_goal_modern.zip` — 116,855,510 بايت — Football Goal - Modern by dg samples/@dgsamples (CC BY) — جواه `source/FootballGoa_Modern_Fbx.zip` + 14 textures.
  - `soccer_ball.zip` — 5,822,325 بايت — Soccer Ball by typhomnt (CC BY) — جواه `source/Ball.zip` + 8 textures.
- Mixamo: الحركات الست FBX اتنسخت بأسماء نضيفة لـ`assets/mixamo/` (Soccer_Pass, Soccer_Penalty_Kick, Goalkeeper_Diving_Save, Goalkeeper_Catch, Running, Soccer_Tackle — مجموع ~11MB).
- Freesound: الأصوات الخمسة CC0 اتنسخت بأسماء نضيفة لـ`assets/freesound/` (stadium_crowd_cheer, goal_crowd_cheer, soccer_kick, referee_whistle, post_hit_metallic — مجموع ~17MB).
- LICENSES.md اتحدّث بنسب CC BY التلاتة ونص Credits جاهز، وقوائم Mixamo/Freesound بمصادرها. مفيش دفع، مفيش push.
- اللي فاضل: دمج الأصول دي في مشهد Unity (فك ZIPs/RAR، استيراد، ربط الحركات/الأصوات، شاشة Credits)، وUnity Asset Store المجاني، وبناء APK (واقف على Gradle في بيئة الجهاز).

## 2026-12-30 ~21:26-21:33 Cairo — ✅ APK اتبنى (يدوياً بدون Gradle)
- سبب فشل Gradle اتشخّص: الـdaemon بيبدأ ويسمع على localhost، لكن بيتم قتله فور اتصال العميل بيه في بيئة الجهاز (Broken pipe / Could not dispatch a message to the daemon) — اتجرب daemon/no-daemon، ذاكرة 256M-4G، TMPDIR/GRADLE_USER_HOME بديل، إلغاء البروكسي، setsid/nohup، native/instrumentation off — كله نفس النتيجة حتى مع `gradle help` فاضي. اللوجات logs/gradle-info.log وgradle-manual*.log.
- الحل: بناء APK يدوياً بأدوات Android SDK الرسمية من المشروع المُصدَّر (Library/Bee/Android/Prj/Mono2x/Gradle): تبعيات AndroidX/games/billing اتجابت رسمياً مجاناً من Google Maven + kotlin-stdlib من Maven Central (manual-apk/deps)، aapt2 compile/link، javac (R.java + UnityPlayerGameActivity)، d8 dex، تجميع assets/bin/Data + lib/armeabi-v7a، zipalign، apksigner بمفتاح debug. السكربت manual-apk/build_apk.sh، اللوج logs/manual-apk-build.log.
- الناتج: build/FootballEmpire.apk — 43MB، com.footballempire.career v1.0، minSdk 24، targetSdk 34، Mono/ARMv7، توقيع v2/v3 متحقق (apksigner verify)، label Football Empire. نسخة تجربة debug — مش موقعة بمفتاح نشر.
- ملحوظة: الأصول الجديدة (Mixamo/Freesound/Sketchfab) لسه ما دخلتش المشهد؛ الـAPK ده بالمشهد الأساسي + Kenney. دمجها وإعادة البناء بنفس السكربت بعد تصدير Unity من جديد.
- مفيش دفع، مفيش push.

## Mohammed game spec 2026-12-30 21:51
Opening: epic motivational song/intro, then choose career: Manager / Player / Goalkeeper / Club President. Each career its own menus. Player: choose position, name, number, nationality, starting league. Leagues fictional names (rights), tiers: 4th division, 3rd, 2nd, Premier. Transfers system, everything included.
Quality bar: acceptable free game, not ugly/cheap graphics, fun to play. Manager career: budget, signings/transfers, high-level work. Clone feel of big football career games.
Added 2026-12-30: save progress, league table/results, training/player development, injuries/suspensions, trophies/awards, settings sound + Arabic/English. Commentary postponed (Mohammed: سيبك من المعلق دلوقتي).

## 2026-12-30 ~21:33-22:16 Cairo — ✅ الأصول دخلت المشهد + APK جديد على Drive
- الـAPK الأساسي اترفع الأول على Drive فولدر «Football Empire» (1FFQCAdntWfvjiZ86TpbieICjO4NtAW2j) anyone-with-link، ملف 15bYA3WM5JCueeC-RI4UMUkdI8AA78Wtu، وبعد الدمج اتحدّث في مكانه بنفس اللينك: https://drive.google.com/file/d/15bYA3WM5JCueeC-RI4UMUkdI8AA78Wtu/view?usp=drivesdk — الحجم 64,892,135 بايت، MD5 a9d17187e1b535d8e71472fa8d9b2520 مطابق محلي/Drive، anyone-with-link reader مؤكدة. نسخة الأساسي محفوظة محلياً build/FootballEmpire-v1-basic.apk.
- الدمج (Assets/Editor/AssetIntegration.cs + SceneAndBuild.cs): استاد EuroArena (Sketchfab CC BY alplaleli) حوالين الملعب 300×296م، ارتفاع ~63م، الأرضية العملاقة Plane.008 اتشالت؛ مرمى Football Goal - Modern (CC BY dg samples) عند الطرفين بمقاس 7.32×2.29م والقوائم البدائية باقية للفيزياء/الصوت؛ كرة Soccer Ball (CC BY typhomnt) قطر 0.44م فوق كرة الفيزياء بخاماتها؛ 22 لاعب Mixamo (Running loop + Pass/PenaltyKick/Tackle/GK Dive/GK Catch triggers، سرعة الجري من الفيزياء، زرار TACKLE جديد، الحارس بيعمل Catch لما الكرة تقرب)؛ أصوات Freesound CC0 (جمهور loop، صافرة بداية/بعد الجون، هتاف جون، ركلة، ارتطام قائم)؛ شاشة CREDITS فيها نسب CC BY التلاتة + Mixamo/Freesound/Kenney.
- الأصول اتجهزت للموبايل: textures الاستاد/المرمى ≤1024 JPG، الكرة ≤512، الأصوات OGG مقصوصة (هتاف 8ث، صافرة 2ث، قائم 1.5ث). المشهد اتبنى SCENE_BUILD_OK من غير أخطاء كود (logs/integrate-scene.log).
- إعادة البناء بنفس الطريقة اليدوية: Unity صدّر المشروع (116MB assets) وGradle وقف كالعادة، وmanual-apk/build_apk.sh طلّع build/FootballEmpire.apk (62MB، com.footballempire.career v1.0، minSdk24/target34، Mono/ARMv7، توقيع debug v2/v3 متحقق، aapt2 badging سليم).
- ملحوظات أداء/حدود: الاستاد 1.1M مثلث + اللاعبين 49K×22 + المرمى 180K×2 — تقيل على موبايلات ضعيفة، ما اتجربش على جهاز حقيقي هنا؛ نسخة debug مش موقعة نشر. مفيش دفع، مفيش push.

## 2026-12-30 ~22:18-22:25 Cairo — ✅ قوائم المهن اتبنت + APK جديد على Drive
- CareerMenuController.cs (IMGUI، بيظهر تلقائياً فوق مشهد الماتش وبيوقف الماتش في القوائم): مقدمة حماسية (عنوان متحرك + هتاف جمهور Freesound، مش أغنية مرخصة)، اختيار مهنة مدرب/لاعب/حارس/رئيس نادي، إنشاء لاعب (اسم/مركز/رقم/جنسية/دوري/نادي)، دوريات وهمية 4 درجات (رابعة/تالتة/تانية/ممتاز، 8 أندية وهمية لكل درجة)، ميزانية مدرب/رئيس + انتقالات شراء، حفظ تقدم PlayerPrefs JSON، جدول دوري + محاكاة أسبوع وموسم (صعود/هبوط)، تدريب يرفع التقييم، إصابات وإيقافات في الفريق، كؤوس عند الفوز بالدوري، إعدادات عربي/إنجليزي (خط Noto Kufi Arabic OFL + مشكّل عربي) وصوت.
- حدود صريحة: القوائم IMGUI بسيطة الشكل، محاكاة الأسبوع أرقام عشوائية موزونة مش محرك كامل، نتيجة الماتش الـ3D مش مربوطة بالجدول (الجدول بيتحرك بـSIM WEEK)، ما اتجربتش على موبايل حقيقي.
- بناء: Unity صدّر (لازم إلغاء البروكسي عشان sdkmanager) وGradle وقف كالعادة، manual-apk/build_apk.sh طلّع build/FootballEmpire.apk — 65,252,946 بايت، MD5 7d41feb624fd7498cbcdfe510c1dc4c1، توقيع debug v2/v3 متحقق، Assembly-CSharp جواه CareerMenuController متأكد بـstrings.
- Drive: اتحدّث في مكانه نفس اللينك https://drive.google.com/file/d/15bYA3WM5JCueeC-RI4UMUkdI8AA78Wtu/view?usp=drivesdk anyone-with-link، MD5 مطابق. نسخة الأصول السابقة build/FootballEmpire-v2-assets.apk. مفيش دفع، مفيش push.
Mohammed 2026-12-30: compatible all Android, quality auto-scales with device power.

## 2026-12-30 ~23:10 Cairo — ✅ إصلاح كراش الموبايل (ARM64)
- محمد جرّب على موبايله Xiaomi: «يستمر التطبيق في التوقف» وقال لا يتوافق مع إصدار أندرويد.
- السبب: الـAPK كان Mono/armeabi-v7a بس (32-bit، من غير arm64-v8a) — SceneAndBuild.cs كان بيفرض Mono2x + ARMv7 في كل بناء ويرجّع أي تعديل في ProjectSettings. موبايلات حديثة كتير 64-bit only فالتطبيق بيقع/مش متوافق.
- الإصلاح: SceneAndBuild.cs بقى IL2CPP + ARMv7|ARM64 (Il2Cpp Debug + OptimizeSize عشان وقت التجميع)، وmanual-apk/build_apk.sh بقى ياخد من Prj/IL2CPP، يحافظ على المعماريتين، يجرّد رموز debug بـllvm-strip، ويضغط المكتبات (extractNativeLibs=true). versionCode 2 / versionName 1.1 عشان يثبت فوق القديم.
- التحقق: aapt2 badging = com.footballempire.career v2/1.1، minSdk24/target34، native-code 'arm64-v8a' 'armeabi-v7a'، libil2cpp/libunity/libmain/lib_burst_generated في المعماريتين، apksigner v2/v3 true، zipalign -c سليم.
- الناتج build/FootballEmpire.apk — 91,641,348 بايت (88MB)، MD5 e69d8d26b6727caa69af7d59bff2eba4. اتحدّث على Drive في مكانه نفس اللينك https://drive.google.com/file/d/15bYA3WM5JCueeC-RI4UMUkdI8AA78Wtu/view?usp=drivesdk anyone-with-link، MD5/حجم مطابقين. النسخة القديمة build/FootballEmpire-v3-menus-armv7.apk.
- حدود: لسه ما اتجربش على جهاز حقيقي هنا — تجربة محمد هي الحكم؛ IL2CPP Debug أبطأ/أكبر من Release (اتختار عشان وقت التجميع على الجهاز)، نسخة debug مش موقعة نشر، مفيش push.

## 2026-12-30 ~23:33 Cairo — إصلاح كراش تاني (R classes + manifest merge)
- محمد جرّب نسخة ARM64 على Xiaomi ولسه «يستمر التطبيق في التوقف». فحص عميق للبناء اليدوي مقابل تصدير Unity/Gradle:
  - **السبب الرئيسي:** الـdex كان بيشاور على 54 كلاس R بتاعة مكتبات (androidx.activity/appcompat/lifecycle/gms...) و36 منهم مش معرّفين أصلاً — البناء اليدوي كان بيولّد R بتاع التطبيق بس، وGradle بيولّد R لكل مكتبة. UnityPlayerGameActivity بيرث GameActivity/ComponentActivity فالكراش فوري عند الفتح (NoClassDefFoundError).
  - مانيفستات المكتبات ما كانتش مدموجة: InitializationProvider (emoji2/lifecycle)، ProxyBillingActivity، GoogleApiActivity، خدمات datatransport، صلاحيات BILLING/ACCESS_NETWORK_STATE، queries البيلينج.
  - ملفات .resource كانت مضغوطة في الـzip وGradle بيخليها stored (noCompress) عشان Unity يعملها mmap.
- الإصلاح في manual-apk/build_apk.sh: aapt2 link بـ--extra-packages لكل باكدجات الـAAR + com.unity3d.player (توليد R للمكتبات)، دمج مدخلات المانيفست الناقصة يدوياً، .resource/.obb/.bundle/.unity3d/.ress/.unityexp stored وباقي الأصول مضغوطة، strip-engine-code=true وWindowManager meta زي التصدير، versionCode 3 / versionName 1.2.
- التحقق: مراجع R في الـdex النهائي 326 وكلها معرّفة (missing=0؛ القديمة 36 ناقصة)، aapt2 badging com.footballempire.career v3/1.2 minSdk24/target34 native arm64-v8a+armeabi-v7a، apksigner v2/v3 true، zipalign -c سليم، .resource stored.
- الناتج build/FootballEmpire.apk — 92,071,592 بايت (88MB)، MD5 eab566ade176ba855dade4fab1f58f78. اتحدّث على Drive في مكانه نفس اللينك https://drive.google.com/file/d/15bYA3WM5JCueeC-RI4UMUkdI8AA78Wtu/view?usp=drivesdk anyone-with-link، الحجم/MD5 مطابقين. نسخة الكراش محفوظة build/FootballEmpire-v4-arm64-crash.apk.
- حدود صريحة: لسه ما اتجربش على جهاز حقيقي هنا. لو وقع تاني، لازم نشوف «عرض الملخص» من شاشة الكراش أو logcat عشان نعرف السبب بدل التخمين. نسخة debug، مفيش push.
Mohammed: add game logo icon (official logo docs/assets/football_empir_logo.jpg) to APK launcher icon.

## 2026-12-31 ~01:50-02:00 Cairo — إصلاح كراش Lifecycle (NoSuchMethodError getTargetState)
- محمد بعت ملخص الكراش من Xiaomi: `NoSuchMethodError: No virtual method getTargetState()Lifecycle$State; in Lifecycle$Event` من `androidx.startup.InitializationProvider` → `ProcessLifecycleInitializer`.
- السبب: fetch_deps.py كان بياخد أول نسخة يقابلها لكل مكتبة (first-wins) بدل أعلى نسخة زي Gradle، فالـAPK كان مخلوط: lifecycle-common 2.0.0 + livedata(-core) 2.0.0 + process 2.4.1 + viewmodel(-savedstate) 2.5.1 + runtime 2.6.1. دالة getTargetState موجودة من lifecycle-common الأحدث ومش في 2.0.0، فالكراش فوري عند الفتح.
- الإصلاح: manual-apk/deps-resolved/ = نفس مجموعة المكتبات موحّدة على أعلى نسخ مطلوبة: عيلة lifecycle كلها 2.6.1 (common/livedata/livedata-core/process/runtime/viewmodel/viewmodel-savedstate)، arch core-common/core-runtime 2.2.0، collection 1.1.0، annotation/annotation-experimental 1.3.0، core-ktx 1.8.0، profileinstaller 1.3.0 (+مانيفست ProfileInstallerInitializer/Receiver)، concurrent-futures 1.1.0، play-services-basement 18.9.0، kotlin-stdlib 1.8.22، coroutines-core-jvm 1.6.4، listenablefuture/annotations. build_apk.sh بقى يستخدم deps-resolved، versionCode 4 / versionName 1.3.
- إصلاح إضافي أثناء الفحص: ملفات libs/*.jar جوه الـAARs (emoji2 repackaged.jar — كلاسات flatbuffer) ما كانتش بتدخل الـdex؛ build_apk.sh بقى يضمّنها في javac وd8.
- التحقق: javap بيوري getTargetState معرّفة في lifecycle-common 2.6.1، وdexdump للـdex النهائي: 7460 كلاس معرّف، صفر تعريفات مكررة، Lifecycle$Event.getTargetState معرّفة كـvirtual method، والمراجع غير المعرّفة الوحيدة AssetPackManager/Listener (مراجع اختيارية في unity-classes.jar، مش تبعية معلنة في تصدير Unity). aapt2 badging v4/1.3 minSdk24/target34، zipalign سليم، apksigner v2/v3 true، arm64-v8a+armeabi-v7a.
- الناتج build/FootballEmpire.apk — 92,563,112 بايت، MD5 413bbf8b23837e2c594c4e0225f98907. اتحدّث على Drive في مكانه نفس اللينك https://drive.google.com/file/d/15bYA3WM5JCueeC-RI4UMUkdI8AA78Wtu/view?usp=drivesdk anyone-with-link، الحجم/MD5 مطابقين. نسخة الكراش محفوظة build/FootballEmpire-v5-lifecycle-crash.apk.
- حدود صريحة: لسه ما اتجربش على جهاز حقيقي هنا — تجربة محمد هي الحكم. نسخة debug، مفيش دفع، مفيش push.

## 2026-12-31 ~02:05-02:10 Cairo — إصلاح كراش libgame.so + لوجو اللعبة
- محمد بعت ملخص الكراش: `UnsatisfiedLinkError: dlopen failed: library "libgame.so" not found` من UnityPlayerGameActivity.
- السبب: UnityPlayerGameActivity بيعمل System.loadLibrary("game")، وlibgame.so بيتبني بـCMake externalNativeBuild أثناء Gradle من unityLibrary/src/main/cpp/GameActivity (مع prefab game-activity_static) — البناء اليدوي كان بيعدي الخطوة دي فالمكتبة مش موجودة أصلاً في الـAPK. نفس الكلام libswappywrapper.so من cpp/FramePacing.
- الإصلاح في manual-apk/build_apk.sh: تجميع libgame.so + libswappywrapper.so بـNDK clang++ للمعماريتين (arm64-v8a + armeabi-v7a، API24، prefab includes/static libs من AARs games-activity-4.4.2/games-frame-pacing-1.10.0)، نسخ libc++_shared.so من NDK sysroot، كل المكتبات الأصلية (libgame/libunity/libil2cpp/libmain/lib_burst_generated/libswappywrapper/libc++_shared) stored من غير ضغط وzipalign -p page-aligned، extractNativeLibs=true في المانيفست. versionCode 5 / versionName 1.4.
- اللوجو: أيقونة اللانشر اتولدت من اللوجو الرسمي repo/docs/assets/football_empir_logo.jpg (1024×1024) لكل الكثافات mdpi→xxxhdpi app_icon + adaptive foreground/background.
- التحقق: unzip -lv كل .so Stored في المعماريتين، aapt2 badging v5/1.4 minSdk24/target34 native arm64-v8a+armeabi-v7a icon adaptive، xmltree extractNativeLibs=true، zipalign -c -p ناجح، apksigner v2/v3 true، أيقونة xxxhdpi مطابقة للوجو (MSE 8.37 من إعادة التحجيم).
- الناتج build/FootballEmpire.apk — 215,022,878 بايت (205MB، كبر عشان المكتبات stored)، MD5 04211d9310ce6beac55c34e62e913790. اتحدّث على Drive في مكانه نفس اللينك https://drive.google.com/file/d/15bYA3WM5JCueeC-RI4UMUkdI8AA78Wtu/view?usp=drivesdk anyone-with-link، الحجم/MD5 مطابقين. نسخة الكراش محفوظة build/FootballEmpire-v6-libgame-crash.apk.
- حدود صريحة: لسه ما اتجربش على جهاز حقيقي هنا — تجربة محمد هي الحكم. نسخة debug، مفيش دفع، مفيش push.

## 2026-12-31 ~02:20-02:32 Cairo — إصلاح الشاشة الزرقاء (الكاميرا بتجري ورا الكرة)
- محمد جرّب v1.4: اللعبة فتحت والقوائم شغالة، لكن الماتش شاشة زرقاء فاضية (UI بس، لا ملعب ولا لاعبين).
- التحقق: رندر المشهد في المحرر (xvfb + RenderTexture) أظهر الملعب والاستاد واللاعبين موجودين وبيرندروا (241 renderer، صورة scene-probe.png) — المشهد سليم. السبب runtime: ركلة AI كانت Impulse بقوة 25 على كرة 0.43كجم = سرعة ~58م/ث، الكرة بتطير بره الاستاد وتقع للأبد (مفيش reset بره الملعب إلا الجون)، والكاميرا بتتبعها (y=14، z=ball.z-22) فبتبص على سما فاضية.
- الإصلاح: BallPhysicsController — القوة بقت سرعة م/ث مباشرة (max 30)، cooldown ركلات 0.4ث، reset تلقائي لسنتر الملعب لو الكرة خرجت (|x|>60 أو |z|>44 أو y<-2 أو NaN). CameraRigController — تتبع مقيد جوه الملعب (x ±42، z ±20، y 0-3)، كاميرا بث أبعد وأعلى (y=20، z-38)، NaN-safe، smoothing بـunscaledDeltaTime. SceneAndBuild — أرضية خضراء سادة + خطوط قص عشب بدل texture غريب سماوي، الاستاد ما يرميش ظل (مثلثات ظل عملاقة + أداء)، كاميرا بداية (0,20,-38) FOV55 far600.
- ملحوظة: رخصة Unity كانت وقعت (license none) واتفعّلت تاني Personal قبل البناء.
- بناء: Unity صدّر SCENE_BUILD_OK وGradle وقف كالعادة، manual-apk/build_apk.sh (versionCode 6 / 1.5) طلّع build/FootballEmpire.apk — 205MB، MD5 3177d9abaf3df108320a1fc6e473d2a2، aapt2 v6/1.5 minSdk24، zipalign -p سليم، توقيع v2/v3. اتحدّث على Drive نفس اللينك https://drive.google.com/file/d/15bYA3WM5JCueeC-RI4UMUkdI8AA78Wtu/view?usp=drivesdk. نسخة الشاشة الزرقاء build/FootballEmpire-v7-bluesky.apk.
- حدود صريحة: لسه ما اتجربش على جهاز حقيقي هنا — تجربة محمد هي الحكم. جودة بصرية لسه أساسية (لاعبين بلون واحد، قوائم IMGUI). نسخة debug، مفيش دفع، مفيش push.

## 2026-12-31 ~02:33-02:52 Cairo — دمج حزمة Antigravity Fixed
- الحزمة اتراجعت: 80 ملف سكربتات/مشهد/لوجو، مفيش شبكة/تنفيذ خارجي. اتدمجت مع الحفاظ على Mixamo players/EuroArena stadium/goal/ball/Freesound.
- إصلاحات: كاميرا بث (0,19,-34) FOV46 داخل الاستاد + MatchSceneDiagnosticAndRepair (إخفاء blockers سالبة المقياس، رفع MowingStripes y=0.025، كاميرا واحدة/culling)، قوائم CareerMenuController uGUI احترافية باللوجو، AndroidAutoQualityManager (Low/Medium/High حسب RAM/cores + thermal step-down)، RealisticPlayerBuilder/VirtualJoystick، حفظ آمن.
- SceneAndBuild.cs اتحدّث بنفس قيم الكاميرا/الخطوط + diagnostic عشان إعادة توليد المشهد ما ترجعش الباج.
- بناء: Unity export (بدون بروكسي) SCENE_BUILD_OK صفر أخطاء كود، Gradle فشل كالعادة، manual-apk/build_apk.sh نجح. versionCode 7/1.6، minSdk24/target34، arm64+armv7، libgame/libil2cpp موجودين، توقيع v2/v3.
- APK 215,792,930 بايت MD5 e212933b18f67d1bf1fb7831da2c63e8 اتحدّث على Drive نفس اللينك https://drive.google.com/file/d/15bYA3WM5JCueeC-RI4UMUkdI8AA78Wtu/view?usp=drivesdk حجم/MD5 مطابقين. نسخة السما الزرقا build/FootballEmpire-v7-bluesky.apk.
- حدود: لسه ما اتجربش على جهاز حقيقي هنا — تجربة محمد الحكم. debug، مفيش دفع/push.

## 2026-12-31 ~16:08 Cairo — النسخة النهائية v1.7 (PLAY MATCH + QA لقطات محرر)
- السبب الجذري لعدم فتح المباراة: activeInputHandler=0 (إدخال قديم) مع InputSystemUIInputModule فأزرار uGUI ميتة. اتصلح: activeInputHandler=2 + StandaloneInputModule + EnsureEventSystem + EnterMatch محمي try/finally بيفتح المباراة دايماً + إخفاء Canvas المباراة (نتيجة/PASS/SHOOT/CREDITS) ورا القوائم وإظهاره في المباراة بس + خلفية قائمة معتمة.
- تحسينات نهائية: اختيار عربي/EN من شاشة البداية، إضاءة/ألوان ملعب أغمق ودائرة منتصف صحيحة، كاميرا بث أقرب، لاعب Mixamo أطول 1.92م بظلال (خامة واحدة فاللون لون الفريق)، حماية حفظ قديم (قوائم null/جداول فاضية تتبني)، شاشة بداية ظاهرة فوراً، بطاقات KPI، عدم تكدس الصفحات.
- QA محرر (FinalQa.cs + xvfb): لقطات مباراة/بداية/رئيسية/مهن/Hub/جدول/إعدادات في repo/unity/qa-final/ + qa-final-contact-sheet.jpg — كل الصفحات QA_PAGE_OK، 246 renderer.
- بناء: Unity export SCENE_BUILD_OK صفر أخطاء كود (Gradle فشل كالعادة)، manual-apk نجح. v1.7 versionCode 8، minSdk24، arm64+armv7، libgame/libil2cpp موجودين، zipalign وتوقيع v2/v3 سليمين.
- APK 215,825,698 بايت MD5 ba9b1dc37c3ec239711fbb38497fe056 اتحدّث على Drive نفس اللينك https://drive.google.com/file/d/15bYA3WM5JCueeC-RI4UMUkdI8AA78Wtu/view?usp=drivesdk حجم/MD5 مطابقين.
- حدود: لسه ما اتجربش على موبايل حقيقي هنا — تجربة محمد الحكم. debug، مفيش دفع/push.

## 2026-12-31 ~18:13 Cairo — v1.8 Antigravity upgrade (FC buttons/kits/walkout/RTL/tele)
- أزرار FC Mobile دائرية يمين: هجوم تسديد(شحن بالضغط)/تمرير/بينية/سرعة، دفاع ضغط/تبديل/احتواء/مدافع 2، بتتبدل حسب الاستحواذ، أزرار المشهد المستطيلة مخفية.
- لاعبين: قميص+خط دهبي+رقم ظهر كبير، شورت، شرابات، وش/شعر متنوع/عيون/إيدين/حذاء مربوطين بعظام Mixamo (MatchUpgradeController، 306 followers).
- دخلة فريقين 4.2ث: شعارات أندية مولدة + VS + أسماء + الدرجة/الأسبوع، اللاعبين مصطفين في السنتر، زرار ابدأ المباراة للتخطي.
- عربي: سبب التقطيع إن Noto Kufi مفيهوش presentation forms؛ الخط اتبدل Noto Sans Arabic Bold (OFL) والحروف بقت متصلة في لقطات QA.
- جرافيك: ملعب أغمق بخطوط قص، لوحات إعلانات، بنوك جمهور، كشافات، ضباب خفيف، AA2، كاميرا تلي FOV41، مرمى واحد (الموديل بالشبكة، البدائي مخفي).
- QA محرر: qa-v18-contact-sheet.jpg + qa-final/ (مباراة/لاعب/أزرار/Hub) كل الصفحات OK صفر أخطاء كود. ملحوظة: بنوك الجمهور لسه مش باينة بوضوح في لقطة البث (ورا مقاعد الاستاد)، واللاعب لسه إجرائي مش واقعي فوتوغرافياً.
- بناء: Unity export (لازم إلغاء البروكسي) + manual-apk. v1.8 versionCode 9، 216,038,690 بايت MD5 2c0fe0bc945de37bc62d2b938065963b، توقيع v2/v3، اتحدّث Drive نفس اللينك حجم/MD5 مطابقين. لسه ما اتجربش على موبايل حقيقي هنا.

## 2026-12-31 ~19:12 Cairo — v1.9 GDD data integration
- بيانات GDD محمد (Doc+Sheet): 8 أندية مصرية خيالية في الدوري الممتاز + 128 لاعب (16/نادي) + معلمات توازن، في GddData.cs + Resources/gdd_league.json + gdd_balance_params.csv، مربوطة بالجدول/الفريق/الانتقالات/المحاكاة/الترقية.
- ترخيص Unity كان غير مفعّل، اتفعّل Personal مجاناً.
- QA محرر FinalQa: كل الصفحات QA_PAGE_OK، 594 renderer، صفر أخطاء كود. لقطات qa-v19-gdd-contact-sheet.jpg (جدول الدرجة الرابعة فاضي في QA لعدم وجود حفظ).
- بناء Unity export SCENE_BUILD_OK (Gradle فشل كالعادة) + manual-apk. v1.9 versionCode 10، 216,190,478 بايت MD5 6cba3feb9ad2784b67e333a28f355de5، توقيع v2/v3، minSdk24، arm64+armv7.
- اتحدّث Drive نفس اللينك https://drive.google.com/file/d/15bYA3WM5JCueeC-RI4UMUkdI8AA78Wtu/view?usp=drivesdk حجم/MD5 مطابقين. لسه ما اتجربش على موبايل حقيقي هنا.

## 2027-01-01 ~15:37 Cairo — v2.1 Phase 2 gameplay (11v11 laws + decisive moments)
- فحص v2.0: 11v11 موجودة أصلاً (GK+10 لكل فريق) + AI تشكيلات + صعوبة داخلية، لكن بدون قوانين/لحظات حاسمة/رأسيات، والصعوبة والتشكيل مش مربوطين باختيار اللاعب، والكرة مش بتتلعب مع الحامل.
- جديد MatchPhase2Controller.cs (runtime-spawn، المشهد ما اتلمسش): قوانين كاملة — ركلة بداية بتشكيل، رمية تماس، ركنية، ركلة مرمى، ركلة حرة، ركلة جزاء، تسلل (لقطة لحظة التمرير)، أخطاء/بطاقات/طرد، أفضلية، شوط ثانٍ + تبديلات تلقائية (لياقة). لعب: دريبل بلمسات، استلام أول، قطع/سرقة، تصدي حارس (إمساك/إبعاد)، عرضيات + رأسيات (زر CROSS جديد)، لياقة/ستامينا، إحصائيات مباشرة (استحواذ/تسديد/أخطاء/ركنيات).
- لحظات حاسمة: 4 سيناريوهات (تعادل/فوز/حفاظ على تقدم/ريمونتادا) من الدقيقة 72-82، هدف معلن + نجوم، ولا تؤثر على جدول الدوري. دخول من القائمة الرئيسية أو الإعدادات.
- إعدادات جديدة محفوظة: الصعوبة 4 مستويات، التشكيل 6 (4-3-3/4-4-2/4-2-3-1/3-5-2/5-3-2/4-1-4-1) والخصم يغير تشكيله كل مباراة، التحكم (فريق كله/لاعب واحد/حارس/مشاهدة)، نوع المباراة، مدة المباراة 3/5/8 دقائق. تمرير بمساعدة تصويب لزميل، تسديد موجه للزاوية، تبديل لاعب بالتناوب + تبديل تلقائي للمستلم.
- تبسيطات معلنة: لا تبديل جهات في الشوط الثاني، الساعة تقف وقت التوقفات، تبديلات تلقائية فقط.
- ترخيص Unity Personal كان سقط، أُعيد تفعيله مجاناً من الحساب المسجل (unity license activate --personal).
- QA محرر FinalQa: كل الصفحات QA_PAGE_OK + QA_PHASE2_OK (قوانين/تشكيلات/صعوبة) صفر أخطاء كود، لقطات qa-phase2-contact-sheet.jpg + repo/unity/qa-final/qa-phase2-decisive.png.
- بناء Unity export SCENE_BUILD_OK (Gradle فشل كالعادة بعد IL2CPP) + manual-apk. v2.1 versionCode 12، 216,616,462 بايت MD5 a6b89bb2de2b466023658905516c1319، توقيع v2/v3، zipalign سليم، minSdk24، arm64+armv7.
- اتحدّث Drive نفس اللينك https://drive.google.com/file/d/15bYA3WM5JCueeC-RI4UMUkdI8AA78Wtu/view?usp=drivesdk حجم/MD5 مطابقين، anyone-with-link. لسه ما اتجربش على موبايل حقيقي هنا — تجربة محمد هي الحكم.

## 2027-01-01 ~16:53 Cairo — v2.2 Phase 3 career progression
- جديد CareerMenuController.Phase3.cs (partial): 3 خانات حفظ آمنة (checksum+backup لكل خانة، ترحيل الحفظ القديم لخانة 1) + تصدير/استرجاع كود FE3 من الحافظة + حذف خانة.
- قدرات مفصلة (سرعة/تسديد/تمرير/مراوغة/دفاع/قوة + إمكانات) للاعب والفريق، تدريب متخصص لكل قدرة مع خطر إصابة عند انخفاض اللياقة، إصابات بأنواع ومدة، معنويات.
- عقود: تجديد لاعبين (مكافأة+مرتب أعلى)، انتهاء عقود = خروج مجاني وإعارات ترجع وتصعيد ناشئين أكاديمية، عقد اللاعب (مرتب شخصي/مدخرات/شرط جزائي/تفاوض).
- انتقالات: عروض واردة (ليك أو للاعب فريق) قبول/رفض/طلب +30%، انتقالك لنادٍ جديد بمرتب أعلى، لاعبون أحرار في السوق.
- مالية: سجل أسبوعي (تذاكر حسب السعر/المزاج + راعي - مرتبات)، 3 عروض رعاة بعقود ومكافأة هدف، مجلس إدارة (ثقة+هدف موسم+مراجعة نهاية موسم)، مزاج جماهير وسعر تذكرة قابل للتغيير.
- أحداث قرارات (6 أنواع) كل ~3 جولات، منتخب وطني (استدعاء حسب التقييم، مباريات جولات 4/8/12، Caps/أهداف)، كأس الإمبراطورية مكملة، إرث (نقاط+سجل مواسم+اعتزال اختياري/إجباري 38 -> مدرب).
- Hub بقى 14 بلاطة + KPI مجلس إدارة/مزاج جماهير. إصلاح ضغط نص صفوف الانتقالات/الفريق.
- QA محرر FinalQa: 17 QA_PAGE_OK (كل الصفحات الجديدة) + QA_PHASE3_OK (تصدير/رفض كود ملعوب/قدرات/إرث/أحداث) صفر أخطاء كود، لقطات qa-phase3-contact-sheet.jpg.
- بناء Unity export SCENE_BUILD_OK (Gradle فشل كالعادة) + manual-apk. v2.2 versionCode 13، 217,009,678 بايت MD5 6e58ca75677028a8ef522f041de90601، توقيع v2/v3، zipalign سليم، minSdk24، arm64+armv7، libgame/libil2cpp موجودين.
- اتحدّث Drive نفس اللينك https://drive.google.com/file/d/15bYA3WM5JCueeC-RI4UMUkdI8AA78Wtu/view?usp=drivesdk حجم/MD5 مطابقين، anyone-with-link. لسه ما اتجربش على موبايل حقيقي هنا — تجربة محمد هي الحكم.

## 2027-01-01 ~21:52 Cairo — v2.3 Phase4 look/sound/performance + Phase5 launch prep
- Phase4: إضاءة نهار/غروب/ليل بتبديل تلقائي، جمهور متحرك ~2980 حسب الجودة، احتفال هدف كونفيتي+بانر، صوت جمهور ديناميكي حسب خطورة الكرة، إعادة شبحية لآخر ثواني، حارس أداء FPS/ظلال/خامات.
- QA محرر: كل الصفحات OK + QA_PHASE2/3/4_OK صفر أخطاء، qa-phase4-contact-sheet.jpg.
- Phase5 launch/ : وصف متجر عربي/EN، خصوصية، Data Safety، checklist، closed test، screenshots، ملاحظات إصدار، تراخيص، AAB/signing — بدون نشر/إعلانات/مدفوع، يحتاج موافقة محمد وحساب مطور مدفوع ومفتاح نشر.
- بناء v2.3 versionCode14، 217,320,974 بايت MD5 4d623f5ce0f8d6183189fb2809d17646، توقيع v2/v3 zipalign، Drive نفس اللينك. لسه ما اتجربتش على موبايل محمد. Antigravity review يحتاج متصفح الأب.

## 2027-01-01 ~22:17 Cairo — v2.4 P0 SUPER hardening (Antigravity P0 acceptance)
- جديد MatchP0SuperController.cs (runtime-spawn watchdog كل 0.5ث): HUD ensureVisible (ScoreBar/Radar/TouchJoystick ما يفضلوش مخفيين/alpha0 أثناء الماتش)، clamp anchors جوه Screen.safeArea لأي نوتش/نسبة شاشة، إخفاء مرمى مكرر (واحد لكل جهة، يتعاد بعد كل restart)، حارس كاميرا (NaN reset لنقطة tele، bounds، near0.5/far350)، فك لمس عالق عند فقدان التركيز/pause (VirtualJoystick.ForceRelease + sprint release).
- QA محرر FinalQa: 16 صفحة QA_PAGE_OK + QA_PHASE2/3/4_OK + QA_P0SUPER_OK safeArea/duplicateGoal/cameraGuard، صفر أخطاء كود، qa-p0super-contact-sheet.jpg. رخصة Unity وقعت واتفعّلت Personal مجاناً.
- بناء Unity SCENE_BUILD_OK (Gradle فشل كالعادة) + manual-apk. v2.4 versionCode15، 217,370,126 بايت MD5 02844d3e9ee857f596b081631cb273df، توقيع v2/v3، minSdk24 arm64+armv7، نسخة محلية build/FootballEmpire-v24-p0super.apk.
- اتحدّث Drive نفس اللينك https://drive.google.com/file/d/15bYA3WM5JCueeC-RI4UMUkdI8AA78Wtu/view?usp=drivesdk حجم/MD5 مطابقين anyone-with-link. لسه ما اتجربتش على موبايل محمد — تجربته الحكم، خصوصاً اللمس المتعدد واختفاء HUD.

## v2.5 Antigravity review fixes (2027-01-02)
- PerformanceGovernor: dynamic resolution per tier (Low .60-.75/30fps, Medium .70-.90/45, High .85-1.0/60 MSAA2) with hysteresis; tier step-down only at resolution floor.
- Audio: -6dB ducking crowd/music under whistle/goal, SFX pitch 0.94-1.06, max 24 real voices, SFX spatialBlend .65 with wide minDistance.
- P0 watchdog: goal full-scene scan cached every 10s (was 2x/sec), overlay cached.
- Manifest: versionCode 16 / 2.5, target+compile SDK 36, BILLING permission removed (zero permissions), zipalign -P 16 verified.
- QA editor: 16 pages + Phase2/3/4 + P0Super + Governor + Audio all OK, zero CS errors. APK 217,402,894 bytes MD5 2d94071444dacc49fc1522183e98779b, Drive same ID size/MD5 matched. Not device-tested; Mohammed phone is first real test, esp. target36 edge-to-edge/safe area.
- Not applicable/deferred: ads/IAP/analytics (not approved), recorded Arabic commentary, AAB/store signing, profiler/device matrix, Cairo TMP (Noto Arabic local already), size 120-150MB target (still 217MB).
