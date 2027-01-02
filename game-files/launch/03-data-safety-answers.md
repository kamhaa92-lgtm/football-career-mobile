# Data Safety Answers — Google Play (Football Empire)

إجابات جاهزة لنموذج **Data safety** في Play Console، على أساس التصميم الحالي: أوفلاين، بلا حسابات/إعلانات/مشتريات/تحليلات.

## الإجابات
| سؤال النموذج | الإجابة |
|---|---|
| Does your app collect or share any of the required user data types? | **No** |
| Is all of the user data collected by your app encrypted in transit? | لا ينطبق (لا جمع أصلاً) — إن ظهر السؤال: Yes/Not applicable حسب النموذج |
| Do you provide a way for users to request that their data is deleted? | لا ينطبق — لا بيانات عندنا؛ الحفظ المحلي يُحذف بحذف اللعبة/مسح بياناتها |
| Data types collected (location, personal info, financial, health, messages, photos, audio, files, contacts, app activity, diagnostics, device IDs…) | **None** — لا تختار أي نوع |
| Data shared with third parties | **None** |
| Ads | **No ads** (في قسم App content: Contains ads = No) |
| In-app purchases | **None** |
| Account creation / deletion | لا حسابات — اختر «My app does not allow users to create an account» |
| Target audience / content rating | يُعبَّأ استبيان IARC: لعبة رياضية، لا عنف واقعي/دم/قمار/محتوى جنسي — توقّع Everyone/3+ تقريباً، والقرار للاستبيان |

## ⚠️ تحقق إلزامي قبل الضغط على Submit (لا تعتمد على الورق)
1. **صلاحيات المانيفست النهائي**: البناء اليدوي الحالي دمج مدخلات مكتبات (منها BILLING وACCESS_NETWORK_STATE من تبعيات Unity/AndroidX حسب `../STATUS.md`). وجود صلاحية شبكة/فوترة في المانيفست لا يعني جمع بيانات، لكنه قد يثير أسئلة مراجعة — الأفضل إزالة أي صلاحية غير مستخدمة من البناء النهائي، أو تجهيز تفسير. تحقق بـ`aapt2 dump permissions` على الـAAB/APK النهائي.
2. **خدمات Unity**: تأكد أن Unity Analytics / Ads / IAP / Cloud غير مفعّلة في المشروع، وأن شاشة Unity الافتراضية/الخصوصية لا تجمع شيئاً. لو أي خدمة مفعّلة، الإجابات دي غلط ولازم تتعدل.
3. **أي SDK جديد** في Phase 4/5 (صوت/تحليلات/إعلانات) = إعادة تعبئة النموذج من الصفر.
4. طابق الإجابات مع سياسة الخصوصية (ملف 02) حرفياً — أي تعارض = رفض مراجعة.
