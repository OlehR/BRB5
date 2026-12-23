# BRB5 / BRB6 — Карта навігації проєкту

> Компактна карта `BRB6.sln`. Деталі модулів, `CustomEntryHandler`, SQLite, конекторів, ТЗД-сканерів і `PriceChecker` — у [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md); практичні інструкції та правила розробки (`CustomEntry`/клавіатура, міграції БД, `Config.BarCode`, нові екрани, іконки) — у [docs/GUIDES.md](docs/GUIDES.md) (читати за потреби).

## 1. Опис, стек і ключові версії

Мобільна ТЗД-система та кіоск прайсчекера для ритейлу (SPAR / Вопак / Sim23 / Універсальний): документи, перевірка цінників, терміни придатності, аудити/рейтинги.

- **Мова / SDK**: C#, `.NET 9` (`net9.0`, `net9.0-android`, `net9.0-ios`; у `PriceChecker` також `net9.0-maccatalyst`, `net9.0-windows10.0.19041.0`), `Nullable=disable`.
- **UI (`.NET MAUI`, різні версії у двох клієнтах)**:
  - `BRB6` (`BRB5.1/BRB6.csproj`, v`6.1.122`, AppId `ua.UniCS.TM.BRB6`): `Microsoft.Maui.Controls 8.0.100`, `Microsoft.Maui.Controls.Compatibility 8.0.100`, `CommunityToolkit.Maui 9.1.1`, `CommunityToolkit.Mvvm 8.4.2`, `BarcodeScanning.Native.Maui 1.6.0`, `FFImageLoading.Maui 1.2.6`.
  - `PriceChecker` (`PriceChecker/PriceChecker.csproj`, v`1.0.03`): `Microsoft.Maui.Controls 9.0.90`, `CommunityToolkit.Maui 12.2.0`, `FFImageLoading.Maui 1.3.1`, `SerialPortStream 2.4.2`, `Microsoft.Extensions.Configuration.Json 9.0.8`.
- **Дані / Логіка**: `sqlite-net-pcl 1.11.285` + `SQLitePCLRaw.*` (локальна `BRB6.db`), `CsvHelper 33.1.0`, `Newtonsoft.Json`, `System.Text.Encoding.CodePages 10.0.12`.

## 2. Карта Solution (`BRB6.sln`) та папок верхнього рівня

| Елемент | У `BRB6.sln` | Роль |
|---|---|---|
| `BRB5.1/BRB6.csproj` | Так (`BRB6`) | Основний MAUI-додаток ТЗД (Android/iOS): документи, прайсчек, рейтинги, терміни. |
| `PriceChecker/` | Так (`PriceChecker`) | MAUI-кіоск прайсчекера (Windows/Android/iOS/Mac) із COM-сканером і друком. |
| `BL/` | Так (`BL`) | Бізнес-логіка (`BL*.cs`), SQLite DAL (`DB.cs`), FTP та HTTP-конектори (`Connector/*`). |
| `Model/` | Так (`BRB5.Model`) | Доменні моделі, статичний `Config`, `Enum`, базовий `Connector` (парсер ШК), `DB/*`. |
| `../UniCS.TM/*` | Так (3 проєкти) | **Зовнішні** сусідні проєкти (`Model`, `Utils`, `UtilNetwork`: `FileLogger`, `Result`, HTTP). |
| `BRB5/` | Ні (legacy) | Старий Xamarin.Forms (`BRB5`, `.Android`, `.iOS`) + проміжна `BRB5Core` (`net8.0-*`). |
| `ZXing.Net.Mobile*` | Ні (legacy) | Старий сканер під Xamarin.Forms (замінений на `BarcodeScanning.Native.Maui`). |
| `Test/` | Ні (legacy) | Консольна чернетка `net5.0` під старий `BRB5.csproj` (не unit-тести). |
| `DLL/`, `Apk/`, `Art/` | Ні (службові) | Стара `Utils.dll`, маркер версії `Apk/Ver.txt`, іконки ZXing. |

## 3. Точки входу, ключові шари та потоки даних

