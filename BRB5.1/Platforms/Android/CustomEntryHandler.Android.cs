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

public class NoSoftKeyboardEditText : AppCompatEditText
{
    private bool _preserveSelectionOnNextTouch;

    public bool SuppressSoftKeyboard { get; set; }
    public bool SelectAllOnTouch { get; set; }
    public Action OnHardwareEnterPressed { get; set; }

    public NoSoftKeyboardEditText(Context context) : base(context) { }

    public void ArmSelectionPreserveOnNextTouch()
    {
        _preserveSelectionOnNextTouch = true;
    }

    protected override void OnFocusChanged(bool gainFocus, FocusSearchDirection direction, Android.Graphics.Rect previouslyFocusedRect)
    {
        base.OnFocusChanged(gainFocus, direction, previouslyFocusedRect);

        if (gainFocus && SuppressSoftKeyboard)
        {
            ShowSoftInputOnFocus = false;
            HideSoftKeyboard();
        }

        if (gainFocus && SelectAllOnTouch && Length() > 0)
        {
            _preserveSelectionOnNextTouch = true;
            Post(SelectAll);
        }
        else if (!gainFocus)
        {
            _preserveSelectionOnNextTouch = false;
        }
    }

    public override bool OnTouchEvent(MotionEvent e)
    {
        bool wasFullSelection = SelectAllOnTouch
            && Length() > 0
            && (_preserveSelectionOnNextTouch || (SelectionStart == 0 && SelectionEnd == Length()));

        bool handled = base.OnTouchEvent(e);

        if (e?.Action == MotionEventActions.Up)
        {
            if (SuppressSoftKeyboard)
            {
                ShowSoftInputOnFocus = false;
                HideSoftKeyboard();
                Post(HideSoftKeyboard);
            }
            else if (wasFullSelection)
            {
                _preserveSelectionOnNextTouch = false;
                Post(SelectAll);
            }
        }

        return handled;
    }

    public override bool OnKeyDown(Keycode keyCode, KeyEvent e)
    {
        if (SuppressSoftKeyboard && keyCode is Keycode.Enter or Keycode.NumpadEnter)
        {
            if (e?.RepeatCount == 0)
                OnHardwareEnterPressed?.Invoke();
            return true;
        }

        return base.OnKeyDown(keyCode, e);
    }

    public override bool OnKeyUp(Keycode keyCode, KeyEvent e)
    {
        if (SuppressSoftKeyboard && keyCode is Keycode.Enter or Keycode.NumpadEnter)
            return true;

        return base.OnKeyUp(keyCode, e);
    }

    public void HideSoftKeyboard()
    {
        var imm = base.Context?.GetSystemService(Android.Content.Context.InputMethodService) as InputMethodManager;
        if (imm != null && WindowToken != null)
            imm.HideSoftInputFromWindow(WindowToken, HideSoftInputFlags.None);
    }
}

public partial class CustomEntryHandler
{
    private static readonly IntegerNumberKeyListener SharedIntegerKeyListener = new();
    private static readonly DecimalNumberKeyListener SharedDecimalKeyListener = new();
    private static readonly IntegerInputFilter SharedIntegerFilter = new();
    private static readonly DecimalInputFilter SharedDecimalFilter = new();

    private IKeyListener _defaultKeyListener;

    protected override AppCompatEditText CreatePlatformView()
        => new NoSoftKeyboardEditText(Context);

    protected override void ConnectHandler(AppCompatEditText platformView)
    {
        base.ConnectHandler(platformView);

        _defaultKeyListener = platformView.KeyListener;

        if (platformView is NoSoftKeyboardEditText editText)
            editText.OnHardwareEnterPressed = OnHardwareEnterPressed;

        if (VirtualView is CustomEntry entry)
        {
            entry.ParentChanged += OnEntryHierarchyChanged;
            entry.Loaded += OnEntryHierarchyChanged;
        }

        ApplyInputConfiguration();
    }

    protected override void DisconnectHandler(AppCompatEditText platformView)
    {
        if (platformView is NoSoftKeyboardEditText editText)
            editText.OnHardwareEnterPressed = null;

        if (VirtualView is CustomEntry entry)
        {
            entry.ParentChanged -= OnEntryHierarchyChanged;
            entry.Loaded -= OnEntryHierarchyChanged;
        }

        base.DisconnectHandler(platformView);
    }

    private void OnHardwareEnterPressed()
        => VirtualView?.Completed();

    private void OnEntryHierarchyChanged(object sender, EventArgs e)
        => ApplyInputConfiguration();

    private partial bool TryHandleCustomFocus(object args)
    {
        if (PlatformView is not NoSoftKeyboardEditText editText || VirtualView is not CustomEntry entry)
            return false;

        ApplyInputConfiguration();

        if (!editText.SuppressSoftKeyboard)
            return false;

        // Перехоплюємо Focus ДО ViewHandler.MapFocus, бо стандартний MAUI MapFocus
        // після RequestFocus() напряму викликає KeyboardManager.ShowKeyboard / imm.ShowSoftInput(),
        // ігноруючи ShowSoftInputOnFocus = false (особливо коли фокус вже був на полі).
        editText.ShowSoftInputOnFocus = false;
        bool focused = editText.IsFocused || editText.RequestFocus();
        editText.HideSoftKeyboard();
        editText.Post(editText.HideSoftKeyboard);

        if (args is FocusRequest request)
            request.TrySetResult(focused);

        return true;
    }

