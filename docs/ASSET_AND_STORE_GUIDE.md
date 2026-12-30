# دليل الأصول المجانية والنشر على Google Play وApp Store

## أولاً: مصادر أصول مجانية 100% (مسموح بالاستخدام التجاري غالباً — راجع رخصة كل ملف)
- **الحركات والأنيميشن (3D Animations):** [Mixamo](https://www.mixamo.com/) — مجاني لحركات الجري، الركل، القفز، والتصدي الأساسي.
- **النماذج ثلاثية الأبعاد (Models & Stadiums):** [Sketchfab (CC0)](https://sketchfab.com/), [Kenney Assets](https://kenney.nl/assets), و[Unity Asset Store (Free Filter)](https://assetstore.unity.com/).
- **تعديل النماذج:** [Blender](https://www.blender.org/) — مجاني ومفتوح المصدر.
- **المؤثرات الصوتية والجماهير:** [Freesound (CC0)](https://freesound.org/) و[OpenGameArt](https://opengameart.org/).
- **الواجهات والأيقونات:** [Lucide Icons](https://lucide.dev/) وخطوط Google Fonts (`Cairo` أو `Tajawal` للعربية).

## ثانياً: قائمة تجهيز النشر (Android & iOS)
- [ ] **حقوق الملكية:** التأكد من أن جميع أسماء الأندية واللاعبين والشعارات خيالية 100%.
- [ ] **الخصوصية:** بما أن اللعبة أوفلاين بالكامل، اكتب سياسة خصوصية بسيطة توضح عدم جمع بيانات شخصية.
- [ ] **الأداء:** استهداف 60 FPS على أجهزة Android متوسطة، وضغط الـ Textures (ASTC / ETC2).
- [ ] **Google Play:**
  - حساب Google Play Developer (عند الإطلاق فقط).
  - بناء حزمة **Android App Bundle (`.aab`)** بدلاً من `.apk`.
  - لقطات شاشة (Portrait أو Landscape)، أيقونة `512x512`، وتصنيف عمري (IARC).
- [ ] **App Store:**
  - حساب Apple Developer (عند الإطلاق فقط).
  - بناء نسخة iOS عبر Mac/Xcode أو خدمة بناء سحابية (Unity Build Automation / Codemagic / GitHub Actions macOS).
  - ضبط `PrivacyInfo.xcprivacy` ومتطلبات App Store Review.