### Головні файли для точкового читання
- **Старт `BRB6`**: `BRB5.1/MauiProgram.cs` (плагіни + `CustomEntryHandler`), `BRB5.1/App.xaml.cs` (винятки, `InactivityTimer` + `KeepScreenOn`), `BRB5.1/ProtoBRB.cs` (`Init()`, `GetPathDB`, визначення ТЗД), `BRB5.1/View/MainPage.xaml.cs` (логін, автооновлення APK, роутинг `eKindDoc`).
- **Платформа `BRB6`**: `BRB5.1/Platforms/Android/MainActivity.cs` (`Key`, `MyBroadcastReceiver`, `StateAlwaysHidden`), `BRB5.1/Platforms/Android/BarCodeBroadcastReceiver.cs`, `BRB5.1/Platforms/Android/Native.cs`, `BRB5.1/Platforms/Android/IconService.cs`, `BRB5.1/Platforms/iOS/Native.cs`.
- **UI / VM / Handlers `BRB6`**: `BRB5.1/View/Doc/*`, `BRB5.1/View/PriceCheck/PriceCheckSim23.xaml(.cs)`, `PriceCheckUniversal.xaml(.cs)`, `BRB5.1/View/Raiting/*`, `BRB5.1/View/ExpirationDate*.xaml(.cs)`, `BRB5.1/View/PlanCheck*.xaml(.cs)`, `BRB5.1/View/Settings.xaml(.cs)`, `BRB5.1/ViewModel/PriceCheckVM.cs`, `BRB5.1/ViewModel/DocItemCheckVM.cs`, `BRB5.1/View/HelpClasses/BaseContentPage.cs`, `BRB5.1/View/HelpClasses/CustomEntry.cs`, `BRB5.1/Handlers/CustomEntryHandler.cs`, `BRB5.1/Platforms/{Android,iOS}/CustomEntryHandler.*.cs`.
- **Бізнес-логіка та БД**: `BL/BL.cs` (`GetBL`, `SendLogPrice`, `PrintPackage`, `GetWaresFromBarcode`), `BL/BL_Main.cs` (`Init`, таймер довідників), `BL/BL_Doc.cs`, `BL/BL_PriceCheck.cs` (`FoundWares`, подвійне сканування), `BL/BL_Raiting.cs`, `BL/BL_Settings.cs` (`SaveSettings`, `GenApiUrl`), `BL/DB.cs` (схема/міграції SQLite).
- **Мережа та моделі**: `BL/Connector/ConnectorBase.cs`, `BL/Connector/ConnectorUniversal.cs`, `BL/Connector/ConnectorSE.cs`, `BL/Connector/GetDataHTTP.cs` (failover URL через `;`), `Model/Config.cs`, `Model/Connector.cs` (`ParsedBarCode`), `Model/Enum.cs`.
- **`PriceChecker`**: `PriceChecker/MauiProgram.cs`, `PriceChecker/App.xaml.cs`, `PriceChecker/AppShell.xaml`, `PriceChecker/ScanerCom.cs`, `PriceChecker/View/SplashPage.xaml.cs`, `PriceChecker/View/AdminPriceChecker.xaml.cs`.

### Основні потоки даних
1. **Старт і вхід (`BRB6`)**: `MainActivity` → `App` → `MainPage` → `ProtoBRB.Init()` → `DB.GetDB()` (`BRB6.db`) → `BL.Init()` → `ConnectorUniversal.LoginAsync()` (`DCT/Login`) → `Config.TypeDoc`/`CustomerBarCode` → фонове `LoadGuidDataAsync()` (`DCT/GetGuid`) у SQLite.
2. **Сканування ШК**:
   - *ТЗД Android*: Broadcast Intent → `MyBroadcastReceiver` → `Config.BarCode?.Invoke(bc)`.
   - *Камера (iOS / смартфон)*: `BarcodeScanning.CameraView` → `OnDetectionFinished`.
   - *Кіоск Windows*: COM-порт → `ScanerCom.OnDataReceived`.
3. **Прайсчек**: ШК → `PriceCheckVM` → `BL.FoundWares()` → `Connector.ParsedBarCode()` → `Connector.GetPrice()` (онлайн) або `DB.GetScanData()` (офлайн) → запис у `LogPrice` → `BL.SendLogPrice()` / `BL.PrintPackage()`.
4. **Документи / Рейтинги / Терміни**: `TypeDoc` у `MainPage` → завантаження (`ConnectorUniversal`) у `Doc`/`DocWaresSample`/`Raiting*`/`DocWaresExpiration*` → редагування в SQLite → вивантаження на сервер (плюс `SendRatingFilesAsync` для медіа).

## 4. Команди збірки, запуску та тестування

> Передумова: поруч із репозиторієм має лежати `../UniCS.TM` (`Model`, `Utils`, `UtilNetwork`) і встановлені MAUI workloads (`maui-android`, `maui-ios`, `maui-windows`).

