#if ANDROID
using System.Text;
using Android.Content;
using Android.Text;
using Android.Text.Method;
using Android.Views;
using Android.Views.InputMethods;
using AndroidX.AppCompat.Widget;
using BRB6.View;
using Microsoft.Maui;

namespace BRB6.Handlers;

public partial class CustomEntryHandler
{
    private static readonly DecimalNumberKeyListener SharedDecimalKeyListener = new();
    private static readonly DecimalInputFilter SharedDecimalFilter = new();

    private IKeyListener _defaultKeyListener;
    private bool _hasAppliedConfig;
    private eEntryInputType _appliedInputType;
    private ReturnType _appliedReturnType;
    private int _appliedMaxLength;
    private bool _appliedSuppress;
    private bool _appliedSelectAll;
    private bool _preserveSelectionOnNextTouch;

    // Використовуємо стандартний base.CreatePlatformView() (MauiAppCompatEditText) без кастомного Java-підкласу
    protected override void ConnectHandler(AppCompatEditText platformView)
    {
        base.ConnectHandler(platformView);

        // Вимикаємо EmojiCompat, щоб уникнути крашу AndroidX EmojiTextWatcher
        // ("end should be < than charSequence length") при двосторонньому біндінгу decimal (напр. ".9" -> "0.9")
        platformView.EmojiCompatEnabled = false;

        _defaultKeyListener = platformView.KeyListener;
        _hasAppliedConfig = false;
        _preserveSelectionOnNextTouch = false;

        platformView.FocusChange += OnPlatformFocusChange;
        platformView.Touch += OnPlatformTouch;

        if (VirtualView is CustomEntry entry && entry.InputType == eEntryInputType.Legacy)
        {
            entry.ParentChanged += OnEntryHierarchyChanged;
            entry.Loaded += OnEntryHierarchyChanged;
        }

        ApplyInputConfiguration();
    }

    protected override void DisconnectHandler(AppCompatEditText platformView)
    {
        platformView.FocusChange -= OnPlatformFocusChange;
        platformView.Touch -= OnPlatformTouch;

        if (VirtualView is CustomEntry entry)
        {
            entry.ParentChanged -= OnEntryHierarchyChanged;
            entry.Loaded -= OnEntryHierarchyChanged;
        }

        _defaultKeyListener = null;
        _hasAppliedConfig = false;
        _preserveSelectionOnNextTouch = false;

        base.DisconnectHandler(platformView);
    }

    private void OnEntryHierarchyChanged(object sender, EventArgs e)
        => ApplyInputConfiguration();

    private void OnPlatformFocusChange(object sender, Android.Views.View.FocusChangeEventArgs e)
    {
        if (PlatformView is not AppCompatEditText editText)
            return;

        if (e.HasFocus)
        {
            ApplyInputConfiguration();

            if (_appliedSuppress)
            {
                editText.ShowSoftInputOnFocus = false;
                HideSoftKeyboard(editText);
            }

            if (_appliedSelectAll && editText.Length() > 0)
                _preserveSelectionOnNextTouch = true;
        }
        else
        {
            _preserveSelectionOnNextTouch = false;
        }
    }

    private void OnPlatformTouch(object sender, Android.Views.View.TouchEventArgs e)
    {
        e.Handled = false;

        if (PlatformView is not AppCompatEditText editText || e.Event?.Action != MotionEventActions.Up)
            return;

        if (_appliedSuppress)
        {
            editText.ShowSoftInputOnFocus = false;
            HideSoftKeyboard(editText);
        }
        else if (_appliedSelectAll && editText.Length() > 0)
        {
            bool wasFullSelection = _preserveSelectionOnNextTouch
                || (editText.SelectionStart == 0 && editText.SelectionEnd == editText.Length());

            if (wasFullSelection)
            {
                _preserveSelectionOnNextTouch = false;
                editText.Post(editText.SelectAll);
            }
        }
    }

    private partial bool TryHandleCustomFocus(object args)
    {
        if (PlatformView is not AppCompatEditText editText || VirtualView is not CustomEntry)
            return false;

        ApplyInputConfiguration();

        if (!_appliedSuppress)
            return false;

        // Перехоплюємо Focus ДО ViewHandler.MapFocus, щоб MAUI не викликав KeyboardManager.ShowKeyboard / imm.ShowSoftInput().
        editText.ShowSoftInputOnFocus = false;
        bool focused = editText.IsFocused || editText.RequestFocus();
        HideSoftKeyboard(editText);

        if (args is FocusRequest request)
            request.TrySetResult(focused);

        return true;
    }

