using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using MediaPlayer.App.ViewModels;
using MediaPlayer.App.Views;
using MediaPlayer.Core.Playback;

using MediaPlayer.Data;
using MediaPlayer.Data.Repositories;
using MediaPlayer.Core.Data;
using MediaPlayer.Core.Library;

namespace MediaPlayer.App
{
    public partial class App : Application
    {
        private static Mutex? _mutex;
        private const string MutexName = "Local\\MediaPlayer-SingleInstance-Mutex-76c44ae2";
        private const string PipeName = "MediaPlayer-SingleInstance-Pipe-76c44ae2";

        public static IServiceProvider? ServiceProvider { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            // 1. Single Instance Check via Mutex
            _mutex = new Mutex(true, MutexName, out bool isNewInstance);
            if (!isNewInstance)
            {
                // Send arguments to the running instance and shutdown this instance
                SendArgumentsToRunningInstance(e.Args);
                Shutdown();
                return;
            }

            // 2. Setup Logging
            ConfigureLogging();
            Log.Information("Application starting up...");

            // 3. Global Exception Handlers
            SetupExceptionHandling();

            // 4. Setup Dependency Injection
            ConfigureServices();

            // Start FolderWatcherService
            try
            {
                var watcherService = ServiceProvider?.GetRequiredService<IFolderWatcherService>();
                watcherService?.StartMonitoring();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to start FolderWatcherService.");
            }

            // 5. Start Named Pipe Server for secondary instances
            StartNamedPipeServer();

            base.OnStartup(e);

            Log.Information("Application startup complete.");
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                var watcherService = ServiceProvider?.GetService<IFolderWatcherService>();
                watcherService?.StopMonitoring();
            }
            catch
            {
                // fail safe on exit
            }

            Log.Information("Application shutting down...");
            Log.CloseAndFlush();
            _mutex?.Dispose();
            base.OnExit(e);
        }

        private void ConfigureLogging()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string logDirectory = Path.Combine(localAppData, "MediaPlayer", "Logs");
            string logPath = Path.Combine(logDirectory, "app-.log");

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.File(
                    path: logPath,
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 7,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
                .CreateLogger();
        }

        private void SetupExceptionHandling()
        {
            DispatcherUnhandledException += (s, args) =>
            {
                Log.Fatal(args.Exception, "Fatal UI Thread Exception encountered.");
                ShowCrashWindow(args.Exception);
                args.Handled = true;
                Shutdown(-1);
            };

            AppDomain.CurrentDomain.UnhandledException += (s, args) =>
            {
                if (args.ExceptionObject is Exception ex)
                {
                    Log.Fatal(ex, "Fatal AppDomain Unhandled Exception encountered.");
                    Dispatcher.Invoke(() =>
                    {
                        ShowCrashWindow(ex);
                        Shutdown(-1);
                    });
                }
            };
        }

        private void ConfigureServices()
        {
            var services = new ServiceCollection();

            // SQLite Database initialization
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string dbDir = Path.Combine(localAppData, "MediaPlayer");
            Directory.CreateDirectory(dbDir);
            string dbPath = Path.Combine(dbDir, "library.db");
            string connectionString = $"Data Source={dbPath}";

            var database = new Database(connectionString);
            database.Initialize();
            services.AddSingleton(database);

            // Register Repositories
            services.AddSingleton<IVideoRepository, VideoRepository>();
            services.AddSingleton<IAudioRepository, AudioRepository>();
            services.AddSingleton<IWatchedFolderRepository, WatchedFolderRepository>();
            services.AddSingleton<IPlaylistRepository, PlaylistRepository>();
            services.AddSingleton<IPlaylistItemRepository, PlaylistItemRepository>();
            services.AddSingleton<IPlaybackHistoryRepository, PlaybackHistoryRepository>();
            services.AddSingleton<ISettingsRepository, SettingsRepository>();

            // Register Services
            services.AddSingleton<IMetadataService, MetadataService>();
            services.AddSingleton<IThumbnailService, ThumbnailService>();
            services.AddSingleton<ILibraryScanService, LibraryScanService>();
            services.AddSingleton<IFolderWatcherService, FolderWatcherService>();
            services.AddSingleton<ISearchService, SearchService>();
            services.AddSingleton<IPlayerService, PlayerService>();

            // Register ViewModels
            services.AddSingleton<ShellViewModel>();
            services.AddSingleton<LibraryViewModel>();
            services.AddSingleton<PlayerViewModel>();
            services.AddSingleton<PlaylistViewModel>();
            services.AddSingleton<QueueViewModel>();
            services.AddSingleton<SettingsViewModel>();
            services.AddSingleton<StatisticsViewModel>();

            // Build Provider
            ServiceProvider = services.BuildServiceProvider();
        }

        private static void SendArgumentsToRunningInstance(string[] args)
        {
            try
            {
                using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
                // Connect with a 2-second timeout
                client.Connect(2000);
                using var writer = new StreamWriter(client);
                foreach (var arg in args)
                {
                    writer.WriteLine(arg);
                }
                writer.Flush();
            }
            catch (Exception ex)
            {
                // Can't log using Serilog since logger is not initialized in secondary instance yet,
                // but write to debug output
                System.Diagnostics.Debug.WriteLine($"Failed to route arguments: {ex.Message}");
            }
        }

        private void StartNamedPipeServer()
        {
            Task.Run(async () =>
            {
                while (true)
                {
                    try
                    {
                        using var server = new NamedPipeServerStream(PipeName, PipeDirection.In);
                        await server.WaitForConnectionAsync();
                        
                        using var reader = new StreamReader(server);
                        var receivedArgs = new List<string>();
                        string? line;
                        while ((line = await reader.ReadLineAsync()) != null)
                        {
                            receivedArgs.Add(line);
                        }

                        if (receivedArgs.Count > 0)
                        {
                            Dispatcher.Invoke(() =>
                            {
                                HandleRoutedArguments(receivedArgs.ToArray());
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex, "Error occurred in Single Instance Named Pipe Server.");
                        await Task.Delay(1000); // Prevent tight spin on persistent error
                    }
                }
            });
        }

        private void HandleRoutedArguments(string[] args)
        {
            Log.Information("Received arguments routed from secondary instance: {Args}", string.Join(", ", args));

            // Activate and focus the main window
            if (MainWindow != null)
            {
                if (MainWindow.WindowState == WindowState.Minimized)
                {
                    MainWindow.WindowState = WindowState.Normal;
                }
                MainWindow.Activate();
                MainWindow.Focus();
                
                // Show notification in style gallery context
                MessageBox.Show(
                    $"Secondary instance routed files to play:{Environment.NewLine}{string.Join(Environment.NewLine, args)}",
                    "Single Instance Routed Media",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }

        private void ShowCrashWindow(Exception ex)
        {
            MessageBox.Show(
                $"A critical error occurred and Windows Media Player must close.{Environment.NewLine}{Environment.NewLine}" +
                $"Error Details: {ex.Message}{Environment.NewLine}{Environment.NewLine}" +
                $"A log file has been written to your %LocalAppData%\\MediaPlayer\\Logs directory.",
                "Application Crash",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
