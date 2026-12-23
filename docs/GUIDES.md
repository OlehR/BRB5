# Практичні інструкції розробника (BRB5 / BRB6)

> Збірка покрокових правил і шаблонів для повсякденної розробки в `BRB6`. Нові прикладні інструкції (UI-компоненти, шаблони екранів, міграції, інтеграції обладнання) додавай сюди окремими розділами, щоб [GEMINI.md](../GEMINI.md) залишався компактною картою навігації.

---

## 1. Поля вводу та керування клавіатурою (`CustomEntry`)

Хендлер `CustomEntryHandler` зареєстровано глобально в `BRB5.1/MauiProgram.cs` (`AddHandler<CustomEntry, CustomEntryHandler>()`). Для нових сторінок **не потрібно** викликати жодних методів у конструкторі та не потрібно задавати `Keyboard="Numeric"` / `{OnPlatform ...}` — достатньо підключити `xmlns:controls="clr-namespace:BRB6.View"` і використати `<controls:CustomEntry ... />`.

### Параметри `CustomEntry`
- **`InputType`** (`eEntryInputType`, `BindableProperty`, дефолт `Text`):
  - `Text` — текстовий ввід (логін, пароль, URL, фільтри, номери накладних). Екранна клавіатура **завжди дозволена** на всіх пристроях (iOS, Android-телефони та ТЗД з фіз. клавіатурою), сумісно з `IsPassword="True"`.
  - `Integer` — цілі числа (`0-9`, без `.` і `,`):
    - Android ТЗД (`!Config.IsSoftKeyboard`): екранна клавіатура заблокована при фокусі й тапі, ввід лише з фіз. клавіатури;
    - Android без фіз. клавіатури: цифрова клавіатура (`ClassNumber`);
    - iOS: `NumberPad` + панель із кнопкою «Готово»/«Далі» (викликає `Completed`).
  - `Decimal` — дробові числа (`0-9` і один роздільник; `,` автоматично нормалізується в `.` під `InvariantCulture`):
    - Android ТЗД (`!Config.IsSoftKeyboard`): екранна клавіатура заблокована, ввід із фіз. клавіатури;
    - Android без фіз. клавіатури: цифрова клавіатура з десятковим роздільником (`ClassNumber | NumberFlagDecimal`);
    - iOS: `DecimalPad` + панель із кнопкою «Готово»/«Далі».
- **`SelectAllOnFocus`** (`bool`, дефолт `false`) — виділяє весь текст при отриманні фокусу (на Android також зберігає виділення при повторному тапі для виклику клавіатури, щоб перша цифра замінила старе значення).
- **`ReturnType`** (`Done` / `Next` / `Search` / `Send` / `Go`, дефолт `Done`) — налаштовує кнопку підтвердження на Android (`ImeOptions`) і напис на панелі iOS (`ReturnType="Next"` → «Далі», інакше «Готово»).
- **Динамічний тип ваговий/штучний**: для прив'язки до `CodeUnit` використовуй `CodeUnitToInputTypeConverter` (`CodeUnit == Config.GetCodeUnitWeight ? Decimal : Integer`) або встановлюй `entry.InputType` у коді.
- **У шаблоні `MRDialog`**: передавай `EntryInputType="Integer"` (дефолт) або `EntryInputType="Decimal"`.

### Методи програмного фокусу (замість прямого `entry.Focus()`)
- `entry.FocusOnHardKeyboard()` — ставить фокус **тільки** на ТЗД (`!Config.IsSoftKeyboard`) без показу екранної клавіатури; на телефонах/сенсорних ТЗД нічого не робить.
- `entry.FocusForInput()` — на ТЗД ставить фокус без екранної клавіатури; на телефонах (Android/iOS) ставить фокус і **одразу відкриває** відповідну екранну клавіатуру.
- `entry.FocusSelectAllWithoutKeyboard()` — на Android (ТЗД і телефони) ставить фокус і виділяє весь текст **без показу** екранної клавіатури (на телефоні при наступному тапі клавіатура відкриється зі збереженим виділенням); на iOS клавіатуру не відкриває (виділення спрацює при тапі через `SelectAllOnFocus="True"`).

### Приклад у XAML
```xml
<controls:CustomEntry InputType="Integer"
                      SelectAllOnFocus="True"
                      ReturnType="Done"
                      Text="{Binding BarCodeInput, Mode=TwoWay}" />
```
> **Правила**: для редагованих полів завжди використовуй `controls:CustomEntry` (не `<Entry>`); для `Integer`/`Decimal` не задавай `Keyboard="..."`; на Android у `ManualInput` та інших списках із `CustomEntry` використовуй `CollectionView`, а не `ListView` (бо `ViewCell` блокує програмний фокус).

---

## 2. Зміна схеми локальної SQLite-БД (`BL/DB.cs`)

Міграції в `BRB6.db` виконуються вручну (поточна версія `Ver = 27`). Щоб додати таблицю або колонку:
1. Онови базовий DDL у константі `SqlCreateDB` (для чистих установок).
2. Додай новий скрипт `SqlToXX` (`CREATE TABLE` / `ALTER TABLE`) для оновлення існуючих БД.
3. Підніми `readonly int Ver` на наступне число і додай виконання `SqlToXX` у конструктор `DB`.
4. За потреби додай/онови модель у `Model/DB/*` та методи читання/запису в `BL/DB.cs`.

---

## 3. Підписка на сканер штрихкодів (`Config.BarCode`) на екранах

`Config.BarCode` — це статичний делегат `Action<string>`, який викликається з `MyBroadcastReceiver` (Android ТЗД) або камери:
- Підписуй/перепризначай обробник при вході на сторінку (`OnAppearing`), а при виході (`OnDisappearing` / `Dispose`) обов'язково відписуйся або відновлюй попередній обробник, щоб сканування не потрапляли на закритий екран.
- Для пристроїв із камерою (`Config.IsVisScan`) створюй `CameraView` через `Helper.GetCameraView()`, перевіряй `Permissions.Camera` і вимикай `CameraEnabled = false` у `OnDisappearing`.

---

## 4. Додавання нового екрану / модуля документа (`BRB6`)

1. Наслідуй сторінку від `BaseContentPage` (`BRB5.1/View/HelpClasses/BaseContentPage.cs`), щоб автоматично працював `SetUseSafeArea(true)` на iOS.
2. Додай маршрутизацію за `TypeDoc.KindDoc` (`eKindDoc`) у `BRB5.1/View/MainPage.xaml.cs` (`OnItemTapped`).
3. Для редагування числових/текстових полів застосовуй `<controls:CustomEntry>` згідно з розділом 1.

---

## 5. Додавання нової іконки компанії на Android

1. Додай ресурси іконки в `BRB5.1/Platforms/Android/Resources/mipmap-*`.
2. Додай новий `<activity-alias>` (із `android:enabled="false"` і `android:targetActivity="ua.UniCS.TM.BRB6.MainActivity"`) у `BRB5.1/Platforms/Android/AndroidManifest.xml`.
3. Додай відповідність `eCompany` → alias у словник `companyToAlias` у `BRB5.1/Platforms/Android/IconService.cs`.

