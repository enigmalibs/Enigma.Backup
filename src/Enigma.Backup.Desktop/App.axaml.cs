using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Backup.Core.Hosting;
using Enigma.Backup.Desktop.Hosting;
using Enigma.Backup.Desktop.Logging;
using Enigma.Backup.Desktop.Services;
using Enigma.Backup.Desktop.Settings;
using Enigma.Backup.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Enigma.Backup.Desktop;

public partial class App : Application
{
    private IHost? _host;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        // The dispatcher exists from here on, and a command that throws reaches it: hooked before
        // anything else this method does, so nothing it does can fail unseen.
        UnhandledExceptionHooks.InstallDispatcher();

        try
        {
            Compose();
        }
        catch (Exception exception) when (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // The start failed before the main window could be shown. It is said in the same dialog
            // every other unexpected error uses, on a window of its own — there is no main window to
            // put it on — and closing that window ends the app. The safety net is not attached yet, so
            // the hooks trace the report and keep it; the window shows it itself.
            UnhandledExceptionHooks.Report(exception, UnhandledErrorSource.Startup);

            // Written here, because the host whose logging would have done it may be what failed.
            ILogger log = CreateLogFile().CreateLogger(typeof(App).FullName ?? nameof(App));
            log.LogCritical(exception, "The app could not start.");

            IHost? host = _host;
            _host = null;
            host?.Dispose();

            desktop.MainWindow = new StartupErrorWindow(exception, log);
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>The app's log file. It holds nothing open, so more than one of these can write to it.</summary>
    private static RollingFileLoggerProvider CreateLogFile() => new(RollingFileLoggerProvider.DefaultDirectory, TimeProvider.System);

    /// <summary>Builds and starts the host, wires the main window to it, and shows it.</summary>
    private void Compose()
    {
        // Beside the executable, not wherever the app was started from: the default content root is the
        // working directory, whose appsettings.json would be read as this app's.
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory,
        });

        // The console and the debugger while developing; the file for an installed app, whose console
        // nobody sees. Nothing is sent anywhere.
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole();
        builder.Logging.AddDebug();
        builder.Logging.AddProvider(CreateLogFile());

        builder.Services.AddEnigmaBackupCore();
        builder.Services.AddEnigmaBackupDesktop();

        IHost host = builder.Build();
        _host = host;
        host.Start();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Resolved from the container (with its view model injected), never new'd up here.
            IServiceProvider services = host.Services;
            MainWindow window = services.GetRequiredService<MainWindow>();

            // The control library's services own no window: they are handed the host controls that
            // draw them, and the window's storage provider, once — here, and before the window is
            // shown, because each of them throws InvalidOperationException from its very first call
            // if this is skipped. The shell owns the host of the questions, and MainWindow puts the two
            // others under it.
            services.GetRequiredService<IContentDialogService>().RegisterHost(window.DialogHost);
            services.GetRequiredService<IFileDialogService>().SetStorageProvider(window.StorageProvider);
            services.GetRequiredService<IFolderDialogService>().SetStorageProvider(window.StorageProvider);

            // Ours, wired the same way and for the same reason: a launcher belongs to a window, and a
            // run dialog or a profile dialog to its host, and there is neither until this point. Resolved
            // as the concrete types, because the seams the view models see name no Avalonia type at all.
            services.GetRequiredService<ShellLauncher>().SetTopLevel(window);
            services.GetRequiredService<RunDialog>().SetHost(window.Dialogs.HostRunDialog);
            services.GetRequiredService<ProfileDialogs>().SetHost(window.Dialogs.HostProfileDialog);

            // The stored theme, applied before the window is shown so the app never opens in one
            // variant and repaints into the other. A missing or unreadable settings file leaves the
            // ThemeVariant.Default that App.axaml starts on — which is "follow the OS".
            AppSettings settings = services.GetRequiredService<IAppSettingsStore>().Load();
            services.GetRequiredService<IThemeSwitcher>().Apply(settings.Theme);

            // The safety net is attached once the window is on screen: what failed before that was
            // kept by the hooks, and is handed over here.
            IUnhandledErrorReporter reporter = services.GetRequiredService<IUnhandledErrorReporter>();
            window.Opened += (_, _) => UnhandledExceptionHooks.Attach(reporter);
            desktop.ShutdownRequested += (_, _) => reporter.ShutdownStarted();

            desktop.MainWindow = window;
            desktop.Exit += (_, _) =>
            {
                // Detached before the host stops, so a late report is traced rather than logged
                // through a logger that is shutting down.
                UnhandledExceptionHooks.Detach();
                host.StopAsync().GetAwaiter().GetResult();
                host.Dispose();
            };
        }
    }
}
