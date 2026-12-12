using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using Mono.Cecil;

[assembly: System.Reflection.AssemblyVersion("0.12.0")]

namespace Cinnamon
{
    // Cinnamon is retired. This last version downloads nothing: it only removes itself and the
    // patcher that older versions installed.
    [BepInPlugin("com.osqat.cinnamon", "Cinnamon", "0.12.0")]
    public class Plugin : BaseUnityPlugin
    {
        static ManualLogSource Log;
        bool _remove;

        void Awake()
        {
            Log = Logger;
        }

        void Start()
        {
            // While an installed mod still needs Cinnamon, leave everything in place: the old
            // patcher has to stay so that mod can receive the update that drops the dependency.
            var dependents = FindDependents(Paths.PluginPath);
            _remove = dependents.Count == 0;
            if (_remove)
                Log.LogInfo("Cinnamon is retired and will remove itself when the game closes.");
            else
                Log.LogWarning($"Cinnamon is retired. Still needed by: {string.Join(", ", dependents.ToArray())}. Update them and it will remove itself.");
        }

        static List<string> FindDependents(string pluginsPath)
        {
            var found = new List<string>();
            foreach (var path in Directory.GetFiles(pluginsPath, "*.dll", SearchOption.AllDirectories))
            {
                try
                {
                    using (var assembly = AssemblyDefinition.ReadAssembly(path))
                        foreach (var reference in assembly.MainModule.AssemblyReferences)
                            if (reference.Name == "Cinnamon") { found.Add(Path.GetFileName(path)); break; }
                }
                catch (BadImageFormatException) { }   // a native DLL, so not a mod
                catch (Exception) { found.Add(Path.GetFileName(path)); }   // unreadable: assume it needs us
            }
            return found;
        }

        // Mono keeps these DLLs open while the game runs, so a hidden cmd deletes them after it exits.
        void OnApplicationQuit()
        {
            if (!_remove) return;
            try
            {
                string self    = typeof(Plugin).Assembly.Location;
                string patcher = Path.Combine(Paths.PatcherPluginPath, "CinnamonPatcher.dll");
                int pid = Process.GetCurrentProcess().Id;
                string batPath = Path.Combine(Path.GetTempPath(), "CinnamonRemove.bat");

                var bat = new StringBuilder();
                bat.Append("@echo off\r\n");
                bat.Append("chcp 65001 >nul\r\n");   // so a game folder with accented letters still works
                bat.Append(":wait\r\n");
                bat.Append($"tasklist /FI \"PID eq {pid}\" /FO csv 2>nul | findstr /I \"{pid}\" >nul\r\n");
                bat.Append("if %errorlevel% equ 0 (timeout /t 1 /nobreak >nul & goto wait)\r\n");
                foreach (var file in new[] { self, patcher, patcher + ".pending", Path.Combine(Paths.BepInExRootPath, "CinnamonUpdate.log") })
                    bat.Append($"if exist \"{file}\" del /f /q \"{file}\"\r\n");
                bat.Append("del \"%~f0\"\r\n");
                File.WriteAllText(batPath, bat.ToString(), new UTF8Encoding(false));

                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c \"{batPath}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
            }
            catch (Exception ex)
            {
                Log.LogWarning($"Could not remove Cinnamon: {ex.Message}. You can delete it by hand.");
            }
        }
    }
}
