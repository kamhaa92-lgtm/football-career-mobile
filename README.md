# FOOTBALL EMPIR

لعبة كرة قدم موبايل أوفلاين (Android & iOS) **بلغتين اختياريتين (عربي RTL / إنجليزي LTR)** تجمع **4 مسارات مهنية** فوق نواة محاكاة واحدة بلغة `C#` متوافقة مع **Unity Personal (3D URP)** و**Godot 4 (.NET)**:

1. **مسيرة اللاعب (Player Career)**
2. **مسيرة حارس المرمى (Goalkeeper Career)**
3. **مسيرة المدرب (Manager Career)**
4. **مسيرة رئيس النادي (Club President Career)**

## هيكل المشروع
- `src/FootballCareer.Core/` — مكتبة المحاكاة المستقلة (`netstandard2.1`) شاملة: النماذج، محاكي المباريات (`MatchEngine`)، مجدول الدوري (`LeagueScheduler`)، محرك المسيرات الأربع (`CareerEngine`)، نظام البيانات (`DatabaseLoader`)، والحفظ المحلي أوفلاين (`LocalSaveService`).
- `src/FootballCareer.Cli/` — برنامج تجريبي لعرض المسارات الأربع وتصدير قاعدة البيانات بصيغ `JSON` و`CSV`.
- `tests/FootballCareer.Core.Tests/` — اختبارات وحدة (`xUnit`) لضمان دقة المحاكاة والحفظ.
- `data/` — قاعدة بيانات دوري خيالي 100% آمن قانونياً (`league_alpha.json`, `clubs.csv`, `players.csv`, `balance_params.csv`).
- `unity/FootballCareerUnity/` — مشروع **Unity Personal (3D URP)** جاهز بالسكربتات الأساسية: `GameManager`, `BallPhysicsController`, `PitchInputController` (الأوضاع الـ 4 للتحكم)، `CameraRigController`, و`MatchHUDController` — راجع [`unity/UNITY_SETUP_GUIDE.md`](unity/UNITY_SETUP_GUIDE.md).
- `docs/` — وثيقة تصميم اللعبة (`GDD.md`) ودليل الأصول المجانية والنشر على المتاجر (`ASSET_AND_STORE_GUIDE.md`).

## التشغيل السريع (مجاني 100%)
```bash
dotnet test   # 10 / 10 tests passing
dotnet run --project src/FootballCareer.Cli
```

لتصدير جداول البيانات الجديدة إلى `data/`:
```bash
dotnet run --project src/FootballCareer.Cli -- --export-data data
```

## الربط مع Unity أو Godot 4
- **Unity Personal:** انسخ مجلد `src/FootballCareer.Core` (أو ملف الـ DLL المبني لـ `netstandard2.1`) داخل `Assets/Scripts/Core/` مع مكتبة `System.Text.Json`.
- **Godot 4 (.NET):** أضف مرجع المشروع (`<ProjectReference>`) مباشرة إلى `FootballCareer.Core.csproj`.
