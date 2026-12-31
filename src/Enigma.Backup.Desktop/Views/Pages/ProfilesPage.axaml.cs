using Avalonia.Controls;
using Enigma.Backup.Desktop.ViewModels;

namespace Enigma.Backup.Desktop.Views.Pages;

/// <summary>The Profiles page: the saved profiles, and the buttons that work on the selected one.</summary>
public partial class ProfilesPage : UserControl
{
    public ProfilesPage()
    {
        InitializeComponent();

        // Enter and a double-click edit. A command's Execute does not consult its CanExecute, but Edit does
        // nothing without a selected profile.
        Browser.Activated += (_, _) => (DataContext as ProfilesPageViewModel)?.EditProfileCommand.Execute(null);
    }
}
