using System;
using System.Windows;
using ExpressBooks.Shared.UI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ExpressBooks.ClientApp
{
    /// <summary>
    /// Application entry point for ClientApp. Handles startup and global error handling.
    /// </summary>
    public partial class App : Application
    {
        private IHost? _host;

        protected override void OnStartup(StartupEventArgs e)
        {
            // Global exception handlers
            this.DispatcherUnhandledException += App_DispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;

            // Build DI host
            _host = AppHost.Build(services =>
            {
                services.AddSingleton<MainWindow>();
            });

            _host.Start();

            // Resolve and show main window
            var window = _host.Services.GetRequiredService<MainWindow>();
            MainWindow = window;
            window.Show();

            base.OnStartup(e);
        }

        private void App_DispatcherUnhandledException(
            object sender,
            System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            LogException(e.Exception, "DispatcherUnhandledException");

            MessageBox.Show(
                $"A fatal error occurred. See error.log for details.\n\n{e.Exception.Message}",
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            e.Handled = true;
            Shutdown(-1);
        }

        private void CurrentDomain_UnhandledException(object? sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
                LogException(ex, "CurrentDomain_UnhandledException");

            MessageBox.Show(
                "A fatal error occurred. See error.log for details.",
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown(-1);
        }

        private void LogException(Exception ex, string source)
        {
            // TODO: Implement logging to error.log
        }
    }
}