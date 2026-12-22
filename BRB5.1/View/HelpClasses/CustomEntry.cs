using System.Globalization;
using BRB5.Model;
using BRB6.Template;

namespace BRB6.View
{
    public enum eEntryInputType
    {
        /// <summary>
        /// Перехідний режим для немігрованих сторінок (підтримка старого NokeyBoard()).
        /// </summary>
        Legacy = 0,

        /// <summary>
        /// Текстовий ввід (логін, пароль, URL, фільтри) — екранна клавіатура завжди дозволена.
        /// </summary>
        Text,

        /// <summary>
        /// Цілі числа (штрихкод, штучний товар) — на Android ТЗД з фіз. клавою екранна клавіатура заблокована;
        /// на iOS — NumberPad + кнопка «Готово».
        /// </summary>
        Integer,

        /// <summary>
        /// Дробові числа (ваговий товар, ціна) — на Android ТЗД з фіз. клавою екранна клавіатура заблокована;
        /// на iOS — DecimalPad + кнопка «Готово»; нормалізація коми в крапку з одним роздільником.
        /// </summary>
        Decimal
    }

    public class CustomEntry : Entry
    {
        public static readonly BindableProperty InputTypeProperty =
            BindableProperty.Create(
                nameof(InputType),
                typeof(eEntryInputType),
                typeof(CustomEntry),
                eEntryInputType.Legacy);

        public eEntryInputType InputType
        {
            get => (eEntryInputType)GetValue(InputTypeProperty);
            set => SetValue(InputTypeProperty, value);
        }

        public static readonly BindableProperty SelectAllOnFocusProperty =
            BindableProperty.Create(
                nameof(SelectAllOnFocus),
                typeof(bool),
                typeof(CustomEntry),
                false);

        public bool SelectAllOnFocus
        {
            get => (bool)GetValue(SelectAllOnFocusProperty);
            set => SetValue(SelectAllOnFocusProperty, value);
        }

        /// <summary>
        /// Ставить фокус у поле лише на пристроях з фізичною клавіатурою (!Config.IsSoftKeyboard),
        /// щоб на телефонах та сенсорних ТЗД не відкривати екранну клавіатуру автоматично.
        /// </summary>
        public void FocusOnHardKeyboard()
        {
            if (!Config.IsSoftKeyboard)
                Dispatcher.Dispatch(() => Focus());
        }

        /// <summary>
        /// Ставить фокус у поле для продовження вводу:
        /// на ТЗД (!Config.IsSoftKeyboard) — без екранної клавіатури;
        /// на телефонах (Config.IsSoftKeyboard) — одразу показує екранну клавіатуру без потреби повторного тапу.
        /// </summary>
        public void FocusForInput()
        {
            if (Handler is BRB6.Handlers.CustomEntryHandler customHandler)
                customHandler.FocusForInput();
            else
                Focus();
        }

        /// <summary>
        /// Ставить фокус і виділяє весь текст БЕЗ показу екранної клавіатури (Android — ТЗД і телефони),
        /// залишаючи виділення при наступному тапі на телефоні для виклику клавіатури.
        /// На iOS не викликає клавіатуру (виділення спрацює при тапі через SelectAllOnFocus).
        /// </summary>
        public void FocusSelectAllWithoutKeyboard()
        {
            Dispatcher.Dispatch(() =>
            {
                if (Handler is BRB6.Handlers.CustomEntryHandler customHandler)
                    customHandler.FocusSelectAllWithoutKeyboard();
            });
        }

        internal bool ResolveSuppressSoftKeyboard()
        {
            if (Config.IsSoftKeyboard)
                return false;

            return InputType switch
            {
                eEntryInputType.Integer => true,
                eEntryInputType.Decimal => true,
                eEntryInputType.Text => false,
                eEntryInputType.Legacy => IsInsideLegacyNoKeyboardHost(),
                _ => false
            };
        }

        private bool IsInsideLegacyNoKeyboardHost()
        {
            Element current = Parent;
            while (current != null)
            {
                if (current is BaseContentPage page)
                    return page.IsLegacyNoKeyboard;

                if (current is ExpirationDateElementTemplate template && template.IsLegacyNoKeyboard)
                    return true;

                current = current.Parent;
            }

            return false;
        }
    }

    public class CodeUnitToInputTypeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int codeUnit && codeUnit == Config.GetCodeUnitWeight)
                return eEntryInputType.Decimal;

            return eEntryInputType.Integer;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class CodeUnitToKeyboardConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (DeviceInfo.Platform == DevicePlatform.iOS) return Keyboard.Default;
            if (value is int codeUnit && codeUnit == Config.GetCodeUnitWeight) return Keyboard.Telephone;

            return Keyboard.Numeric;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