    partial void FocusForInputNative()
    {
        if (PlatformView is not AppCompatEditText editText || VirtualView is not CustomEntry)
            return;

        ApplyInputConfiguration();

        if (_appliedSuppress)
        {
            editText.ShowSoftInputOnFocus = false;
            if (!editText.IsFocused)
                editText.RequestFocus();

            if (_appliedSelectAll && editText.Length() > 0)
                editText.SelectAll();

            HideSoftKeyboard(editText);
            return;
        }

        editText.ShowSoftInputOnFocus = true;
        if (!editText.IsFocused)
            editText.RequestFocus();

        if (_appliedSelectAll && editText.Length() > 0)
        {
            editText.SelectAll();
            _preserveSelectionOnNextTouch = false;
        }

        var imm = editText.Context?.GetSystemService(Android.Content.Context.InputMethodService) as InputMethodManager;
        imm?.ShowSoftInput(editText, ShowFlags.Implicit);
    }

    partial void FocusSelectAllWithoutKeyboardNative()
    {
        if (PlatformView is not AppCompatEditText editText || VirtualView is not CustomEntry)
            return;

        ApplyInputConfiguration();

        if (_appliedSuppress)
        {
            editText.ShowSoftInputOnFocus = false;
            if (!editText.IsFocused)
                editText.RequestFocus();

            if (editText.Length() > 0)
                editText.SelectAll();

            HideSoftKeyboard(editText);
            return;
        }

        // На Android-телефонах: виділяємо текст без показу клавіатури, потім повертаємо можливість відкрити клавіатуру по тапу
        editText.Post(() =>
        {
            editText.ShowSoftInputOnFocus = false;

            if (!editText.IsFocused)
                editText.RequestFocus();

            if (editText.Length() > 0)
            {
                editText.SelectAll();
                _preserveSelectionOnNextTouch = true;
            }

            HideSoftKeyboard(editText);
            editText.Post(() => editText.ShowSoftInputOnFocus = true);
        });
    }

    partial void ApplyInputConfiguration()
    {
        if (PlatformView is not AppCompatEditText editText || VirtualView is not CustomEntry entry)
            return;

        bool suppress = entry.ResolveSuppressSoftKeyboard();
        bool selectAll = entry.SelectAllOnFocus;
        eEntryInputType inputType = entry.InputType;
        ReturnType returnType = entry.ReturnType;
        int maxLength = entry.MaxLength;

        bool keyListenerDrifted = inputType switch
        {
            eEntryInputType.Integer => editText.KeyListener is not DigitsKeyListener
                || (editText.InputType & InputTypes.MaskClass) != InputTypes.ClassNumber,
            eEntryInputType.Decimal => !ReferenceEquals(editText.KeyListener, SharedDecimalKeyListener)
                || (editText.InputType & (InputTypes.MaskClass | InputTypes.NumberFlagDecimal)) != (InputTypes.ClassNumber | InputTypes.NumberFlagDecimal),
            _ => false
        };

        if (_hasAppliedConfig
            && !keyListenerDrifted
            && _appliedSuppress == suppress
            && _appliedSelectAll == selectAll
            && _appliedInputType == inputType
            && _appliedReturnType == returnType
            && _appliedMaxLength == maxLength)
        {
            return;
        }

        bool needKeyboardSetup = !_hasAppliedConfig
            || keyListenerDrifted
            || _appliedInputType != inputType
            || _appliedReturnType != returnType
            || _appliedMaxLength != maxLength;

        if (!_hasAppliedConfig || _appliedSelectAll != selectAll)
            editText.SetSelectAllOnFocus(selectAll);

        if (entry.HeightRequest > 0 && entry.HeightRequest < 36)
        {
            editText.SetPadding(editText.PaddingLeft, 0, editText.PaddingRight, 0);
            editText.SetIncludeFontPadding(false);
            editText.Gravity = GravityFlags.CenterVertical | GravityFlags.Start;
        }

        editText.ShowSoftInputOnFocus = !suppress;

        if (needKeyboardSetup)
        {
            switch (inputType)
            {
                case eEntryInputType.Integer:
                    editText.KeyListener = DigitsKeyListener.GetInstance("0123456789");
                    editText.ImeOptions = ToImeAction(returnType);
                    SetInputFilters(editText, maxLength, null);
                    break;

                case eEntryInputType.Decimal:
                    editText.KeyListener = SharedDecimalKeyListener;
                    editText.ImeOptions = ToImeAction(returnType);
                    SetInputFilters(editText, maxLength, SharedDecimalFilter);
                    break;

                case eEntryInputType.Text:
                    if (editText.KeyListener is DigitsKeyListener or DecimalNumberKeyListener && _defaultKeyListener != null)
                        editText.KeyListener = _defaultKeyListener;
                    SetInputFilters(editText, maxLength, null);
                    break;

                case eEntryInputType.Legacy:
                default:
                    break;
            }

            editText.ShowSoftInputOnFocus = !suppress;
        }

        if (suppress && editText.IsFocused && (!_hasAppliedConfig || !_appliedSuppress))
            HideSoftKeyboard(editText);

        _appliedSuppress = suppress;
        _appliedSelectAll = selectAll;
        _appliedInputType = inputType;
        _appliedReturnType = returnType;
        _appliedMaxLength = maxLength;
        _hasAppliedConfig = true;
    }