- **Бібліотеки (`Model` + `BL`)**: `dotnet build BL/BL.csproj -c Debug`
- **`BRB6` Android**: `dotnet build BRB5.1/BRB6.csproj -f net9.0-android -c Debug` | Release APK: `dotnet publish BRB5.1/BRB6.csproj -f net9.0-android -c Release`
- **`BRB6` iOS (macOS / Mac)**: `dotnet build BRB5.1/BRB6.csproj -f net9.0-ios -c Debug`
- **`PriceChecker`**: `dotnet build PriceChecker/PriceChecker.csproj -f net9.0-windows10.0.19041.0 -c Debug` (або `-f net9.0-android`)
- **Весь Solution**: `dotnet build BRB6.sln -c Debug` (на Windows потребує Mac для `net9.0-ios`).
- **Тести**: автоматизованих unit/UI тестів у `BRB6.sln` немає (`Test/` — застаріла чернетка).

## 5. Конфігураційні файли та правила/обмеження

### Конфігурація
- `BRB5.1/BRB6.csproj` — версія (`ApplicationDisplayVersion`/`ApplicationVersion`), iOS signing, виключені файли.
- `BRB5.1/Platforms/Android/AndroidManifest.xml` — дозволи, `windowSoftInputMode="stateAlwaysHidden"`, `FileProvider`, `<activity-alias>` для іконок, `<receiver>`.
- `BRB5.1/Platforms/iOS/Info.plist` — дозволи камери/мікрофона/галереї/GPS, `UIUserInterfaceStyle=Light`.
- `PriceChecker/appsettings.json` — `ComPortScaner`, `Login`, `Password` (у `.gitignore`, але `EmbeddedResource` у `.csproj` — потрібен локально для збірки).
- Таблиця `Config` у `BRB6.db` — runtime-налаштування (`ApiUrl1..4`, `Company`, `CodeWarehouse`, `Login`, `TypeUsePrinter`, `IsTest`).

### Обмеження та інваріанти (чого не ламати)
1. **Не чіпати legacy** (`BRB5/`, `ZXing.*`, `Test/`, `DLL/Utils.dll`): активний код — у `BRB5.1/`, `BL/`, `Model/`, `PriceChecker/`, а `../UniCS.TM` підключається через `ProjectReference`.
2. **Статичні сінглтони**: `Config`, `DB.Db`, `BL.Bl`, `ConnectorBase.GetInstance()`. `GetInstance()` **завжди** повертає `ConnectorUniversal`, який сам створює `СonnectorLocal = new ConnectorSE()` при `Config.LocalCompany == eCompany.Sim23`.
3. **Прайсчек**: `BRB5.1/View/PriceCheck/PriceCheck.xaml(.cs)` виключено зі збірки — правки вносити у `PriceCheckSim23`, `PriceCheckUniversal` та `ViewModel/PriceCheckVM.cs`.
4. **Android Launcher / Receiver**: `MainActivity` має `MainLauncher = false` через `<activity-alias>` (`IconService.SwitchIcon`). Не змінювати ім'я/namespace `BRB6.MyBroadcastReceiver` без правки `crc64e34d2be477e2069f.MyBroadcastReceiver` у `AndroidManifest.xml`.
5. **Стартові налаштування середовища**: не прибирати `CultureInfo.InvariantCulture` (`ProtoBRB.Init`), `CodePagesEncodingProvider` і `System.Reflection.NullabilityInfoContext.IsSupported=true` (`MauiProgram.cs`).
6. **Ручні міграції SQLite (`BL/DB.cs`, `Ver = 27`)**: будь-яку нову таблицю/колонку додавати і в `SqlCreateDB`, і в новий скрипт `SqlToXX` із підняттям `Ver`.
7. **URL та секрети**: у `BL/BL_Settings.cs` (`GenApiUrl`) захардкоджені дефолтні URL-и компаній (вкл. Bitrix webhook); не комітити нові токени чи `PriceChecker/appsettings.json`.
8. **Кіоск `PriceChecker` (Windows)**: `FullScreen`, фіксовані 1024×768, запуск `explorer.exe` при збої.
9. **Підписка `Config.BarCode`**: екрани перепризначають статичний делегат — завжди відновлюй/відписуй його при виході зі сторінки.
10. **Поля вводу та клавіатура (`BRB6`)**: редаговані поля робити через `<controls:CustomEntry>` (не `<Entry>`, без `Keyboard="..."` для чисел; `BaseContentPage.NokeyBoard()` видалено) — покрокові правила й приклади у [docs/GUIDES.md](docs/GUIDES.md).
