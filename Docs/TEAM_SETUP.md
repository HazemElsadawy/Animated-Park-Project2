# دليل الفريق: Git + VS Code + .NET 8

## 0) مرة واحدة (صاحب المستودع)
من GitHub: Settings ← Collaborators ← Add people، وأضف كل عضو. على العضو قبول الدعوة قبل أن يستطيع الرفع.

## 1) التثبيت والتحقق
ثبّت Git و VS Code و .NET 8 SDK، ثم:
```
git --version
dotnet --list-sdks
dotnet --list-runtimes
```
يجب أن يظهر إصدار يبدأ بـ 8. في قائمة الـ SDK، و `Microsoft.NETCore.App 8.` في قائمة الـ runtimes.

إضافات VS Code (من Extensions): **C# Dev Kit** و **C#** من Microsoft.
```
code --install-extension ms-dotnettools.csdevkit
code --install-extension ms-dotnettools.csharp
```

## 2) Clone
```
git clone https://github.com/HazemElsadawy/Animated-Park-Project.git
cd Animated-Park-Project
code .
```
عند أول استخدام لـ Git:
```
git config --global user.name "Your Name"
git config --global user.email "you@example.com"
```

## 3) فرع لكل عضو
```
git switch master
git pull
git switch -c feature/your-name
git push -u origin feature/your-name
```

## 4) البناء والتشغيل (من جذر المستودع)
```
dotnet restore "Animated Park Project/GraphicsScene.csproj"
dotnet build "Animated Park Project/GraphicsScene.csproj"
dotnet run --project "Animated Park Project/GraphicsScene.csproj"
```
استخدم ملف `.csproj` لا `.slnx`: أوامر `dotnet` لا تدعم `.slnx` قبل SDK 9.0.200.

## 5) العمل اليومي
```
git status
git add .
git commit -m "وصف قصير للتغيير"
git push
```
ثم افتح Pull Request على GitHub من فرعك إلى `master`.

لجلب آخر تغييرات `master` إلى فرعك:
```
git fetch origin
git merge origin/master
```

## مشاكل شائعة
| المشكلة | الحل |
|---|---|
| `NETSDK1045` | الـ SDK أقدم من الإصدار المطلوب. تأكد أن `TargetFramework` هو `net8.0` |
| ملف الشيدر غير موجود | تأكد من قسم `Shaders\**\*` في `csproj` ثم أعد البناء |
| خطأ عند إنشاء النافذة | حدّث تعريف كرت الشاشة (المطلوب OpenGL 3.3) |
| `403` عند push | لم تُقبل دعوة المشاركة |
