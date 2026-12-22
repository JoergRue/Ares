/*
 Copyright (c) 2015 [Joerg Ruedenauer]
 
 This file is part of Ares.

 Ares is free software; you can redistribute it and/or modify
 it under the terms of the GNU General Public License as published by
 the Free Software Foundation; either version 2 of the License, or
 (at your option) any later version.

 Ares is distributed in the hope that it will be useful,
 but WITHOUT ANY WARRANTY; without even the implied warranty of
 MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 GNU General Public License for more details.

 You should have received a copy of the GNU General Public License
 along with Ares; if not, write to the Free Software
 Foundation, Inc., 51 Franklin St, Fifth Floor, Boston, MA  02110-1301  USA
 */
using System;
using System.Collections.Generic;
using Avalonia;

namespace Ares.Editor
{
    static class Program
    {
        /// <summary>
        /// Command line: [Language=xx] [project (.ares) or packed project (.apkg)]
        /// </summary>
        [STAThread]
        static int Main(string[] args)
        {
            int index = 0;
            if (args.Length > 0 && args[0].StartsWith("Language=", StringComparison.Ordinal))
            {
                var culture = new System.Globalization.CultureInfo(args[0].Substring("Language=".Length));
                System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = culture;
                System.Threading.Thread.CurrentThread.CurrentUICulture = culture;
                ++index;
            }
            ProjectName = args.Length > index ? args[index] : String.Empty;
            AppDomain.CurrentDomain.UnhandledException += new UnhandledExceptionEventHandler(CurrentDomain_UnhandledException);

            Instance = String.IsNullOrEmpty(ProjectName)
                ? Ares.Ipc.ApplicationInstance.CreateOrActivate("Ares.Editor")
                : Ares.Ipc.ApplicationInstance.CreateOrActivate("Ares.Editor", ProjectName);
            if (Instance == null)
            {
                // Another editor runs; it has been activated (and asked to open the project).
                return 0;
            }
            try
            {
                using (Ares.Playing.BassInit bassInit = new Ares.Playing.BassInit(-1, s => StartupWarnings.Add(s)))
                {
                    BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
                }
            }
            catch (Ares.Playing.BassInitException ex)
            {
                StartupError = ex.Message;
                BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
                return 1;
            }
            finally
            {
                Instance.Dispose();
            }
            return 0;
        }

        public static AppBuilder BuildAvaloniaApp()
        {
            return AppBuilder.Configure<App>()
                .UsePlatformDetect()
                // The input method (IBus, fcitx) is only needed for Chinese, Japanese, Korean and
                // Vietnamese; with it enabled, IBus on GNOME / XWayland swallows keys such as umlauts.
                .With(new X11PlatformOptions { EnableIme = null })
                .LogToTrace();
        }

        internal static String ProjectName { get; private set; }
        internal static Ares.Ipc.ApplicationInstance Instance { get; private set; }
        internal static List<String> StartupWarnings { get; } = new List<String>();
        /// <summary>If set, the sound system could not start: the app only shows this error.</summary>
        internal static String StartupError { get; private set; }

        static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception ex = (Exception)e.ExceptionObject;
            WriteExceptionTrace(ex);
        }

        internal static void WriteExceptionTrace(Exception ex)
        {
            try
            {
                String folder = System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create);
                String path = System.IO.Path.Combine(folder, "Ares_Errors.log");
                using (System.IO.StreamWriter writer = new System.IO.StreamWriter(path, true))
                {
                    writer.WriteLine(System.DateTime.Now.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    writer.WriteLine(ex.GetType().Name + ": " + ex.Message);
                    writer.WriteLine("Stack Trace:");
                    writer.WriteLine(ex.StackTrace);
                    writer.WriteLine("--------------------------------------------------");
                    writer.Flush();
                }
            }
            catch (Exception)
            {
            }
        }
    }
}
