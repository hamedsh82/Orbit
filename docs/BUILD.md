# Building Orbit · راهنمای ساخت

[English guide](../README.md) · [راهنمای فارسی](../README.fa.md)

## Windows build

Use Windows x64, PowerShell 7, Git and the .NET 10 SDK. Start at the repository root with a clean working tree. NuGet access is needed for restore. The packaging script obtains the pinned Inno Setup 7.1.0 compiler, self-contained Windows runtime and Linux runtime packs. Allow several GB of temporary space. No developer account or personal settings file is required.

```powershell
dotnet --list-sdks
dotnet run --project tests/BrimDeck.Tests -c Release
./scripts/Build-Orbit.ps1
```

The solution, project directories and internal namespaces retain historical BrimDeck names to simplify upstream comparisons. The shipping executable is **Orbit.exe**. Use **Build-Orbit.ps1** for this branch. Other publication scripts belong to upstream.

The build creates a new folder per run under `.artifacts`. Its **app** subfolder holds the Windows distribution. Its **dist** subfolder contains the installer, portable ZIP, matching LGPL source archive, update.json and SHA-256 list. The four Linux runtime targets are WSL helpers. Enhanced sensors and high-priority startup are optional. Including the executables in the package does not register services.

## Verification and release

- Compare **Orbit.exe** and **Orbit.dll** hashes between the installed application and the staged output. Run the program normally and check Settings, the tray icon and the Planner. For an automated startup check, exit Orbit, then use the command below. It opens the application briefly, constructs Music, Planner, Solar Extras and About preferences, writes a result in the active data folder and requests ordinary shutdown.
- To test upgrades, keep an existing Orbit configuration, exit Orbit and run the next installer at the same path. Confirm the settings, library and BrimDeck installation did not change unexpectedly.
- Verify that no personal configuration, credential, account, media file, library database, log, debugger file or build-machine path is staged. Re-check the actual pictures before committing them. Do not copy a live profile into the defaults file.
- Use one stable three-part version throughout the projects, release notes and Git tag. The app reads [update.json](https://github.com/hamedsh82/Orbit/releases/latest/download/update.json) from GitHub Releases. Include that generated manifest with the installer under the matching version tag. Do not embed a token in the program.
- Release only from a reviewed commit. Upload the installer and the exact source for TagLibSharp 2.3.0 together, include SHA256SUMS.txt and validate each remote digest. The archive is pinned to [b5ae84f](https://github.com/mono/taglib-sharp/commit/b5ae84f2e84087bf160bb0471420200dd2b5d809). A different archive hash requires verification before distribution.
- Upstream starts at [5b2deae](https://github.com/MoFeng2223/BrimDeck/commit/5b2deaef870b5387518df7e44d2f7468b61e68f5). Merge upstream changes in a separate branch. Recheck the installer ID, product paths, IPC names, CLI names, service names, hooks, licenses and first-launch settings before merging. Do not run upstream publication jobs on this branch.

```powershell
Start-Process "$env:LOCALAPPDATA\Programs\Orbit\Orbit.exe" -ArgumentList '--orbit-smoke-test' -Wait
Get-Content "$env:LOCALAPPDATA\Orbit\orbit-smoke.txt"
```

## ساخت و آزمون در ویندوز

<div dir="rtl">

با ویندوز x64، پاورشل ۷، Git و کیت توسعهٔ دات‌نت ۱۰ از ریشهٔ مخزن شروع کنید. دستورهای بخش اول نسخهٔ SDK را نشان می‌دهند، تست‌های هسته را اجرا می‌کنند و با اسکریپت **Build-Orbit.ps1** بستهٔ نصب می‌سازند. دریافت وابستگی‌ها به اینترنت و چند گیگابایت فضای موقت نیاز دارد.

نام پوشه‌های سورس و فضای نام داخلی برای مقایسه با نسخهٔ اصلی به شکل BrimDeck حفظ شده است. برنامهٔ قابل اجرا Orbit.exe است. برای ساخت اوربیت فقط از اسکریپت معرفی‌شده در این صفحه استفاده کنید. گردش‌کارهای انتشار قبلی غیرفعال‌اند.

در هر اجرا زیر پوشهٔ `.artifacts` یک مسیر تازه ساخته می‌شود. در بخش **app** فایل‌های برنامه و در **dist** نصب‌کننده، آرشیو سورس کتابخانهٔ تگ موسیقی و فهرست هش‌ها قرار می‌گیرند. ابزارهای WSL و فایل سرویس‌های اختیاری همراه برنامه‌اند. سرویس‌های اختیاری با نصب عادی فعال نمی‌شوند.

پس از نصب، برنامه را از کنار ساعت ببندید و دستورهای بخش آزمون را اجرا کنید. نتیجهٔ موفق با PASS شروع می‌شود. برای تست ارتقا، تنظیمات را تغییر دهید و برنامه را کامل ببندید. نسخهٔ تازه را روی همان مسیر نصب کنید و حفظ تنظیمات و کتابخانه را بررسی کنید. اگر مسیر نصب را تغییر داده‌اید، دستور را مطابق مسیر خودتان اصلاح کنید.

پیش از انتشار، فایل‌های بسته، تصاویر و تاریخچه را از نظر دادهٔ شخصی بررسی کنید. نسخهٔ برنامه، اسکریپت، یادداشت انتشار و تگ باید یکسان باشند. فایل نصب، کد منبع دقیق کتابخانهٔ TagLibSharp و فایل‌های update.json و SHA256SUMS.txt را کنار هم قرار دهید. هیچ توکن گیت‌هابی را داخل برنامه تعبیه نکنید.

به‌روزرسانی پروژهٔ اصلی را ابتدا در یک شاخهٔ مستقل ادغام کنید. شناسهٔ نصب، مسیر داده‌ها، نام سرویس‌ها، ارتباط داخلی، تنظیمات اولیه و مجوزها را دوباره بررسی کنید. انتشار عمومی و امضای دیجیتال تصمیم‌های جداگانه هستند.

</div>
