/*
 Copyright (c) 2026 [Joerg Ruedenauer]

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
using System.Diagnostics;
using System.IO;

namespace Ares.Players
{
    /// <summary>
    /// Runs Ares.WinSecurity (elevated) to open the web port in the Windows firewall.
    /// </summary>
    public static class WinSecurity
    {
        /// <summary>
        /// Moves the firewall rule from the old to the new web port. Only on Windows;
        /// errors are reported as messages.
        /// </summary>
        public static void ChangePort(int oldPort, int newPort)
        {
            if (!OperatingSystem.IsWindows() || oldPort == newPort)
                return;
            String tempFile = Path.GetTempFileName();
            try
            {
                String args = String.Format("ChangePort {0} {1} \"{2}\"", oldPort, newPort, tempFile);
                ProcessStartInfo psi = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "Ares.WinSecurity.exe"), args);
                psi.Verb = "runas";
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.UseShellExecute = true;

                using (var process = Process.Start(psi))
                {
                    process.WaitForExit();
                    if (process.ExitCode != 0)
                    {
                        String errorMsg = File.ReadAllText(tempFile).Trim();
                        Messages.AddMessage(MessageType.Error, String.Format(StringResources.WinSecurityError, String.IsNullOrEmpty(errorMsg) ? "Unknown" : errorMsg));
                    }
                }
            }
            catch (Exception ex)
            {
                Messages.AddMessage(MessageType.Error, String.Format(StringResources.WinSecurityError, ex.Message));
            }
            finally
            {
                try
                {
                    File.Delete(tempFile);
                }
                catch (IOException)
                { }
            }
        }
    }
}
