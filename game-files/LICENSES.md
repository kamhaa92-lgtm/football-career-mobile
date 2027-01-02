# تراخيص الأصول المنزّلة — Football Career Mobile

كل الأصول دي اتنزّلت 2026-12-30 من الموقع الرسمي kenney.nl من غير حساب، وكلها برخصة CC0 1.0 (ملك عام): استخدام تجاري مسموح، من غير نسبة مطلوبة.

| الملف | المصدر | الرخصة |
|---|---|---|
| assets/kenney/kenney-sports-pack.zip | https://kenney.nl/assets/sports-pack | CC0 1.0 |
| assets/kenney/kenney-ui-pack.zip | https://kenney.nl/assets/ui-pack | CC0 1.0 |
| assets/kenney/kenney-interface-sounds.zip | https://kenney.nl/assets/interface-sounds | CC0 1.0 |
| assets/kenney/kenney-impact-sounds.zip | https://kenney.nl/assets/impact-sounds | CC0 1.0 |

رابط الرخصة: https://creativecommons.org/publicdomain/zero/1.0/

## Sketchfab — CC BY (نسبة المؤلف مطلوبة في شاشة Credits) — اتنزّلت 2026-12-30
محمد نزّلها بنفسه من حسابه ورفعها على Google Drive، واتنقلت محلياً لـ`assets/sketchfab/`. الاستخدام التجاري مسموح بشرط ذكر المؤلف.

| الملف المحلي | النموذج | المؤلف | المصدر | الرخصة |
|---|---|---|---|---|
| assets/sketchfab/euro_arena_stadium.zip (78,944,943 بايت) | Euro Arena Soccer Stadium (Euro 2020) | alplaleli | https://sketchfab.com/3d-models/euro-arena-soccer-stadium-euro-2020-282713cea55a4289a946ada0dd3d0cd9 | CC BY 4.0 |
| assets/sketchfab/soccer_ball.zip (5,822,325 بايت) | Soccer Ball | typhomnt | https://sketchfab.com/3d-models/soccer-ball-46c91864ef384158b0078e20bdbfe3e9 | CC BY 4.0 |
| assets/sketchfab/football_goal_modern.zip (116,855,510 بايت) | Football Goal - Modern | dg samples (@dgsamples) | https://sketchfab.com/3d-models/football-goal-modern-b6934d4207c84cf3a5abc59503ecaae6 | CC BY 4.0 |

نص النسبة الجاهز لشاشة Credits:
- "Euro Arena Soccer Stadium (Euro 2020)" by alplaleli, licensed under CC BY 4.0 — https://creativecommons.org/licenses/by/4.0/
- "Soccer Ball" by typhomnt, licensed under CC BY 4.0
- "Football Goal - Modern" by dg samples, licensed under CC BY 4.0

محتويات كل ZIP (اتأكدت بـ`unzip -l`/`unzip -t`، من غير أخطاء):
- الاستاد: `source/EuroArena.rar` + 9 textures.
- الكرة: `source/Ball.zip` + 8 textures.
- المرمى: `source/FootballGoa_Modern_Fbx.zip` + 14 textures.

## Mixamo — اتنزّلت 2026-12-30 (حساب Adobe/Mixamo بتاع محمد)
FBX for Unity، في `assets/mixamo/`: Soccer_Pass.fbx، Soccer_Penalty_Kick.fbx، Goalkeeper_Diving_Save.fbx، Goalkeeper_Catch.fbx، Running.fbx، Soccer_Tackle.fbx. المصدر: https://www.mixamo.com (شروط استخدام Mixamo/Adobe؛ من غير دفع).

## Freesound — CC0 — اتنزّلت 2026-12-30 (حساب Mohammedfootball)
في `assets/freesound/`، كلها Creative Commons 0:
| الملف المحلي | الصوت | المؤلف | المصدر |
|---|---|---|---|
| stadium_crowd_cheer.wav | Milan Derby (Milan vs Inter) at San Siro Stadium | neilraouf | https://freesound.org/people/neilraouf/sounds/424354/ |
| goal_crowd_cheer.wav | Crowd Cheer | FoolBoyMedia | https://freesound.org/people/FoolBoyMedia/sounds/397434/ |
| soccer_kick.wav | Soccer Kick.wav | musita182 | https://freesound.org/people/musita182/sounds/261267/ |
| referee_whistle.wav | Referee whistle blow, gymnasium.wav | SpliceSound | https://freesound.org/people/SpliceSound/sounds/218318/ |
| post_hit_metallic.wav | hit - metallic - basketball hoop pipe 01.wav (بديل رنين معدني لارتطام القائم) | Anthousai | https://freesound.org/people/Anthousai/sounds/406490/ |

## لسه ما اتنزّلش
- Unity Asset Store (حساب Unity): أصول football/soccer/stadium المجانية

## أصول دخلت المشروع 2026-12-30
- Kenney Sports Pack (CC0): groundGrass_mown.png — Assets/Art/Kenney/
- Kenney Impact Sounds (CC0): impactSoft_medium_000.ogg, impactMetal_medium_000.ogg — Assets/Audio/Kenney/
- مكتبات Microsoft .NET (MIT) من NuGet الرسمي في Assets/Plugins/: System.Text.Json 8.0.5 + تبعياتها (System.Text.Encodings.Web 8.0.0, Microsoft.Bcl.AsyncInterfaces 8.0.0, System.Buffers 4.5.1, System.Memory 4.5.5, System.Runtime.CompilerServices.Unsafe 6.0.0, System.Threading.Tasks.Extensions 4.5.4, System.Numerics.Vectors 4.5.0)

## دخلت المشهد والـAPK 2026-12-30 (دمج كامل)
- Sketchfab CC BY التلاتة (استاد alplaleli، كرة typhomnt، مرمى dg samples) في Assets/Art/Sketchfab/ (textures مصغرة للموبايل) + شاشة CREDITS في اللعبة بنص النسبة.
- Mixamo الست حركات في Assets/Art/Mixamo/ + PlayerAnimator.controller.
- Freesound CC0 الخمسة في Assets/Audio/Freesound/ بصيغة OGG (مقصوصة: هتاف الجون 8ث، الصافرة 2ث، ارتطام القائم 1.5ث).
