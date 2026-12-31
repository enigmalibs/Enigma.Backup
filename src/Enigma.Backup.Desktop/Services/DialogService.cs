using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Backup.Core.Errors;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Core.Restoring;
using Enigma.Backup.Desktop.ViewModels;
using Enigma.Backup.Desktop.Views;
using Enigma.Icons.Phosphor;
using Microsoft.Extensions.Logging;

namespace Enigma.Backup.Desktop.Services;

/// <summary>The <see cref="IDialogService"/> that asks in the window, through the library's dialog host.</summary>
/// <remarks>
/// <para>
/// Every question follows the same shape: build the dialog's view model, raise the app's one
/// <c>ContentDialog</c> host around a <see cref="UserControl"/> that shows it, and read the answer
/// back off the view model once the dialog closes. The answer never travels through
/// <see cref="DialogResult"/>, so it stays strongly typed and a dismissal is not a special case —
/// <see cref="DialogResult.None"/> from Escape or a click on the scrim leaves the view model holding
/// whatever it decided a dismissal means, which for both decision dialogs is Abort.
/// </para>
/// <para>
/// The core asks its questions from whatever thread its pipeline is on, so every dialog is raised
/// through <see cref="IUiDispatcher"/>; callers never have to know where they are.
/// </para>
/// <para>
/// There is one host for the whole app, and showing a dialog on it replaces whatever it held. So the
/// dialogs take turns (<see cref="DialogTurns"/>): one asked for while another is open waits for it to
/// close. Nothing in the workflow asks two questions at once; the safety net's dialog is what can arrive
/// in the middle of one, and it must wait rather than take the question's place.
/// </para>
/// <para>
/// This is one of the two places allowed to name the control library's services — the view models
/// see only <see cref="IDialogService"/>, which is what keeps them testable without a UI.
/// </para>
/// </remarks>
public sealed class DialogService : IDialogService
{
    private readonly DialogTurns _turns = new();
    private readonly IContentDialogService _dialogs;
    private readonly IUiDispatcher _dispatcher;
    private readonly IFilePicker _filePicker;
    private readonly ILogger<DialogService> _logger;

    /// <summary>Creates a dialog service.</summary>
    /// <param name="dialogs">The library's dialog host, registered by <see cref="App"/> at startup.</param>
    /// <param name="dispatcher">Marshals every dialog onto the UI thread.</param>
    /// <param name="filePicker">
    /// The folder picker the pattern prompt puts behind its Choose button — held here because this is
    /// where each dialog's view model is built.
    /// </param>
    /// <param name="logger">Records what a dialog could not do.</param>
    public DialogService(IContentDialogService dialogs, IUiDispatcher dispatcher, IFilePicker filePicker, ILogger<DialogService> logger)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(filePicker);
        ArgumentNullException.ThrowIfNull(logger);

        _dialogs = dialogs;
        _dispatcher = dispatcher;
        _filePicker = filePicker;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<string?> RequestPasswordAsync(PasswordPurpose purpose, string subject, CancellationToken cancellationToken = default) =>
        ShowAsync(
            new PasswordDialogViewModel(purpose, subject),
            static viewModel => new PasswordDialog(viewModel),
            static (viewModel, dialog) =>
            {
                dialog.Title = viewModel.Title;
                dialog.IconData = ThemeAssets.Glyph(PhosphorIcon.LockKey);
                dialog.PrimaryButtonText = "OK";
                dialog.PrimaryButtonCommand = viewModel.AcceptCommand;
                dialog.CloseButtonText = "Cancel";
                dialog.CloseButtonCommand = viewModel.CancelCommand;
                dialog.DefaultButton = DefaultButton.Primary;
            },
            static viewModel =>
            {
                string? password = viewModel.Result;

                // The host keeps its content until the next dialog replaces it, so the box would
                // otherwise hold the plaintext in the visual tree for as long as the app runs. Its
                // text is bound, so clearing the view model clears it. Passwords stay parameters.
                viewModel.Password = string.Empty;
                viewModel.Confirmation = string.Empty;

                return password;
            },
            cancellationToken);