    partial void FocusSelectAllWithoutKeyboardNative()
    {
        if (PlatformView is not NoSoftKeyboardEditText editText || VirtualView is not CustomEntry)
            return;

        ApplyInputConfiguration();

        editText.Post(() =>
        {
            bool suppress = editText.SuppressSoftKeyboard;
            editText.ShowSoftInputOnFocus = false;

            if (!editText.IsFocused)
                editText.RequestFocus();

            if (editText.Length() > 0)
            {
                editText.SelectAll();
                editText.ArmSelectionPreserveOnNextTouch();
            }

            editText.HideSoftKeyboard();
            editText.Post(() =>
            {
                editText.ShowSoftInputOnFocus = !suppress;
                if (suppress)
                    editText.HideSoftKeyboard();
            });
        });
    }

    partial void ApplyInputConfiguration()
    {
        if (PlatformView is not NoSoftKeyboardEditText editText || VirtualView is not CustomEntry entry)
            return;

        bool suppress = entry.ResolveSuppressSoftKeyboard();
        editText.SuppressSoftKeyboard = suppress;
        editText.SelectAllOnTouch = entry.SelectAllOnFocus;
        editText.SetSelectAllOnFocus(entry.SelectAllOnFocus);
        editText.ShowSoftInputOnFocus = !suppress;

        if (suppress && editText.IsFocused)
            editText.HideSoftKeyboard();

        switch (entry.InputType)
        {
            case eEntryInputType.Integer:
                editText.KeyListener = SharedIntegerKeyListener;
                editText.ImeOptions = ImeAction.Done;
                SetInputFilters(editText, entry.MaxLength, SharedIntegerFilter);
                break;

            case eEntryInputType.Decimal:
                editText.KeyListener = SharedDecimalKeyListener;
                editText.ImeOptions = ImeAction.Done;
                SetInputFilters(editText, entry.MaxLength, SharedDecimalFilter);
                break;

            case eEntryInputType.Text:
                if (editText.KeyListener is IntegerNumberKeyListener or DecimalNumberKeyListener && _defaultKeyListener != null)
                    editText.KeyListener = _defaultKeyListener;
                SetInputFilters(editText, entry.MaxLength, null);
                break;

            case eEntryInputType.Legacy:
            default:
                break;
        }

        // Гарантуємо збереження прапорця після будь-якої зміни KeyListener / InputType
        editText.ShowSoftInputOnFocus = !suppress;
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

    private sealed class IntegerNumberKeyListener : NumberKeyListener
    {
        private static readonly char[] AcceptedChars = ['0', '1', '2', '3', '4', '5', '6', '7', '8', '9'];
        public override InputTypes InputType => InputTypes.ClassNumber;
        protected override char[] GetAcceptedChars() => AcceptedChars;
    }

    private sealed class DecimalNumberKeyListener : NumberKeyListener
    {
        private static readonly char[] AcceptedChars = ['0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '.', ','];
        public override InputTypes InputType => InputTypes.ClassNumber | InputTypes.NumberFlagDecimal;
        protected override char[] GetAcceptedChars() => AcceptedChars;
    }

    private sealed class IntegerInputFilter : Java.Lang.Object, IInputFilter
    {
        public Java.Lang.ICharSequence FilterFormatted(Java.Lang.ICharSequence source, int start, int end, ISpanned dest, int dstart, int dend)
        {
            if (source == null || start >= end)
                return null;

            bool changed = false;
            StringBuilder sb = null;

            for (int i = start; i < end; i++)
            {
                char c = source.CharAt(i);
                if (c is >= '0' and <= '9')
                {
                    sb?.Append(c);
                }
                else
                {
                    if (!changed)
                    {
                        changed = true;
                        sb = new StringBuilder(end - start);
                        for (int j = start; j < i; j++)
                            sb.Append(source.CharAt(j));
                    }
                }
            }

            return changed ? new Java.Lang.String(sb?.ToString() ?? string.Empty) : null;
        }
    }

    private sealed class DecimalInputFilter : Java.Lang.Object, IInputFilter
    {
        public Java.Lang.ICharSequence FilterFormatted(Java.Lang.ICharSequence source, int start, int end, ISpanned dest, int dstart, int dend)
        {
            if (source == null || start >= end)
                return null;

            bool hasSeparator = false;
            if (dest != null)
            {
                int destLen = dest.Length();
                for (int i = 0; i < dstart && i < destLen; i++)
                {
                    if (dest.CharAt(i) is '.' or ',')
                    {
                        hasSeparator = true;
                        break;
                    }
                }

                if (!hasSeparator)
                {
                    for (int i = dend; i < destLen; i++)
                    {
                        if (dest.CharAt(i) is '.' or ',')
                        {
                            hasSeparator = true;
                            break;
                        }
                    }
                }
            }

            bool changed = false;
            var sb = new StringBuilder(end - start);

            for (int i = start; i < end; i++)
            {
                char c = source.CharAt(i);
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
