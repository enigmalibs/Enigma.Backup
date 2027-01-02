using System;
using System.Collections.Generic;
using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.Backup.Desktop.ViewModels;
using Enigma.Icons.Avalonia;
using Enigma.Icons.Phosphor;

namespace Enigma.Backup.Desktop.Views;

/// <summary>The application's only real window.</summary>
/// <remarks>
/// The code-behind holds exactly what a view model cannot: the rail and its items, which are controls; the
/// place of the dialogs in the shell; dropped files, which arrive as platform storage items and leave as plain
/// paths; and the first read of the profile store, which waits until the window is on screen.
/// </remarks>
public partial class MainWindow : ShellWindow
{
    /// <summary>The template part the shell shows its own dialog host in.</summary>
    private const string DialogHostPart = "PART_DialogHost";

    /// <summary>The room the shell keeps for the window's shadow, on each side, where it draws one: on Linux.</summary>
    private const double ShadowRoom = 40;

    /// <summary>Every rail item, by the page it shows.</summary>
    private readonly Dictionary<AppPage, NavigationItem> _items = [];

    /// <summary>The title bar's icon, which is taken out of the bar rather than hidden: a hidden one keeps its room.</summary>
    private readonly object? _icon;

    private MainWindowViewModel? _viewModel;

    // Parameterless constructor for the XAML previewer/designer.
    public MainWindow()
    {
        InitializeComponent();

        if (OperatingSystem.IsLinux())
        {
            // The shadow is part of the window there, and the smallest size counts it: without this, the pages
            // would get 80 less than they need, each way.
            MinWidth += 2 * ShadowRoom;
            MinHeight += 2 * ShadowRoom;
        }

        _icon = TitleBarIcon;

        // Its side and how it draws its entries are settings: ShowShellSettings.
        NavigationView? rail = null;
        this.AddNavigationBar(bar => rail = bar.View);
        Rail = rail!;

        // The pages in the rail's order, and the app's own page at its foot.
        Rail.Items =
        [
            Item(AppPage.Backup, "Backup", PhosphorIcon.Archive),
            Item(AppPage.VerifyRestore, "Verify & Restore", PhosphorIcon.ClockCounterClockwise),
            Item(AppPage.Profiles, "Profiles", PhosphorIcon.FileText),
        ];
        Rail.FooterItems = [Item(AppPage.Settings, "Settings", PhosphorIcon.Gear)];
        Rail.PropertyChanged += OnRailPropertyChanged;

        // Every question the app asks, one at a time. Set here because the service does not reset them between
        // dialogs: the bounds have to suit the widest question (the restore conflict) and let the tallest one
        // scroll inside the card.
        DialogHost.DialogMinWidth = 420;
        DialogHost.DialogMaxWidth = 680;
        DialogHost.DialogMaxHeight = 560;

        // The shell disables the title bar's items under its own dialog host, and knows nothing of these two:
        // Settings would change the page behind an open dialog.
        Dialogs.IsAnyOpenChanged += (_, _) => Buttons.IsEnabled = !Dialogs.IsAnyOpen;

        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DropEvent, OnDrop);
    }

    /// <summary>Creates the window around its view model.</summary>
    /// <param name="viewModel">The window's state and actions, resolved from the container.</param>
    public MainWindow(MainWindowViewModel viewModel)
        : this()
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        DataContext = viewModel;
    }

    /// <summary>The dialogs that show a profile or a run, under the questions.</summary>
    internal WindowDialogs Dialogs { get; } = new();

    /// <summary>The navigation bar: the pages, and the app's own at its foot.</summary>
    private NavigationView Rail { get; }

    /// <inheritdoc />
    /// <remarks>
    /// The dialogs go in the shell's own layer, just under its dialog host. In the window's content they would
    /// leave the rail uncovered, and in use, beside an open dialog.
    /// </remarks>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        // A template can be applied more than once, and a control has one parent.
        if (Dialogs.Parent is Panel previous)
        {
            previous.Children.Remove(Dialogs);
        }

        if (e.NameScope.Find<ContentPresenter>(DialogHostPart) is not { Parent: Panel layer } questions)
        {
            throw new InvalidOperationException($"The shell's template has no {DialogHostPart} in a panel.");
        }

        layer.Children.Insert(layer.Children.IndexOf(questions), Dialogs);
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel.SettingsPage.Shell.PropertyChanged -= OnShellSettingsPropertyChanged;
        }

        _viewModel = DataContext as MainWindowViewModel;

        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            _viewModel.SettingsPage.Shell.PropertyChanged += OnShellSettingsPropertyChanged;
            ShowShellSettings(_viewModel.SettingsPage.Shell);
            ShowCurrentPageOnRail();
        }
    }

    /// <inheritdoc />
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        // Reading the store is deferred to here so a slow disk cannot hold up the window appearing.
        if (_viewModel?.ProfilesPage.RefreshProfilesCommand is { } refresh && refresh.CanExecute(null))
        {
            refresh.Execute(null);
        }
    }

    private NavigationItem Item(AppPage page, string header, PhosphorIcon icon)
    {
        NavigationItem item = new()
        {
            Header = header,
            IconData = PhosphorIconSet.Instance.GetGlyph(icon, PhosphorWeight.Regular).ToGeometry(),
        };

        // The rail shows the name as a tooltip only, which a screen reader does not take for a name.
        AutomationProperties.SetName(item, header);

        _items[page] = item;

        return item;
    }

    private void OnRailPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        // The rail drops its selection while it rebuilds its lists; a page is always shown, so a null
        // — or an item that is not ours — is not a choice and is ignored.
        if (e.Property != NavigationView.SelectedItemProperty || _viewModel is null || Rail.SelectedItem is not NavigationItem selected)
        {
            return;
        }

        foreach ((AppPage page, NavigationItem item) in _items)
        {
            if (ReferenceEquals(item, selected))
            {
                _viewModel.CurrentPage = page;

                return;
            }
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.CurrentPage))
        {
            ShowCurrentPageOnRail();
        }
    }

    private void OnShellSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is ShellSettingsViewModel settings)
        {
            ShowShellSettings(settings);
        }
    }

    /// <summary>Gives the window the look that was chosen. The title bar's buttons bind to theirs themselves.</summary>
    private void ShowShellSettings(ShellSettingsViewModel settings)
    {
        NavigationBarPlacement = ShellLook.PlacementFor(settings.SelectedSide.Value);
        Rail.DisplayMode = ShellLook.DisplayModeFor(settings.SelectedDisplay.Value);
        TitleBarIcon = settings.ShowIcon ? _icon : null;
        IsTitleVisible = settings.ShowTitle;

        // Without effect where the system draws the frame, which is everywhere but on Linux.
        CornerRadius = new CornerRadius(settings.AppliedCornerRadius);
    }

    private void ShowCurrentPageOnRail()
    {
        if (_viewModel is not null && _items.TryGetValue(_viewModel.CurrentPage, out NavigationItem? item))
        {
            Rail.SelectedItem = item;
        }
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = _viewModel is { CanAcceptDrop: true } && e.DataTransfer.Contains(DataFormat.File)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDrop(object? sender, DragEventArgs e)
    {
        e.Handled = true;

        if (_viewModel is not { CanAcceptDrop: true } viewModel || e.DataTransfer.TryGetFiles() is not IEnumerable<IStorageItem> items)
        {
            return;
        }

        // A location without a local path is not something a backup could read, so it is dropped.
        List<string> paths = [];
        foreach (IStorageItem item in items)
        {
            if (item.TryGetLocalPath() is string path)
            {
                paths.Add(path);
            }
        }

        if (paths.Count > 0)
        {
            viewModel.AddDroppedInputs(paths);
        }
    }
}
