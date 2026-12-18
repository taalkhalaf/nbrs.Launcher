# nbrs Launcher

المركز الموحّد لإدارة وتشغيل وتحديث جميع تطبيقات **`nbrs`** بتصميم زجاجي عائم فوق سطح المكتب (يدعم وضع **الحلقة المدارية Orbital** ووضع **خلايا النحل السداسية Honeycomb**).

## المميزات الرئيسية
* **واجهة عائمة شفافة:** تبدأ بالمركز فقط وتنفتح بانسيابية مع مؤثرات بصرية متقدمة.
* **نمطان للعرض:** التبديل الفوري بين **الحلقة المدارية (Orbital)** و**خلايا النحل السداسية (Honeycomb)** من الإعدادات.
* **اكتشاف ذكي للبرامج:** التمييز بين البرامج المثبتة (تشغيل + تفاصيل + تحديث) وغير المثبتة (تحميل + تفاصيل).
* **مسار تثبيت موحد:** تثبيت جميع تطبيقات المطور تحت `%LOCALAPPDATA%\nbrs\` بدون الحاجة لصلاحيات المسؤول.
* **مصادر هجينة:** جاهز للربط مع مستودعات **GitHub Releases** والمجلدات المحلية.

## البناء والتشغيل (للمطورين)
```powershell
dotnet build nbrs.Launcher.csproj
dotnet run
```

## إصدار نسخة مستقلة للتوزيع (Release)
```powershell
dotnet publish nbrs.Launcher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```
