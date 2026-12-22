using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;

namespace BRB6.View
{
    public class BaseContentPage : ContentPage
    {
        internal bool IsLegacyNoKeyboard { get; private set; }

        public BaseContentPage()
        {
            this.On<iOS>().SetUseSafeArea(true);
        }

        /// <summary>
        /// Перехідний метод для немігрованих сторінок.
        /// Замість глобального EntryHandler.Mapper позначає лише поточну сторінку;
        /// для нових і мігрованих сторінок використовуйте CustomEntry.InputType.
        /// </summary>
        protected void NokeyBoard()
        {
            IsLegacyNoKeyboard = true;
        }
    }
}