using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Backup.Desktop.Services;

/// <summary>Hands a folder over to the desktop's file manager.</summary>
/// <remarks>
/// <para>
/// The seam exists because opening a folder is the platform's job, not this app's, and the only API
/// for it is an Avalonia one hanging off the window — which no view model may name. Behind this
/// interface the Settings page can say "open my folder" and a headless test can watch it being said.
/// </para>
/// <para>
/// The call does not report whether the platform obliged. There is nothing useful to say when a desktop
/// has no file manager registered, and nothing this app could do about it either; the implementation
/// logs what happened and the user sees the same thing they would see from any other launcher — their
/// file manager, or nothing. What must never happen is an exception travelling out of a button.
/// </para>
/// </remarks>
public interface IShellLauncher
{
    /// <summary>Shows a folder in the desktop's file manager, making it first if it is not there.</summary>
    /// <remarks>
    /// A fresh install has none of the app's folders yet, and "show me where my files go" is a reasonable
    /// thing to ask before there are any.
    /// </remarks>
    /// <param name="path">The folder.</param>
    /// <param name="cancellationToken">Gives up before the desktop is asked; once it has been, the folder opens.</param>
    Task OpenFolderAsync(string path, CancellationToken cancellationToken = default);
}
