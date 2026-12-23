# Розгорнута архітектура проєкту BRB5 / BRB6

> Доповнення до [GEMINI.md](../GEMINI.md). Читай цей файл за потреби глибокого занурення в конкретний модуль, БД, конектори, `CustomEntryHandler` або підтримку обладнання. Практичні інструкції та правила використання компонентів — у [GUIDES.md](GUIDES.md).

---

## 1. Детальна карта модулів `BRB5.1` (`BRB6`)

### Ініціалізація, інфраструктура та хендлери
- `BRB5.1/MauiProgram.cs` — реєстрація CommunityToolkit.Maui, FFImageLoading, BarcodeScanning, глобального хендлера `AddHandler<CustomEntry, CustomEntryHandler>()`, шрифтів `OpenSans`, `CodePagesEncodingProvider`, виклик `FormHandler.RemoveBorders()`.
- `BRB5.1/App.xaml.cs` — примусова світла тема (`AppTheme.Light`), кореневий `NavigationPage(new MainPage())`, глобальне логування `UnhandledException` / `UnobservedTaskException`, `InactivityTimer` (5 хв) для керування Android-прапором `WindowManagerFlags.KeepScreenOn`.
- `BRB5.1/ProtoBRB.cs` — обчислення `WorkPath` / `GetPathDB`, встановлення `CultureInfo.InvariantCulture`, версії `Config.Ver`, визначення моделі ТЗД (`GetTypeScaner`), звуковий сигнал `PlayNativeBeep()`.
- `BRB5.1/Handlers/CustomEntryHandler.cs` — спільний `partial class CustomEntryHandler : EntryHandler` із кастомними `Mapper` і `CommandMapper` (перехоплює `IView.Focus` до `ViewHandler.MapFocus`), делегує нативну логіку в `Platforms/Android/CustomEntryHandler.Android.cs` і `Platforms/iOS/CustomEntryHandler.iOS.cs`.
- `BRB5.1/Handlers/FormHandler.cs` — прибирання рамок/підкреслення в `Entry` на Android та iOS.
- `BRB5.1/LocationBrb.cs` — визначення GPS-координат пристрою та пошук найближчого магазину (`Warehouse`) по відстані.
- `BRB5.1/DataJson.cs` — вбудовані JSON-фікстури (`ExpirationWares`) для тестування/налагодження.

### Платформна реалізація (`BRB5.1/Platforms/`)
- **Android** (`BRB5.1/Platforms/Android/`):
  - `MainActivity.cs` — `[Activity(..., MainLauncher = false, WindowSoftInputMode = SoftInput.StateAlwaysHidden)]`, вимикає нічну тему (`ModeNightNo`), ініціалізує `Config.SN` (Serial / AndroidId), `Config.NativeBase = new Native()`, перехоплює апаратні клавіші (`OnKeyDown` → `MainActivity.Key`), реєструє/знімає `MyBroadcastReceiver` у `OnResume`/`OnPause`, скидає `InactivityTimer` у `OnUserInteraction`.
  - `AndroidManifest.xml` — задає `android:windowSoftInputMode="stateAlwaysHidden"`, `<activity-alias>` (`MainActivityDefault`, `MainActivitySpar`), статичний `<receiver>` і `FileProvider`.
  - `CustomEntryHandler.Android.cs` — нативна реалізація `CustomEntryHandler` на `AppCompatEditText` (блокування екранної клавіатури на ТЗД, фільтрація цифр/дробових чисел, нормалізація `,` → `.`, збереження `SelectAllOnFocus`, вимкнення `EmojiCompatEnabled`).
  - `BarCodeBroadcastReceiver.cs` — обробка Intent-ів від вбудованих сканерів ТЗД та передача ШК у `Config.BarCode`.
  - `Native.cs` + `UtilAndroid.cs` — ресайз/стиснення JPEG (`ResizeImage`), визначення IPv4 пристрою (`GetIP`), перевірка та завантаження/встановлення нової версії APK (`CheckNewVerAsync`, `InstallAsync` через `Config.PathVer` / `Config.PathAPK`).
  - `IconService.cs` — динамічне перемикання іконки додатку через `<activity-alias>` (`MainActivityDefault` / `MainActivitySpar`) залежно від `eCompany`.
  - `AndroidStorageManager .cs` (зверни увагу на пробіл у назві файлу) — реалізація `IStorage` (`BRB5.1/PlatformDependency.cs`).
