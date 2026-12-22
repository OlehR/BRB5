using BRB6.View;
using Microsoft.Maui;
using Microsoft.Maui.Handlers;

namespace BRB6.Handlers;

public partial class CustomEntryHandler : EntryHandler
{
    public static new IPropertyMapper<IEntry, IEntryHandler> Mapper =
        new PropertyMapper<IEntry, IEntryHandler>(EntryHandler.Mapper)
        {
            [nameof(CustomEntry.InputType)] = MapCustomInputType,
            [nameof(CustomEntry.SelectAllOnFocus)] = MapSelectAllOnFocus,
            [nameof(IEntry.Keyboard)] = MapCustomKeyboard,
            [nameof(IEntry.MaxLength)] = MapCustomMaxLength,
            [nameof(IEntry.IsPassword)] = MapCustomIsPassword,
            [nameof(IEntry.IsTextPredictionEnabled)] = MapCustomIsTextPredictionEnabled,
            [nameof(IEntry.IsSpellCheckEnabled)] = MapCustomIsSpellCheckEnabled,
            [nameof(IEntry.IsReadOnly)] = MapCustomIsReadOnly,
            [nameof(IEntry.ReturnType)] = MapCustomReturnType,
        };

    public static new CommandMapper<IEntry, IEntryHandler> CommandMapper =
        new(EntryHandler.CommandMapper)
        {
            [nameof(IView.Focus)] = MapCustomFocus,
        };

    public CustomEntryHandler() : base(Mapper, CommandMapper) { }

    public CustomEntryHandler(IPropertyMapper mapper) : base(mapper ?? Mapper, CommandMapper) { }

    private static void MapCustomFocus(IEntryHandler handler, IEntry entry, object args)
    {
        if (handler is CustomEntryHandler customHandler && customHandler.TryHandleCustomFocus(args))
            return;

        ViewHandler.MapFocus(handler, entry, args);
    }

    private static void MapCustomInputType(IEntryHandler handler, IEntry entry)
    {
        if (entry is CustomEntry ce && ce.InputType == eEntryInputType.Text)
        {
            EntryHandler.MapIsPassword(handler, entry);
            EntryHandler.MapKeyboard(handler, entry);
        }

        (handler as CustomEntryHandler)?.ApplyInputConfiguration();
    }

    private static void MapSelectAllOnFocus(IEntryHandler handler, IEntry entry)
    {
        (handler as CustomEntryHandler)?.ApplyInputConfiguration();
    }

    private static void MapCustomKeyboard(IEntryHandler handler, IEntry entry)
    {
        if (entry is not CustomEntry ce || ce.InputType is eEntryInputType.Legacy or eEntryInputType.Text)
            EntryHandler.MapKeyboard(handler, entry);

        (handler as CustomEntryHandler)?.ApplyInputConfiguration();
    }

    private static void MapCustomMaxLength(IEntryHandler handler, IEntry entry)
    {
        EntryHandler.MapMaxLength(handler, entry);
        (handler as CustomEntryHandler)?.ApplyInputConfiguration();
    }

    private static void MapCustomIsPassword(IEntryHandler handler, IEntry entry)
    {
        if (entry is not CustomEntry ce || ce.InputType is eEntryInputType.Legacy or eEntryInputType.Text)
            EntryHandler.MapIsPassword(handler, entry);

        (handler as CustomEntryHandler)?.ApplyInputConfiguration();
    }

    private static void MapCustomIsTextPredictionEnabled(IEntryHandler handler, IEntry entry)
    {
        if (entry is not CustomEntry ce || ce.InputType is eEntryInputType.Legacy or eEntryInputType.Text)
            EntryHandler.MapIsTextPredictionEnabled(handler, entry);

        (handler as CustomEntryHandler)?.ApplyInputConfiguration();
    }

    private static void MapCustomIsSpellCheckEnabled(IEntryHandler handler, IEntry entry)
    {
        if (entry is not CustomEntry ce || ce.InputType is eEntryInputType.Legacy or eEntryInputType.Text)
            EntryHandler.MapIsSpellCheckEnabled(handler, entry);

        (handler as CustomEntryHandler)?.ApplyInputConfiguration();
    }

    private static void MapCustomIsReadOnly(IEntryHandler handler, IEntry entry)
    {
        EntryHandler.MapIsReadOnly(handler, entry);
        (handler as CustomEntryHandler)?.ApplyInputConfiguration();
    }

    private static void MapCustomReturnType(IEntryHandler handler, IEntry entry)
    {
        if (entry is not CustomEntry ce || ce.InputType is eEntryInputType.Legacy or eEntryInputType.Text)
            EntryHandler.MapReturnType(handler, entry);

        (handler as CustomEntryHandler)?.ApplyInputConfiguration();
    }

    public void FocusForInput()
        => FocusForInputNative();

    public void FocusSelectAllWithoutKeyboard()
        => FocusSelectAllWithoutKeyboardNative();

    partial void ApplyInputConfiguration();

    partial void FocusForInputNative();

    partial void FocusSelectAllWithoutKeyboardNative();

    private partial bool TryHandleCustomFocus(object args);
}
