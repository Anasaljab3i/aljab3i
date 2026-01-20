using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

class Program
{
    static int Main(string[] args)
    {
        try
        {
            var root = Directory.GetCurrentDirectory();
            // locate built AccountantApp assembly
            var candidate = Path.Combine(root, "..", "..", "src", "ExpressBooks.AccountantApp", "bin", "Debug", "net8.0-windows", "ExpressBooks.AccountantApp.dll");
            candidate = Path.GetFullPath(candidate);
            if (!File.Exists(candidate))
            {
                Console.WriteLine("Assembly not found. Build the solution first.");
                return 2;
            }
            var log = Path.Combine(Directory.GetCurrentDirectory(), "smoke.log");
            if (File.Exists(log)) File.Delete(log);
            var asm = Assembly.LoadFrom(candidate);
            var types = asm.GetTypes();
            // prepare a minimal DI container and register common app types and viewmodels
            var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
            services.AddSingleton<string>(string.Empty);

            // Register any ViewModel types from the app assembly so DI resolution can provide them.
            try
            {
                var vmTypes = asm.GetTypes().Where(t => t.IsClass && !t.IsAbstract && t.Name.EndsWith("ViewModel"));
                foreach (var vt in vmTypes)
                {
                    services.AddTransient(vt);
                }
            }
            catch { }

            // If ExpressBooks.Shared.UI.CompanyContext is available in loaded assemblies, register it as a singleton placeholder type
            try
            {
                var ctxType = AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType("ExpressBooks.Shared.UI.CompanyContext"))
                    .FirstOrDefault(t => t != null);
                if (ctxType != null)
                {
                    services.AddSingleton(ctxType, Activator.CreateInstance(ctxType) ?? new object());
                }
            }
            catch { }

            var provider = services.BuildServiceProvider();

            foreach (var t in types.Where(t => !t.IsAbstract && (typeof(System.Windows.FrameworkElement).IsAssignableFrom(t) || typeof(System.Windows.Window).IsAssignableFrom(t)) && (t.Namespace?.Contains("Views") ?? false)))
            {
                try
                {
                    object? inst = null;
                    // 1) try DI resolution (helps when constructors take primitive/string parameters)
                    try
                    {
                        inst = Microsoft.Extensions.DependencyInjection.ActivatorUtilities.CreateInstance(provider, t);
                    }
                    catch
                    {
                        // 2) try parameterless Activator
                        try { inst = Activator.CreateInstance(t); }
                        catch
                        {
                            // 3) try ctor-with-default-params fallback
                            var ctors = t.GetConstructors().OrderBy(c => c.GetParameters().Length).ToArray();
                            bool created = false;
                            foreach (var ctor in ctors)
                            {
                                var ps = ctor.GetParameters();
                                var parms = new object?[ps.Length];
                                for (int i = 0; i < ps.Length; i++)
                                {
                                    var p = ps[i].ParameterType;
                                    if (p == typeof(string)) parms[i] = string.Empty;
                                    else if (p.IsValueType) parms[i] = Activator.CreateInstance(p);
                                    else parms[i] = null;
                                }
                                try { inst = ctor.Invoke(parms); created = true; break; } catch { }
                            }
                            if (!created) throw new Exception("No suitable ctor");
                        }
                    }
                    File.AppendAllText(log, $"OK: {t.FullName}\n");
                }
                catch (Exception ex)
                {
                    File.AppendAllText(log, $"ERROR: {t.FullName} => {ex}\n");
                }
            }
            Console.WriteLine($"Smoke test complete. See {log}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Fatal: {ex}");
            return 3;
        }
    }
}
