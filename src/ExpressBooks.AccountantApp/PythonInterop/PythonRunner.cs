using System;
using Python.Runtime;

namespace ExpressBooks.AccountantApp.PythonInterop
{
    /// <summary>
    /// Utility class to run Python scripts using pythonnet (Python.Runtime).
    /// </summary>
    public static class PythonRunner
    {
        public static string RunScript(string scriptPath, params string[] args)
        {
            if (!PythonEngine.IsInitialized)
            {
                PythonEngine.Initialize();
            }

            using (Py.GIL())
            {
                dynamic sys = Py.Import("sys");

                // Build argv list: [scriptPath, arg1, arg2, ...]
                var pyArgs = new PyList();
                pyArgs.Append(new PyString(scriptPath));
                foreach (var a in args)
                    pyArgs.Append(new PyString(a));

                sys.argv = pyArgs;

                dynamic runpy = Py.Import("runpy");
                dynamic result = runpy.run_path(scriptPath);

                try
                {
                    return result.ToString();
                }
                catch
                {
                    return string.Empty;
                }
            }
        }
    }
}
