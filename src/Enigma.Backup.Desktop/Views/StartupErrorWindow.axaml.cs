using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Backup.Desktop.Services;
using Enigma.Backup.Desktop.ViewModels;
using Enigma.Icons.Avalonia;
using Enigma.Icons.Phosphor;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Enigma.Backup.Desktop.Views;

/// <summary>The window shown when the start fails before the main window could open.</summary>
/// <remarks>
/// <para>
/// At that point there is no container to ask for <see cref="Services.IDialogService"/> — building it may
/// be what failed — so this window raises the safety net's dialog on its own host, configured as
/// <see cref="Services.DialogService"/> configures it. Closing the dialog closes the window, and with it
/// the app: it is the only window there is.
/// </para>
/// <para>
/// A failure in here has nowhere left to go but the log: the window closes then too, rather than stay open
/// with nothing in it.
/// </para>
/// </remarks>
public partial class StartupErrorWindow : Window
{
    private readonly UnhandledErrorDialogViewModel? _viewModel;
    private readonly ILogger _logger = NullLogger.Instance;

    // Parameterless constructor for the XAML previewer/designer.
    public StartupErrorWindow()
    {
        InitializeComponent();
    }

    /// <summary>Creates the window for a failed start.</summary>
    /// <param name="exception">What failed.</param>
    /// <param name="logger">Records a failure of this window's own.</param>
    public StartupErrorWindow(Exception exception, ILogger logger)
        : this()
    {
        ArgumentNullException.ThrowIfNull(exception);
        ArgumentNullException.ThrowIfNull(logger);

        _logger = logger;
        _viewModel = UnhandledErrorDialogViewModel.ForStartupFailure(exception);
    }

    /// <inheritdoc />
    protected override async void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        if (_viewModel is { } viewModel)
        {
            await ShowFailureAsync(viewModel);
        }
    }

    private async Task ShowFailureAsync(UnhandledErrorDialogViewModel viewModel)
    {
        try
        {
            ContentDialog host = HostDialog;

            // Enter is the content's key binding; it asks to close, and here closing is the host's job.
            viewModel.CloseRequested += (_, _) => host.HideAsync().ReportFault();

            host.Title = "Something went wrong";
            host.Content = new UnhandledErrorDialog(viewModel, _logger);
            host.IconData = PhosphorIconSet.Instance.GetGlyph(PhosphorIcon.Warning, PhosphorWeight.Regular).ToGeometry();

            if (Application.Current?.TryFindResource("EnigmaWarningBrush", out object? brush) == true && brush is IBrush warning)
            {
                host.IconBrush = warning;
            }

            host.CloseButtonText = "Close";
            host.DefaultButton = DefaultButton.Close;

            await host.ShowAsync();
        }
        catch (Exception exception)
        {
            _logger.LogCritical(exception, "The failed start could not be shown.");
        }

        Close();
    }
}