    private static ImeAction ToImeAction(ReturnType returnType) => returnType switch
    {
        ReturnType.Next => ImeAction.Next,
        ReturnType.Search => ImeAction.Search,
        ReturnType.Send => ImeAction.Send,
        ReturnType.Go => ImeAction.Go,
        _ => ImeAction.Done
    };

    private static void HideSoftKeyboard(AppCompatEditText editText)
    {
        var token = editText.WindowToken;
        if (token == null)
            return;

        var imm = editText.Context?.GetSystemService(Android.Content.Context.InputMethodService) as InputMethodManager;
        imm?.HideSoftInputFromWindow(token, HideSoftInputFlags.None);
    }

    private static void SetInputFilters(AppCompatEditText editText, int maxLength, IInputFilter customFilter)
    {
        var filters = new List<IInputFilter>(2);
        if (maxLength >= 0 && maxLength < int.MaxValue)
            filters.Add(new InputFilterLengthFilter(maxLength));
        if (customFilter != null)
            filters.Add(customFilter);

        editText.SetFilters(filters.ToArray());
    }

    private sealed class DecimalNumberKeyListener : NumberKeyListener
    {
        private static readonly char[] AcceptedChars = ['0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '.', ','];
        public override InputTypes InputType => InputTypes.ClassNumber | InputTypes.NumberFlagDecimal;
        protected override char[] GetAcceptedChars() => AcceptedChars;
    }

    private sealed class DecimalInputFilter : Java.Lang.Object, IInputFilter
    {
        public Java.Lang.ICharSequence FilterFormatted(Java.Lang.ICharSequence source, int start, int end, ISpanned dest, int dstart, int dend)
        {
            if (source == null || start >= end)
                return null;

            string src = source.ToString();
            if (string.IsNullOrEmpty(src))
                return null;

            int sStart = Math.Clamp(start, 0, src.Length);
            int sEnd = Math.Clamp(end, sStart, src.Length);
            if (sStart >= sEnd)
                return null;

            bool hasSeparator = false;
            if (dest != null && dest.Length() > 0)
            {
                string dst = dest.ToString();
                int dStart = Math.Clamp(dstart, 0, dst.Length);
                int dEnd = Math.Clamp(dend, dStart, dst.Length);

                for (int i = 0; i < dStart; i++)
                {
                    if (dst[i] is '.' or ',')
                    {
                        hasSeparator = true;
                        break;
                    }
                }

                if (!hasSeparator)
                {
                    for (int i = dEnd; i < dst.Length; i++)
                    {
                        if (dst[i] is '.' or ',')
                        {
                            hasSeparator = true;
                            break;
                        }
                    }
                }
            }

            bool changed = false;
            var sb = new StringBuilder(sEnd - sStart);

            for (int i = sStart; i < sEnd; i++)
            {
                char c = src[i];
                if (c is >= '0' and <= '9')
                {
                    sb.Append(c);
                }
                else if (c is '.' or ',')
                {
                    if (!hasSeparator)
                    {
                        hasSeparator = true;
                        sb.Append('.');
                        if (c == ',')
                            changed = true;
                    }
                    else
                    {
                        changed = true;
                    }
                }
                else
                {
                    changed = true;
                }
            }

            return changed ? new Java.Lang.String(sb.ToString()) : null;
        }
    }
}
#endif
