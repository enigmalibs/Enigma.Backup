using System.Threading.Tasks;
using Enigma.Backup.Desktop.ViewModels;

namespace Enigma.Backup.Desktop.Services;

/// <summary>The large dialogs that show profiles, drawn over most of the window.</summary>
/// <remarks>
/// A seam of its own beside <see cref="IDialogService"/>, because these dialogs are places to work in rather
/// than questions: they are drawn below the questions, and can ask some.
/// </remarks>
public interface IProfileDialogs
{
    /// <summary>Asks which profile to back up, and returns once the dialog has closed.</summary>
    /// <param name="chooser">The question, which also holds the answer afterwards.</param>
    Task ChooseAsync(ProfileChooserViewModel chooser);

    /// <summary>Shows a profile's form, and returns once the form is finished: saved, or its changes discarded.</summary>
    /// <param name="form">The form, which holds the name the profile was saved under afterwards.</param>
    Task EditAsync(ProfileFormViewModel form);
}
