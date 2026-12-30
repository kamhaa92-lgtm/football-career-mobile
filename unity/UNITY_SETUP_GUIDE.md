# دليل تشغيل مشروع Unity Personal (3D URP) — مجاني 100%

تم اعتماد **Unity Personal (3D URP)** كمحرك رسمي للعبة لأنه الأقوى لجرافيك كرة القدم ثلاثي الأبعاد الواقعي على الموبايل (**Android & iOS**)، ومجاني بالكامل حتى إيرادات 200 ألف دولار سنوياً.

## خطوات التشغيل على جهازك (5 دقائق)
1. حمّل وثبّت **Unity Hub** المجاني من [unity.com](https://unity.com/download).
2. ثبّت أحدث نسخة **Unity 6 LTS** مع إضافة **Android Build Support** (ومكوّني OpenJDK وAndroid SDK/NDK المدمجين) لتصدير ملفات `APK` مجاناً لهاتفك.
3. اسحب المستودع من GitHub (`git clone https://github.com/kamhaa92-lgtm/football-career-mobile.git`).
4. افتح المجلد `unity/FootballCareerUnity/` من داخل Unity Hub كمشروع جديد أو قائمة **Add project from disk**.
5. اربط نواة المحاكاة:
   - انسخ ملفات `src/FootballCareer.Core/` إلى `unity/FootballCareerUnity/Assets/Scripts/Core/` **أو** ابنِ `FootballCareer.Core.dll` لـ `netstandard2.1` وضعه في `Assets/Plugins/`.
   - أضف `System.Text.Json` (أو استعمل النسخة المبنية من `dotnet publish -c Release`).
6. لتجربة اللعبة مجاناً على موبايلك Android:
   - افتح `File → Build Profiles → Android → Build` واحفظ ملف `.apk`.
   - ثبّت الملف على هاتفك مباشرة بدون الحاجة لحساب Google Play!

## أصول 3D وأنيميشن مجانية لبدء الجرافيك الواقعي
- **اللاعبين والحركات (جري، تسديد، قفز، تصدي حارس):** [Mixamo](https://www.mixamo.com/) — صدّرها بصيغة `FBX for Unity` واضبط Rig على `Humanoid`.
- **الملعب والمدرجات:** [Sketchfab (CC0)](https://sketchfab.com/) أو [Unity Asset Store (Free)](https://assetstore.unity.com/).
- **الأصوات (جمهور، ركل كرة، صافرة، عارضة):** [Freesound (CC0)](https://freesound.org/).