    /// <inheritdoc />
    public Task<string?> RequestProfileNameAsync(ProfileNameRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return ShowAsync(
            new ProfileNameDialogViewModel(request),
            static viewModel => new ProfileNameDialog(viewModel),
            static (viewModel, dialog) =>
            {
                dialog.Title = viewModel.Title;
                dialog.IconData = ThemeAssets.Glyph(PhosphorIcon.PencilSimple);
                dialog.PrimaryButtonText = "OK";
                dialog.PrimaryButtonCommand = viewModel.AcceptCommand;
                dialog.CloseButtonText = "Cancel";
                dialog.CloseButtonCommand = viewModel.CancelCommand;
                dialog.DefaultButton = DefaultButton.Primary;
            },
            static viewModel => viewModel.Result,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<PatternInput?> RequestPatternInputAsync(CancellationToken cancellationToken = default) =>
        ShowAsync(
            new PatternInputDialogViewModel(_filePicker),
            static viewModel => new PatternInputDialog(viewModel),
            static (viewModel, dialog) =>
            {
                dialog.Title = viewModel.Title;
                dialog.IconData = ThemeAssets.Glyph(PhosphorIcon.Asterisk);
                dialog.PrimaryButtonText = "Add";
                dialog.PrimaryButtonCommand = viewModel.AcceptCommand;
                dialog.CloseButtonText = "Cancel";
                dialog.CloseButtonCommand = viewModel.CancelCommand;
                dialog.DefaultButton = DefaultButton.Primary;
            },
            static viewModel => viewModel.Result,
            cancellationToken);

    /// <inheritdoc />
    public Task<BackupErrorDecision> RequestErrorDecisionAsync(BackupError error, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(error);

        return ShowAsync(
            new ErrorDecisionDialogViewModel(error),
            static viewModel => new ErrorDecisionDialog(viewModel),
            static (viewModel, dialog) =>
            {
                dialog.Title = viewModel.Title;
                dialog.IconData = ThemeAssets.Glyph(PhosphorIcon.Warning);
                dialog.IconBrush = ThemeAssets.Brush("EnigmaWarningBrush");
                dialog.PrimaryButtonText = "Skip";
                dialog.PrimaryButtonCommand = viewModel.SkipCommand;
                dialog.SecondaryButtonText = "Retry";
                dialog.SecondaryButtonCommand = viewModel.RetryCommand;
                dialog.CloseButtonText = "Abort the backup";
                dialog.CloseButtonCommand = viewModel.AbortCommand;
                dialog.DefaultButton = DefaultButton.Primary;
            },
            static viewModel => viewModel.Decision,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<RestoreConflictDecision> RequestConflictDecisionAsync(RestoreConflict conflict, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(conflict);

        return ShowAsync(
            new RestoreConflictDialogViewModel(conflict),
            static viewModel => new RestoreConflictDialog(viewModel),
            static (viewModel, dialog) =>
            {
                dialog.Title = "The file already exists";
                dialog.IconData = ThemeAssets.Glyph(PhosphorIcon.Warning);
                dialog.IconBrush = ThemeAssets.Brush("EnigmaWarningBrush");
                dialog.PrimaryButtonText = "Keep the file";
                dialog.PrimaryButtonCommand = viewModel.SkipCommand;
                dialog.SecondaryButtonText = "Overwrite";
                dialog.SecondaryButtonCommand = viewModel.OverwriteCommand;
                dialog.CloseButtonText = "Stop the restore";
                dialog.CloseButtonCommand = viewModel.AbortCommand;
                dialog.DefaultButton = DefaultButton.Primary;
            },
            static viewModel => viewModel.Decision,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task ShowAboutAsync(CancellationToken cancellationToken = default) =>
        await ShowAsync(
            new AboutDialogViewModel(),
            static viewModel => new AboutDialog(viewModel),
            static (_, dialog) =>
            {
                // No title and no icon: the card draws them as a column beside the content, and the
                // content already shows the app's own icon and name above everything else.
                dialog.Title = null;

                // One button, and it only dismisses: the dialog asks nothing.
                dialog.CloseButtonText = "Close";
                dialog.DefaultButton = DefaultButton.Close;
            },
            static _ => true,
            cancellationToken);

    /// <inheritdoc />
    public async Task ShowUnhandledErrorAsync(UnhandledErrorBatch errors, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(errors);

        await ShowAsync(
            new UnhandledErrorDialogViewModel(errors),
            viewModel => new UnhandledErrorDialog(viewModel, _logger),
            static (_, dialog) =>
            {
                dialog.Title = "Something went wrong";
                dialog.IconData = ThemeAssets.Glyph(PhosphorIcon.Warning);
                dialog.IconBrush = ThemeAssets.Brush("EnigmaWarningBrush");

                // One button, and it only dismisses: the app is still running, and there is nothing to
                // decide.
                dialog.CloseButtonText = "Close";
                dialog.DefaultButton = DefaultButton.Close;
            },
            static _ => true,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task ShowMessageAsync(string title, string message, MessageSeverity severity, CancellationToken cancellationToken = default) =>
        await ShowMessageAsync(new MessageDialogViewModel(title, message, severity), cancellationToken);

    /// <inheritdoc />
    public Task<bool> ConfirmAsync(string title, string message, string confirmLabel, CancellationToken cancellationToken = default) =>
        ShowMessageAsync(new MessageDialogViewModel(title, message, MessageSeverity.Warning, confirmLabel), cancellationToken);

    private Task<bool> ShowMessageAsync(MessageDialogViewModel question, CancellationToken cancellationToken) =>
        ShowAsync(
            question,
            static viewModel => new MessageDialog(viewModel),
            static (viewModel, dialog) =>
            {
                dialog.Title = viewModel.Title;
                dialog.PrimaryButtonText = viewModel.ConfirmLabel;
                dialog.PrimaryButtonCommand = viewModel.ConfirmCommand;
                dialog.DefaultButton = DefaultButton.Primary;

                // The severity is the whole difference between "here is what happened" and "this went
                // wrong", so it is what the header shows. ConfirmAsync builds its question as a
                // Warning, which is why "delete this profile?" carries the warning icon rather than
                // the information one.
                (PhosphorIcon icon, string? brushKey) = viewModel switch
                {
                    { IsError: true } => (PhosphorIcon.WarningCircle, "EnigmaErrorBrush"),
                    { IsWarning: true } => (PhosphorIcon.Warning, "EnigmaWarningBrush"),
                    _ => (PhosphorIcon.Info, null),
                };

                dialog.IconData = ThemeAssets.Glyph(icon);

                if (brushKey is not null)
                {
                    dialog.IconBrush = ThemeAssets.Brush(brushKey);
                }

                // A plain message has nothing to decline, so it gets no second button. Escape and the
                // scrim still dismiss it, which leaves Confirmed false — the cautious answer.
                if (viewModel.IsConfirmation)
                {
                    dialog.CloseButtonText = "Cancel";
                    dialog.CloseButtonCommand = viewModel.CancelCommand;
                }
            },
            static viewModel => viewModel.Confirmed,
            cancellationToken);

    /// <summary>Raises one dialog in the window and reads its answer back.</summary>
    /// <typeparam name="TViewModel">The dialog's view model.</typeparam>
    /// <typeparam name="TResult">What the answer is.</typeparam>
    /// <param name="viewModel">The view model, already built with the question.</param>
    /// <param name="createContent">Builds the control that shows it.</param>
    /// <param name="configure">
    /// Titles the dialog and maps the question's answers onto its own Primary/Secondary/Close buttons. A
    /// button is greyed out while its command cannot execute, which is how a question that validates what
    /// was typed refuses it.
    /// </param>
    /// <param name="readResult">Reads the answer once the dialog has closed.</param>
    /// <param name="cancellationToken">Closes the dialog if the run it belongs to is stopped.</param>
    private Task<TResult> ShowAsync<TViewModel, TResult>(
        TViewModel viewModel,
        Func<TViewModel, Control> createContent,
        Action<TViewModel, ContentDialog> configure,
        Func<TViewModel, TResult> readResult,
        CancellationToken cancellationToken)
        where TViewModel : DialogViewModel =>
        // A run stopped before its question could be asked gets the view model's own default, which for
        // every decision dialog is the cautious answer.
        _dispatcher.InvokeAsync(() => _turns.TakeAsync(
            () => ShowOnHostAsync(viewModel, createContent, configure, readResult, cancellationToken),
            () => readResult(viewModel),
            cancellationToken));

    /// <summary>Raises one dialog on the host, which the caller holds the turn for, and reads its answer back.</summary>
    /// <typeparam name="TViewModel">The dialog's view model.</typeparam>
    /// <typeparam name="TResult">What the answer is.</typeparam>
    /// <param name="viewModel">The view model, already built with the question.</param>
    /// <param name="createContent">Builds the control that shows it.</param>
    /// <param name="configure">Titles the dialog and maps the question's answers onto its buttons.</param>
    /// <param name="readResult">Reads the answer once the dialog has closed.</param>
    /// <param name="cancellationToken">Closes the dialog if the run it belongs to is stopped.</param>
    private async Task<TResult> ShowOnHostAsync<TViewModel, TResult>(
        TViewModel viewModel,
        Func<TViewModel, Control> createContent,
        Action<TViewModel, ContentDialog> configure,
        Func<TViewModel, TResult> readResult,
        CancellationToken cancellationToken)
        where TViewModel : DialogViewModel
    {
        bool closed = false;

        void HideIfOpen()
        {
            if (!closed)
            {
                _dialogs.HideAsync().ReportFault();
            }
        }

        // Enter, which the content binds, is the answer that needs this: a button closes the dialog itself,
        // right after running its command. That command asks to close as well, so this waits until the
        // button is done and finds the dialog closed. Closing it from inside the command could let the next
        // dialog open before the button's own close, which would then close that one instead.
        void OnCloseRequested(object? sender, EventArgs e) => Dispatcher.UIThread.Post(HideIfOpen);

        viewModel.CloseRequested += OnCloseRequested;

        // A run stopped while its question is on screen takes the question with it. The callback
        // is posted, so it is guarded on `closed` as well: there is one dialog host for the whole
        // app, and a late registration would otherwise close whatever had been asked since.
        await using CancellationTokenRegistration registration = cancellationToken.Register(
            () => _dispatcher.Post(HideIfOpen));

        try
        {
            await _dialogs.ShowAsync(dialog =>
            {
                dialog.Content = createContent(viewModel);
                configure(viewModel, dialog);
            });
        }
        finally
        {
            closed = true;
            viewModel.CloseRequested -= OnCloseRequested;
        }

        return readResult(viewModel);
    }
}
