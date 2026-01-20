using System;
using System.Windows;
using System.Windows.Threading;
using ExpressBooks.Shared.UI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ExpressBooks.AccountantApp
{
    /// <summary>
    /// Application entry point for AccountantApp. Handles startup and global error handling.
    /// </summary>
    public partial class App : Application
    {
        private IHost? _host;

        protected override void OnStartup(StartupEventArgs e)
        {
            // Global exception handlers
            this.DispatcherUnhandledException += App_DispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;

            // Build DI host using shared helper
            _host = AppHost.Build(services =>
            {
                services.AddSingleton<MainWindow>();
            });

            _host.Start();

            // normal startup

            // Resolve and show main window
            var window = _host.Services.GetRequiredService<MainWindow>();
            MainWindow = window;

            // Show onboarding dialog on first run or if no companies exist
            window.Show();
            if (window.CompaniesVM.Companies.Count == 0)
            {
                var onboarding = new ExpressBooks.Shared.UI.OnboardingDialog();
                if (onboarding.ShowDialog() == true)
                {
                    // Add new company and update info from onboarding
                    window.CompaniesVM.AddCompany(onboarding.CompanyName);
                    if (window.CompaniesVM.SelectedCompany != null)
                    {
                        window.CompaniesVM.SelectedCompany.Name = onboarding.CompanyName;
                        window.CompaniesVM.SelectedCompany.OwnerName = onboarding.OwnerName;
                        window.CompaniesVM.SelectedCompany.BusinessType = onboarding.BusinessType;
                        // Optionally: handle onboarding.LicenseKey
                    }
                }
            }

            // Run debug checks to print DB counts and capture screenshots
            try { window.RunDebugChecks(); } catch (Exception ex) { Console.WriteLine($"[DEBUG] RunDebugChecks failed: {ex}"); }

            base.OnStartup(e);
        }

        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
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
            try
            {
                var logPath = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "error.log");
                var msg = $"[{DateTime.UtcNow:o}] {source}: {ex}\n";
                System.IO.File.AppendAllText(logPath, msg);
            }
            catch
            {
                // swallow logging errors to avoid recursive failures
            }
        }

        // Smoke test logic moved to tools/smoke-views for CI and automation.
    }
}