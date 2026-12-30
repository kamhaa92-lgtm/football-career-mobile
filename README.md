# FOOTBALL EMPIR

<p align="center">
  <img src="docs/assets/football_empir_logo.jpg" alt="FOOTBALL EMPIR Logo" width="260" />
</p>

لعبة كرة قدم موبايل أوفلاين (Android & iOS) **بلغتين اختياريتين (عربي RTL / إنجليزي LTR)** تجمع **4 مسارات مهنية** فوق نواة محاكاة واحدة بلغة `C#` متوافقة مع **Unity Personal (3D URP)** و**Godot 4 (.NET)**:

1. **مسيرة اللاعب (Player Career)** — تحكم كامل بالفريق أو بلاعبك فقط + تدريب + تعليمات وثقة المدرب.
2. **مسيرة حارس المرمى (Goalkeeper Career)** — تحكم كامل بالفريق أو بحارسك فقط + ارتماء وتصديات وبناء هجمة.
3. **مسيرة المدرب (Manager Career)** — تحكم كامل بالفريق أو مشاهدة فقط + تعديل الخطة والمراكز والتكتيك والتبديلات.
4. **مسيرة رئيس النادي (Club President Career)** — تحكم كامل بالفريق أو مشاهدة فقط + تعيين/إقالة مدرب، رعاة، تذاكر، ملعب، أكاديمية، وصفقات.

## المميزات المضافة
- **ذكاء اصطناعي كامل لـ 22 لاعباً** (`PitchFormationAndAI.cs` + `MatchAIController.cs`) يدعم 6 تشكيلات مع ضغط، تغطية ثانية، انطلاقات هجومية، تمرير ذكي، تسديد، وتمركز/خروج الحارس.
- **4 مستويات صعوبة:** مبتدئ (`Amateur`)، شبه محترف (`Semi-Pro`)، محترف (`Professional`)، أسطوري (`Legendary`).
- **أزرار تحكم مثل FC Mobile:** تبديل تلقائي بين **الهجوم** (`PASS`, `THROUGH`, `SHOOT`, `SPRINT & SKILL`) و**الدفاع** (`SWITCH`, `TACKLE`, `SPRINT`, `2ND DEF`) و**الحارس** (`DIVE L/R`, `RUSH`, `CLAIM`, `DISTRIBUTE`)، مع **محرّر لتغيير مكان وحجم وشفافية كل زر** ووضع اليد اليسرى.

## هيكل المشروع
- `src/FootballCareer.Core/` — مكتبة المحاكاة والـ AI المستقلة (`netstandard2.1`).
- `src/FootballCareer.Cli/` — برنامج تجريبي لعرض المسارات الأربع وتصدير قاعدة البيانات بصيغ `JSON` و`CSV`.
- `tests/FootballCareer.Core.Tests/` — اختبارات وحدة (`xUnit`) لضمان دقة المحاكاة والـ AI والحفظ.
- `data/` — قاعدة بيانات دوري خيالي 100% آمن قانونياً (`league_alpha.json`, `clubs.csv`, `players.csv`, `balance_params.csv`).
- `unity/FootballCareerUnity/` — مشروع **Unity Personal (3D URP)** جاهز مع الشعار والسكربتات — راجع [`unity/UNITY_SETUP_GUIDE.md`](unity/UNITY_SETUP_GUIDE.md).
- `docs/` — وثيقة تصميم اللعبة (`GDD.md`)، الشعار الرسمي (`docs/assets/football_empir_logo.jpg`)، ودليل الأصول المجانية والنشر على المتاجر (`ASSET_AND_STORE_GUIDE.md`).

## التشغيل السريع (مجاني 100%)
```bash
dotnet test   # 15 / 15 tests passing
dotnet run --project src/FootballCareer.Cli
```

لتصدير جداول البيانات الجديدة إلى `data/`:
```bash
dotnet run --project src/FootballCareer.Cli -- --export-data data
```

## الربط مع Unity أو Godot 4
- **Unity Personal:** انسخ مجلد `src/FootballCareer.Core` (أو ملف الـ DLL المبني لـ `netstandard2.1`) داخل `Assets/Scripts/Core/` مع مكتبة `System.Text.Json`.
- **Godot 4 (.NET):** أضف مرجع المشروع (`<ProjectReference>`) مباشرة إلى `FootballCareer.Core.csproj`.
