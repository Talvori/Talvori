![تالوری](media/banner-fa.png)

<div dir="rtl">

# تالوری برای ویندوز

[English](README.md) · [وب‌سایت فارسی](https://talvori.github.io/?lang=fa) · [راهنمای استفاده](https://talvori.github.io/guide.html#fa) · [نسخه‌ها](https://github.com/Talvori/Talvori/releases)

حجم پوشه‌ها را در فهرست فایل‌ها ببینید، دو مسیر را کنار هم مقایسه کنید و فایل‌های تکراری را پیدا کنید.

**[دریافت نصاب ۶۴ بیتی](https://github.com/Talvori/Talvori/releases/download/v1.0.0/Talvori-1.0.0-Setup-x64.exe)** · [نسخهٔ پرتابل](https://github.com/Talvori/Talvori/releases/download/v1.0.0/Talvori-1.0.0-Portable-x64.zip) · [هش فایل‌ها](https://github.com/Talvori/Talvori/releases/download/v1.0.0/SHA256SUMS.txt)

برای اجرا به ویندوز ۱۰ یا ۱۱ نسخهٔ ۶۴ بیتی و ‎.NET Framework 4.8 نیاز دارید. نمایش HTML به WebView2 نیاز دارد. بسته‌ها امضای دیجیتال ندارند. نصاب برای کاربر فعلی نصب می‌شود. برای اجرای پرتابل کل ZIP را استخراج و `Talvori.exe` را اجرا کنید. هر دو نسخه تنظیمات و پوشه‌های سنجاق‌شده را در `%LOCALAPPDATA%\OrbitExplorer` نگه می‌دارند.

![نمای فارسی برنامه](media/fa.png)

## شروع سریع

| کار | میان‌بر |
| --- | --- |
| جست‌وجو در پوشه، سپس Enter برای زیرپوشه‌ها | Ctrl + F |
| وارد کردن مسیر | Ctrl + L |
| باز و بسته کردن زبانه | Ctrl + T / Ctrl + W |
| جابه‌جایی بین یک و دو پنل | F6 |
| پنل جزئیات یا گالری | Alt + P / Ctrl + G |
| محاسبهٔ دوبارهٔ حجم پوشه‌ها | F5 |
| نمایش موارد پنهان | Ctrl + H |
| تنظیمات یا راهنمای آفلاین | Ctrl + , / F1 |

عبارت `ext:pdf >5mb -draft` را امتحان کنید. از «ابزارهای بیشتر» برای مقایسهٔ پوشه‌ها و یافتن فایل‌های تکراری غیرخالی بر اساس حجم و SHA-256 استفاده کنید. نشانهٔ ≥ یعنی محاسبه ناقص است. در جست‌وجوی تو‌در‌تو ممکن است حجم بعضی فایل‌ها دوبار شمرده شود.

## تنظیمات

زبان، رنگ، فاصلهٔ ردیف‌ها، پوشهٔ شروع، ترتیب نمایش، تأخیر جست‌وجو، تعداد اسکن‌های هم‌زمان، زمان تازه‌سازی، صدای اولیه و نمای HTML را انتخاب کنید. پس از تغییر زبان، برنامه را دوباره اجرا کنید. بعضی پنجره‌های پیشرفته هنوز انگلیسی‌اند.

![تنظیمات فارسی](media/settings-fa.png)

## ساخت و آزمون

در ویندوز ۶۴ بیتی مجهز به ‎.NET Framework 4.8 و Windows Metadata از ریشهٔ مخزن `src\build.cmd` را اجرا کنید. خروجی در پوشهٔ `dist` قرار می‌گیرد. برای ساخت نصاب با Inno Setup نسخهٔ ۶٫۵ یا جدیدتر، `ISCC release\setup.iss` را اجرا کنید.

در PowerShell 7 روی دسکتاپ ویندوز، آزمون‌های `tests/smoke.ps1` برای تنظیمات و تغییرات پوشه، `tests/page.ps1` برای پیش‌نمایش وب و `tests/transfer.ps1` برای انتقال فایل را جداگانه اجرا کنید. داده‌های نمونه در پوشهٔ موقت ساخته می‌شوند.

© ۲۰۲۶ Talvori. همهٔ حقوق محفوظ است. سورس برای بررسی عمومی منتشر شده است. [شرایط WebView2](src/webview/LICENSE.txt) و [مترجمان نصاب فارسی](https://github.com/jrsoftware/issrc/blob/main/Files/Languages/Unofficial/Farsi.isl).

</div>
