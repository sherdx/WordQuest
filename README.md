# WordQuest — Pip’s Word Garden

خمس ألعاب لتعليم قواعد الإنجليزية عبر التصويب، وفي كل لعبة ثلاثة مستويات. المشروع مبني بمكوّنات ومشاهد Unity قابلة للفحص في المناقشة. [افتح دليل الألعاب والمستويات](Documentation/GRAMMAR-LEVELS-AR.md).

## التحميل

- [لعبة WordGarden لويندوز](https://github.com/sherdx/WordQuest/releases/latest/download/WordGarden-Grammar-Windows.zip)
- [مشروع Unity كامل](https://github.com/sherdx/WordQuest/releases/latest/download/WordGarden-Grammar-Unity.zip)

عند تنزيل المشروع باستخدام Git، استخدم Git LFS لتنزيل الصور والصوت.

## فتح المشروع

من Unity Hub اختر **Add project from disk** وحدد المجلد اللي فيه `Assets` و`Packages` و`ProjectSettings`. استخدم Unity **6000.3.29f1**، وافتح `Assets/_Game/Scenes/GardenMenu.unity` ثم اضغط Play. يحمّل Unity الحزم الرسمية عند الفتح الأول. المشهد الأساسي ومشهد الفوز محفوظان بالفعل. قائمة **WordQuest → Prepare HCI garden scenes** تجهّز الربط في المحرر، ومش مطلوبة عشان تلعب.

## التشغيل والتحكم

على Windows شغّل `Builds/Grammar/WordQuest.exe`، أو فكّ أرشيف نسخة Windows كاملًا وشغّل `WordQuest.exe` من المجلد الناتج.

الماوس للتصويب، والزر الشمال للإطلاق. الزر اليمين أو Space للتبديل، والمفاتيح 1–4 تختار الإجابات المتاحة بالترتيب. تقدر تصوّب بالسهمين وتطلق بـ Enter. اضغط L فوق الكلمة في لعبة A & An لسماعها، وEsc للإيقاف المؤقت.

## الاختبارات والبناء

من PowerShell في جذر المشروع، شغّل `./Tools/Run-Tests.ps1` لاختبارات Edit وPlay. لإنتاج نسخة Windows إضافية شغّل `./Tools/Build-Windows.ps1`، وهتلاقيها في `Builds/Windows`. نسخة التوزيع بتضم ترخيص خط Fredoka في `Licenses/Fredoka-OFL.txt`.
