#if IOS
using System.Text;
using BRB6.View;
using CoreGraphics;
using Foundation;
using Microsoft.Maui.Platform;
using UIKit;

namespace BRB6.Handlers;

public partial class CustomEntryHandler
{
    private UIToolbar _doneToolbar;
    private UIBarButtonItem _doneButton;
    private UITextFieldChange _defaultShouldChangeCharacters;

    protected override void ConnectHandler(MauiTextField platformView)
    {
        base.ConnectHandler(platformView);
        _defaultShouldChangeCharacters = platformView.ShouldChangeCharacters;
        platformView.EditingDidBegin += OnEditingDidBegin;
        ApplyInputConfiguration();
    }

    protected override void DisconnectHandler(MauiTextField platformView)
    {
        platformView.EditingDidBegin -= OnEditingDidBegin;
        platformView.ShouldChangeCharacters = _defaultShouldChangeCharacters;
        platformView.InputAccessoryView = null;

        _doneButton?.Dispose();
        _doneButton = null;
        _doneToolbar?.Dispose();
        _doneToolbar = null;

        base.DisconnectHandler(platformView);
    }

    private void OnEditingDidBegin(object sender, EventArgs e)
    {
        if (VirtualView is CustomEntry { SelectAllOnFocus: true } && PlatformView is { Text.Length: > 0 } textField)
        {
            NSRunLoop.Main.BeginInvokeOnMainThread(() => textField.SelectAll(null));
        }
    }

    private partial bool TryHandleCustomFocus(object args) => false;

    partial void FocusForInputNative()
    {
        PlatformView?.BecomeFirstResponder();
    }

    partial void ApplyInputConfiguration()
    {
        if (PlatformView is not MauiTextField textField || VirtualView is not CustomEntry entry)
            return;

        switch (entry.InputType)
        {
            case eEntryInputType.Integer:
                textField.KeyboardType = UIKeyboardType.NumberPad;
                textField.InputAccessoryView = GetOrCreateDoneToolbar(entry.ReturnType);
                textField.ShouldChangeCharacters = OnIntegerShouldChangeCharacters;
                break;

            case eEntryInputType.Decimal:
                textField.KeyboardType = UIKeyboardType.DecimalPad;
                textField.InputAccessoryView = GetOrCreateDoneToolbar(entry.ReturnType);
                textField.ShouldChangeCharacters = OnDecimalShouldChangeCharacters;
                break;

            case eEntryInputType.Text:
                textField.KeyboardType = UIKeyboardType.Default;
                textField.InputAccessoryView = null;
                textField.ShouldChangeCharacters = _defaultShouldChangeCharacters;
                break;

            case eEntryInputType.Legacy:
            default:
                textField.InputAccessoryView = null;
                textField.ShouldChangeCharacters = _defaultShouldChangeCharacters;
                break;
        }

        if (textField.IsFirstResponder)
            textField.ReloadInputViews();
    }

    private UIToolbar GetOrCreateDoneToolbar(ReturnType returnType)
    {
        string title = returnType == ReturnType.Next ? "Далі" : "Готово";

        if (_doneToolbar != null)
        {
            if (_doneButton != null)
                _doneButton.Title = title;
            return _doneToolbar;
        }

        var toolbar = new UIToolbar(new CGRect(0, 0, 320, 44))
        {
            BarStyle = UIBarStyle.Default,
            Translucent = true,
            AutoresizingMask = UIViewAutoresizing.FlexibleWidth
        };

        var flexSpace = new UIBarButtonItem(UIBarButtonSystemItem.FlexibleSpace);
        _doneButton = new UIBarButtonItem(title, UIBarButtonItemStyle.Done, OnDoneClicked);
        toolbar.SetItems([flexSpace, _doneButton], false);
        toolbar.SizeToFit();

        _doneToolbar = toolbar;
        return _doneToolbar;
    }

    private void OnDoneClicked(object sender, EventArgs e)
    {
        VirtualView?.Completed();

        // Якщо обробник Completed сам перевів фокус на наступне поле, не ховаємо клавіатуру
        if (PlatformView?.IsFirstResponder == true)
            PlatformView.ResignFirstResponder();
    }

    private bool OnIntegerShouldChangeCharacters(UITextField textField, NSRange range, string replacementString)
    {
        if (string.IsNullOrEmpty(replacementString))
            return true;

        foreach (char c in replacementString)
        {
            if (c is < '0' or > '9')
                return false;
        }

        if (VirtualView is CustomEntry entry && entry.MaxLength >= 0 && entry.MaxLength < int.MaxValue)
        {
            int currentLen = textField.Text?.Length ?? 0;
            int newLen = currentLen - (int)range.Length + replacementString.Length;
            if (newLen > entry.MaxLength)
                return false;
        }

        return true;
    }

    private bool OnDecimalShouldChangeCharacters(UITextField textField, NSRange range, string replacementString)
    {
        if (string.IsNullOrEmpty(replacementString))
            return true;

        string current = textField.Text ?? string.Empty;
        int loc = Math.Clamp((int)range.Location, 0, current.Length);
        int len = Math.Clamp((int)range.Length, 0, current.Length - loc);

        string before = current.Substring(0, loc);
        string after = current.Substring(loc + len);
        bool hasSeparator = before.Contains('.') || after.Contains('.') || before.Contains(',') || after.Contains(',');

        var sb = new StringBuilder(replacementString.Length);
        foreach (char c in replacementString)
        {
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
                }
            }
        }

        string normalized = sb.ToString();
        if (normalized.Length == 0)
            return false;

        if (VirtualView is CustomEntry entry && entry.MaxLength >= 0 && entry.MaxLength < int.MaxValue)
        {
            if (before.Length + normalized.Length + after.Length > entry.MaxLength)
                return false;
        }

        if (normalized == replacementString)
            return true;

        textField.Text = before + normalized + after;

        var newPosition = textField.GetPosition(textField.BeginningOfDocument, loc + normalized.Length);
        if (newPosition != null)
            textField.SelectedTextRange = textField.GetTextRange(newPosition, newPosition);

        textField.SendActionForControlEvents(UIControlEvent.EditingChanged);
        return false;
    }
}
#endif