- **iOS** (`BRB5.1/Platforms/iOS/`):
  - `AppDelegate.cs`, `Program.cs`, `Native.cs`, `PhotoService.cs`, `CustomEntryHandler.iOS.cs` (`NumberPad`/`DecimalPad`, `UIToolbar` із кнопкою «Готово»/«Далі», фільтрація вводу), `Info.plist`.

### 1.1. Архітектура полів вводу (`CustomEntry` / `CustomEntryHandler`)
У `BRB6` усі редаговані поля переведені на `<controls:CustomEntry>` (`BRB5.1/View/HelpClasses/CustomEntry.cs`) із глобальним хендлером `CustomEntryHandler` (старий `BaseContentPage.NokeyBoard()` видалено; `PriceChecker` лишив власний `PriceChecker/View/BaseContentPage.cs`). Детальні правила використання, параметри та XAML-приклади див. у [GUIDES.md](GUIDES.md#1-поля-вводу-та-керування-клавіатурою-customentry).

- **Спільний рівень (`CustomEntry.cs`, `Handlers/CustomEntryHandler.cs`)**: `eEntryInputType` (`Text`/`Integer`/`Decimal`), `SelectAllOnFocus`, `CodeUnitToInputTypeConverter`, `ResolveSuppressSoftKeyboard()`, перехоплення `IView.Focus` через `CommandMapper` до `ViewHandler.MapFocus`, делегування `FocusForInputNative()` і `FocusSelectAllWithoutKeyboardNative()`.
- **Android (`Platforms/Android/CustomEntryHandler.Android.cs`)**: вимикає `platformView.EmojiCompatEnabled = false` (фікс крашу AndroidX `EmojiTextWatcher` при two-way binding `decimal`, напр. `".9"` → `"0.9"`); блокує `ShowSoftInputOnFocus` і ховає клавіатуру на ТЗД (`!Config.IsSoftKeyboard`); використовує спільні `DecimalNumberKeyListener` + `DecimalInputFilter` (нормалізація `,` → `.`); зберігає виділення при повторному тапі (`_preserveSelectionOnNextTouch`); для полів із `HeightRequest < 36` скидає вертикальні падінги і вирівнює `GravityFlags.CenterVertical`.
- **iOS (`Platforms/iOS/CustomEntryHandler.iOS.cs`)**: налаштовує `NumberPad` / `DecimalPad`, додає `UIToolbar` («Готово» / «Далі» для `ReturnType.Next`, викликає `Completed`), фільтрує символи у `ShouldChangeCharacters` (`OnIntegerShouldChangeCharacters` / `OnDecimalShouldChangeCharacters`) з урахуванням `MaxLength` і коректним зсувом курсора при заміні `,` → `.`.

### Екрани (`BRB5.1/View/`) за функціональними групами
Роутинг виконується у `BRB5.1/View/MainPage.xaml.cs` за значенням `TypeDoc.KindDoc` (`eKindDoc`):

1. **Загальні**:
   - `MainPage.xaml(.cs)` — логін (пароль/ШК/автологін), автооновлення APK на Android, список доступних модулів/груп документів.
   - `Settings.xaml(.cs)` — вибір компанії (`eCompany`), складу (`CodeWarehouse`), URL-ів API, параметрів принтера, якості фото, режиму тесту (`IsTest`), перемикання іконки.
   - `WareInfo.xaml(.cs)` — перегляд картки товару.
2. **Прайсчек (`View/PriceCheck/` + `ViewModel/PriceCheckVM.cs`)**:
   - `PriceCheckSim23.xaml(.cs)` — інтерфейс перевірки цін для `eCompany.Sim23`.
   - `PriceCheckUniversal.xaml(.cs)` — універсальний інтерфейс перевірки цін.
   - `PriceCheck.xaml(.cs)` — **виключено зі збірки** у `BRB6.csproj` (не використовувати).
   - `ViewModel/PriceCheckVM.cs` — спільна MVVM-логіка (`CommunityToolkit.Mvvm`): онлайн/офлайн перевірка, подвійне сканування (цінник ↔ товар), поповнення, МР-діалог (`Template/MRDialog.xaml`), пакети друку (`ListPrintBlockItems`), гарячі клавіші `F2..F5`.
3. **Складські документи (`View/Doc/`)**:
   - `Docs.xaml(.cs)` — список документів, фільтрація, завантаження/створення.
   - `DocItem.xaml(.cs)` — склад документа, редагування кількостей, збереження/відправка.
   - `DocScan.xaml(.cs)` — швидке сканування позицій документа.
   - `DocItemCheck.xaml(.cs)` + `ViewModel/DocItemCheckVM.cs` — «Лист поповнень» / перевірка позицій документа.
   - `CreateDoc.xaml(.cs)` — створення нового документа (`eTypeCreateDoc`).
   - `Act.xaml(.cs)` — робота з актами (`WaresAct`).
   - `LotsCheck.xaml(.cs)` — перевірка лотів (`eKindDoc.LotsCheck`, `eKindDoc.Lot`).
   - `ManualInput.xaml(.cs)` — ручне введення коду/ШК/кількості (переведено на `CollectionView` + `CustomEntry`).
   - `ScanBarCode.xaml(.cs)` — окремий режим сканування ШК (`eKindDoc.ScanBarCode`).
4. **Аудити / Рейтинги (`View/Raiting/`)**:
   - `RaitingDoc.xaml(.cs)`, `RaitingDocGroup.xaml(.cs)`, `RaitingDocItem.xaml(.cs)` — проходження чек-листів та виставлення оцінок (`Ok`/`SoSo`/`Bad`/`NotKnow`).
   - `RaitingDocItemEditPhoto.xaml(.cs)` — фото/відео-фіксація за пунктами аудиту.
   - `RaitingDocsEdit.xaml(.cs)`, `RaitingDocEdit.xaml(.cs)` — керування документами опитувань.
   - `RaitingTemplatesEdit.xaml(.cs)`, `RaitingTemplateCreate.xaml(.cs)`, `RaitingTemplateItemCreate.xaml(.cs)`, `RaitingTemplateEditQuestion.xaml(.cs)` — редактор шаблонів опитувань.
5. **Терміни придатності та планові перевірки**:
   - `ExpirationDate.xaml(.cs)`, `ExpirationDateItem.xaml(.cs)` — контроль строків придатності (`DocWaresExpiration*`).
   - `PlanCheckPrice.xaml(.cs)`, `PlanCheckerPrice.xaml(.cs)` — планова перевірка цінників.
6. **Допоміжні класи та шаблони (`View/HelpClasses/`, `Template/`)**:
   - `BaseContentPage.cs` (лише SafeArea на iOS через `SetUseSafeArea(true)`), `CustomEntry.cs` (`eEntryInputType`, `CustomEntry`, `CodeUnitToInputTypeConverter`), `Helper.cs` (фабрика `CameraView`), `KeyEventMessage.cs`, `TextLengthToFontSizeConverter.cs`.
   - `Template/`: `QuestionTemplateSelector.cs`, `QuestionHeadTemplate`, `QuestionItemTemplate`, `QuestionChecklistTemplate`, `ExpirationDateElementTemplate`, `WareItemTemplate`, `SectionHeaderTemplate`, `MRDialog` (`DialogTitle`, `EntryInputType`, `FocusEntry()`), `SaveChangesPopup`, `IViewRDI.cs`.

---

## 2. Матриця апаратних ТЗД-сканерів (Android)

Визначення типу пристрою відбувається в `BRB5.1/ProtoBRB.cs` (`GetTypeScaner()`) за `DeviceInfo.Manufacturer` та `DeviceInfo.Model`, а прийом сканувань — у `BRB5.1/Platforms/Android/BarCodeBroadcastReceiver.cs`:

| Група пристроїв (`eTypeScaner`) | Broadcast Action (`IntentEvent`) | Ключ Extra (`IntentEventValue`) | Формат |
|---|---|---|---|
| PointMobile (`PM351`, `PM352`, `PM451`, `PM550`, `PM84`, `PM68`) | `device.scanner.EVENT` | `EXTRA_EVENT_DECODE_VALUE` | `byte[]` |
| Zebra / Motorola (`Zebra`, `ZebraWithOutKeyBoard` / `TC56`) | `ua.UniCS.TM.BRB` | `com.symbol.datawedge.data_string` | `string` |
| Chainway (`C61`, `C61P`, `C66`, `MC95`), Newland (`NLS_MT67`, `NLS_MT93`), Bita (`BitaHC61`), Metapace (`MetapaceM_K4`), MEFERI (`MEFERI_ME61`) | `com.scanner.broadcast` | `data` | `string` |
| Звичайний смартфон / iOS (`Camera`, `iOS`) | Не використовує BroadcastReceiver | Камера (`BarcodeScanning.Native.Maui`) | UI-подія |

> Примітка: у `Model/Config.cs` властивість `IsCreateBroadcastReceiver` вимикає створення `MyBroadcastReceiver` для `PM550`, `ChainwayC61`, `BitaHC61` та камерних режимів; `IsSoftKeyboard` визначає, чи має пристрій фізичну клавіатуру (використовується зокрема в `CustomEntry.ResolveSuppressSoftKeyboard()`).

---

## 3. Бізнес-логіка (`BL/`) та локальна SQLite-БД (`BRB6.db`)

### Розподіл `partial class BL`
- `BL/BL.cs` — сінглтон `GetBL()`, пакетна відправка логів цін `SendLogPrice()` (до 20 пакетів по 100 записів), друк пакетів `PrintPackage()`, пошук товару за ШК `GetWaresFromBarcode()`, пошук складів.
- `BL/BL_Main.cs` — `Init()` (завантаження `Config` з SQLite, запуск 30-хвилинного `TimerLoadGuid`), `OnButtonLogin()` (збереження креденшалів, очищення старих каталогів рейтингів для `Sim23`, щоденне автозавантаження довідників `LoadGuid()`).
- `BL/BL_Doc.cs` — підрахунок введеної кількості `CountBeforeQuantity()`, скидання позицій `Reset()`, чергування кольорів списку `SetColorType()`.
- `BL/BL_PriceCheck.cs` — `FoundWares()` (онлайн/офлайн пошук, логування в `LogPrice`), логіка подвійного сканування `SearchDoubleScan()` (звірка товару і цінника, статуси `100/101/102`).
- `BL/BL_Raiting.cs` — логіка оцінювання питань/розділів (`ChangeRaiting`), побудова ієрархії (`LoadDataRDI`), експорт/імпорт CSV (`CsvHelper`).
- `BL/BL_Settings.cs` — збереження налаштувань у SQLite (`SaveSettings`), генерація дефолтних `ApiUrl1..4` за `eCompany` (`GenApiUrl`), визначення складу за підмережею IP (`FindWhIP`).
- `BL/FTP.cs` — допоміжна робота з FTP (залишилася для FTP-сценаріїв).

### Схема та міграції SQLite (`BL/DB.cs`)
Файл бази: `<WorkPath>/db/BRB6.db` (`BRB6`) або `<AppDataDirectory / CurrentDir>/BRB6.db` (`PriceChecker`). Поточна версія схеми: **`Ver = 27`**.

Основні таблиці:
- **Довідники**: `Wares`, `UnitDimension`, `AdditionUnit`, `BarCode`, `GroupWares`, `SKU`, `Reason`, `Warehouse`, `TypeWarehouse`.
- **Користувачі та конфіг**: `User`, `Config` (ключ-значення `NameVar`/`DATAVar`/`TYPEVar`).
- **Документи**: `Doc`, `DocWares`, `DocWaresSample`.
- **Прайсчек**: `LogPrice` (історія сканувань, статусів, пакетів друку, поповнень, МР).
- **Рейтинги**: `RaitingTemplate`, `RaitingTemplateItem`, `RaitingDocItem`.
- **Терміни придатності**: `DocWaresExpirationSample`, `DocWaresExpiration`.

Міграції виконуються у конструкторі `DB` послідовними `SqlTo11`..`SqlTo27` при невідповідності збереженої версії. При додаванні нових колонок обов'язково оновлювати і `SqlCreateDB`, і новий `SqlToXX`, і константу `Ver`.

---

## 4. Шар конекторів (`BL/Connector/`) та парсинг ШК

- **Базовий клас** (`Model/Connector.cs`): визначає віртуальний контракт (`LoginAsync`, `LoadGuidDataAsync`, `LoadDocsDataAsync`, `SendDocsDataAsync`, `CreateDoc`, `SendLogPrice`, `SendRatingAsync`, `SendRatingFilesAsync`, `PrintHTTP`, `GetPrice`, `GetTypeDoc`) та універсальний парсер `ParsedBarCode(string, bool)` (зберігає `IsHandInput = pIsHandInput`) на основі правил `CustomerBarCode` із сервера (вагові/штучні ШК, цінники, артикули, SKU, купони, MatrixCode `010...`).
- **Фабрика** (`BL/Connector/ConnectorBase.cs`): `GetInstance()` повертає єдиний екземпляр `ConnectorUniversal`; `SaveGuide()` пакетно зберігає довідники в `DB` з оновленням `Config.OnProgress`.
- **Основний конектор** (`BL/Connector/ConnectorUniversal.cs`): працює з API через `GetDataHTTP` (ендпоїнти `DCT/Login`, `DCT/GetGuid` тощо). При `Config.LocalCompany == eCompany.Sim23` створює внутрішній `СonnectorLocal = new ConnectorSE()` для специфічних локальних операцій.
- **Спеціалізовані / legacy конектори**:
  - `ConnectorSE.cs` — реалізація протоколу Sim23 (використовується як `СonnectorLocal` всередині `ConnectorUniversal`).
  - `ConnectorPSU.cs` — обгортка, що делегує виклики в `ConnectorUniversal`.
  - `ConnectorSE_FTP.cs` — legacy FTP-конектор.
- **HTTP-транспорт** (`BL/Connector/GetDataHTTP.cs`): підтримує 4 групи URL (`ApiUrl1..ApiUrl4`); у кожному рядку можна задавати кілька резервних адрес через `;` для автоматичного перемикання.

---

## 5. Кіоск `PriceChecker/`

Окремий MAUI-додаток (`PriceChecker/PriceChecker.csproj`), який перевикористовує `BL`, `Model` та `../UniCS.TM/*`:
- **Старт**: `MauiProgram.cs` задає `Config.Company = eCompany.Universal`, а на Windows переводить вікно у `AppWindowPresenterKind.FullScreen`. `App.xaml.cs` читає `appsettings.json` (`ComPortScaner`, `Login`, `Password`), запускає `ScanerCom` (9600 baud, `SerialPortStream`), фіксує розмір вікна `1024×768` та при необробленій помилці запускає `explorer.exe` для відновлення оболонки кіоска.
- **Навігація (`AppShell.xaml`)**: стартова `View/SplashPage.xaml(.cs)` (автологін, завантаження довідників, брендинг за `Config.CodeTM`: Vopak / Spar / Koshik, прийом ШК зі сканера або екранної клавіатури `NumericKeyboard`), перехід у `View/CustomerInfo.xaml` (для покупця) або авторизовані Flyout-розділи `View/AdminPriceChecker.xaml` (перевірка цін і пакетів з автоповерненням по таймеру 60 с), `View/PrintPage.xaml` та `View/PrintWares.xaml` (установка цін і друк пакетів).
- **Клавіатура**: має власні `PriceChecker/View/BaseContentPage.cs` (`NokeyBoard()`) і `PriceChecker/View/CustomEntry.cs` (не використовує `BRB6.Handlers.CustomEntryHandler`).

---

## 6. Legacy-модулі поза `BRB6.sln`

Збережені в репозиторії для історії/зворотної сумісності, але не входять до активного `BRB6.sln`:
- `BRB5/BRB5`, `BRB5/BRB5.Android`, `BRB5/BRB5.iOS` — попереднє покоління на Xamarin.Forms 5 (`netstandard2.1`), залежало від `DLL/Utils.dll` та `ZXing.Net.Mobile*`.
- `BRB5/BRB5Core` — проміжний етап міграції на `.NET 8 MAUI` (бібліотека).
- `ZXing.Net.Mobile/`, `ZXing.Net.Mobile.Forms/`, `Art/` — локальні вихідники сканера ZXing для Xamarin.Forms.
- `Test/Test.csproj` — стара `net5.0` консольна утиліта для ручних експериментів (посилається на старий `BRB5.csproj`).
