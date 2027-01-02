using System.Globalization;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Enigma.Avalonia.Desktop.Controls.Editors;

namespace Enigma.Backup.Desktop.Views.Pages;

/// <summary>The Settings page: the theme, the window's look, the check after a backup, the storage folder, and About.</summary>
/// <remarks>
/// The corner radius is written on Enter and when its field is left. The editor has a new value at every
/// keystroke, and the 4 on the way to 40 is not what was asked for.
/// </remarks>
public partial class SettingsPage : UserControl
{
    public SettingsPage()
    {
        InitializeComponent();

        CornerRadiusEditor.LostFocus += (_, _) => WriteCornerRadius();
        CornerRadiusEditor.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                WriteCornerRadius();
            }
        };
    }

    private void WriteCornerRadius()
    {
        // The value is then the last one that could be read, such as the 3 of "3x". The editor says what is wrong.
        if (CornerRadiusEditor.Text is { Length: > 0 } text && !int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
        {
            return;
        }

        BindingOperations.GetBindingExpressionBase(CornerRadiusEditor, IntEditor.ValueProperty)?.UpdateSource();
    }
}
