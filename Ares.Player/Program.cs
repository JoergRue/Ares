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

namespace Ares.Player
{
    static class Program
    {
        /// <summary>
        /// Command line: [Language=xx] [--minimized] [--udpPort=n] [--tcpPort=n] [--deviceIndex=n] [project]
        /// </summary>
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length > 0 && args[0].StartsWith("Language=", StringComparison.Ordinal))
            {
                var culture = new System.Globalization.CultureInfo(args[0].Substring("Language=".Length));
                System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = culture;
                System.Threading.Thread.CurrentThread.CurrentUICulture = culture;
            }
            Arguments = PlayerArguments.Parse(args);

            Instance = String.IsNullOrEmpty(Arguments.ProjectName)
                ? Ares.Ipc.ApplicationInstance.CreateOrActivate("Ares.Player")
                : Ares.Ipc.ApplicationInstance.CreateOrActivate("Ares.Player", Arguments.ProjectName);
            if (Instance == null)
            {
                // Another player runs; it has been activated (and asked to open the project).
                return 0;
            }
            try
            {
                using (BassInit = new Ares.Playing.BassInit(-1, s => StartupWarnings.Add(s)))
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

        internal static PlayerArguments Arguments { get; private set; }
        internal static Ares.Ipc.ApplicationInstance Instance { get; private set; }
        internal static Ares.Playing.BassInit BassInit { get; private set; }
        internal static List<String> StartupWarnings { get; } = new List<String>();
        /// <summary>If set, the sound system could not start: the app only shows this error.</summary>
        internal static String StartupError { get; private set; }
    }

    /// <summary>
    /// The player's command line arguments (in this order, each optional).
    /// </summary>
    class PlayerArguments
    {
        public bool Minimized { get; private set; }
        public int UdpPort { get; private set; } = -1;
        public int TcpPort { get; private set; } = -1;
        public int DeviceIndex { get; private set; } = -2;
        public String ProjectName { get; private set; } = String.Empty;

        public static PlayerArguments Parse(string[] args)
        {
            var result = new PlayerArguments();
            int index = 0;
            String Current() { return index < args.Length ? args[index] : String.Empty; }
            if (Current().StartsWith("Language=", StringComparison.Ordinal))
                ++index;
            if (Current().StartsWith("--minimized", StringComparison.Ordinal))
            {
                result.Minimized = true;
                ++index;
            }
            if (Current().StartsWith("--udpPort=", StringComparison.Ordinal))
            {
                if (Int32.TryParse(Current().Substring("--udpPort=".Length), out int udpPort))
                    result.UdpPort = udpPort;
                ++index;
            }
            if (Current().StartsWith("--tcpPort=", StringComparison.Ordinal))
            {
                if (Int32.TryParse(Current().Substring("--tcpPort=".Length), out int tcpPort))
                    result.TcpPort = tcpPort;
                ++index;
            }
            if (Current().StartsWith("--deviceIndex=", StringComparison.Ordinal))
            {
                if (Int32.TryParse(Current().Substring("--deviceIndex=".Length), out int deviceIndex))
                    result.DeviceIndex = deviceIndex;
                ++index;
            }
            result.ProjectName = Current();
            return result;
        }
    }
}
