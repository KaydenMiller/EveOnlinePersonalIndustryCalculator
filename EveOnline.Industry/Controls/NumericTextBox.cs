using System;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace EveOnline.Industry.Controls;

public class NumericTextBox : TextBox
{
    protected override Type StyleKeyOverride => typeof(TextBox);

    public static readonly StyledProperty<bool> AllowDecimalProperty =
        AvaloniaProperty.Register<NumericTextBox, bool>(nameof(AllowDecimal), defaultValue: true);

    public static readonly StyledProperty<decimal?> NumericValueProperty =
        AvaloniaProperty.Register<NumericTextBox, decimal?>(nameof(NumericValue), defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    public bool AllowDecimal
    {
        get => GetValue(AllowDecimalProperty);
        set => SetValue(AllowDecimalProperty, value);
    }

    public decimal? NumericValue
    {
        get => GetValue(NumericValueProperty);
        set => SetValue(NumericValueProperty, value);
    }

    private bool _isFormatting;
    private bool _isInTextInput;

    protected override void OnTextInput(TextInputEventArgs e)
    {
        if (_isFormatting) { base.OnTextInput(e); return; }

        var input = e.Text;
        if (string.IsNullOrEmpty(input)) { base.OnTextInput(e); return; }

        // Allow only digits, decimal point (if enabled), and minus sign at position 0
        foreach (var ch in input)
        {
            if (char.IsDigit(ch)) continue;
            if (ch == '.' && AllowDecimal) continue;
            if (ch == ',' ) continue; // will be stripped
            e.Handled = true;
            return;
        }

        // Suppress FormatText during base call — the base class may overwrite
        // our changes before it finishes updating its internal state.
        _isInTextInput = true;
        base.OnTextInput(e);
        _isInTextInput = false;

        // Now reformat after the base class is done
        FormatText();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Back || e.Key == Key.Delete)
        {
            var text = Text;
            var caret = CaretIndex;

            if (text is not null && caret > 0 && e.Key == Key.Back)
            {
                // If the character before caret is a comma, skip over it and delete the digit before
                if (caret <= text.Length && text[caret - 1] == ',')
                {
                    if (caret >= 2)
                    {
                        _isFormatting = true;
                        Text = text.Remove(caret - 2, 2);
                        CaretIndex = caret - 2;
                        _isFormatting = false;
                        FormatText();
                        e.Handled = true;
                        return;
                    }
                }
            }

            if (text is not null && e.Key == Key.Delete && caret < text.Length)
            {
                // If the character at caret is a comma, skip over it and delete the next digit
                if (text[caret] == ',')
                {
                    if (caret + 1 < text.Length)
                    {
                        _isFormatting = true;
                        Text = text.Remove(caret, 2);
                        CaretIndex = caret;
                        _isFormatting = false;
                        FormatText();
                        e.Handled = true;
                        return;
                    }
                }
            }
        }

        base.OnKeyDown(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == TextProperty && !_isFormatting && !_isInTextInput)
        {
            // When Text is set externally (e.g. from binding), format it
            FormatText();
        }
    }

    private void FormatText()
    {
        var text = Text;
        if (string.IsNullOrWhiteSpace(text)) return;

        // Strip existing commas for parsing
        var raw = text.Replace(",", "");
        if (string.IsNullOrEmpty(raw) || raw == "." || raw == "-") return;

        // Count digits left of caret before formatting
        var caretBefore = CaretIndex;
        var digitsBeforeCaret = 0;
        var dotBeforeCaret = false;
        for (int i = 0; i < Math.Min(caretBefore, text.Length); i++)
        {
            if (char.IsDigit(text[i])) digitsBeforeCaret++;
            if (text[i] == '.') dotBeforeCaret = true;
        }

        string formatted;
        if (AllowDecimal && raw.Contains('.'))
        {
            // Has decimal part — split and format integer part only
            var parts = raw.Split('.', 2);
            if (long.TryParse(parts[0].Length == 0 ? "0" : parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var intPart))
            {
                var intFormatted = intPart.ToString("N0", CultureInfo.InvariantCulture);
                formatted = intFormatted + "." + parts[1];
            }
            else
            {
                return; // can't parse, leave as-is
            }
        }
        else
        {
            if (long.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var num))
            {
                formatted = num.ToString("N0", CultureInfo.InvariantCulture);
            }
            else
            {
                return; // can't parse, leave as-is
            }
        }

        if (formatted == text) return;

        _isFormatting = true;
        Text = formatted;

        // Restore caret: walk formatted string counting digits, place caret at same digit count
        var newCaret = 0;
        var counted = 0;
        for (int i = 0; i < formatted.Length; i++)
        {
            if (counted >= digitsBeforeCaret && (!dotBeforeCaret || formatted[i] == '.'))
            {
                newCaret = i;
                break;
            }
            if (char.IsDigit(formatted[i])) counted++;
            if (counted >= digitsBeforeCaret && !dotBeforeCaret)
            {
                newCaret = i + 1;
                break;
            }
        }
        if (counted < digitsBeforeCaret) newCaret = formatted.Length;

        CaretIndex = Math.Min(newCaret, formatted.Length);
        _isFormatting = false;

        // Update NumericValue
        var stripped = formatted.Replace(",", "");
        if (decimal.TryParse(stripped, CultureInfo.InvariantCulture, out var val))
            NumericValue = val;
        else
            NumericValue = null;
    }
}
