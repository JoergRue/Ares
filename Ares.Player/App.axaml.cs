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
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;

namespace Ares.Player
{
    public partial class App : Application
    {
        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                if (Program.StartupError != null)
                {
                    desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                    ShowStartupError(desktop, Program.StartupError);
                }
                else
                {
                    var player = new Player(Program.BassInit, Program.Instance, Program.Arguments);
                    desktop.MainWindow = player;
                    if (Program.Arguments.Minimized)
                    {
                        CreateTrayIcon(player);
                    }
                }
            }
            base.OnFrameworkInitializationCompleted();
        }

        private static async void ShowStartupError(IClassicDesktopStyleApplicationLifetime desktop, String message)
        {
            await Ares.CommonGUI.MessageBoxes.Show(null, message, StringResources.Ares, Ares.CommonGUI.MessageBoxButtons.OK, Ares.CommonGUI.MessageBoxIcon.Error);
            desktop.Shutdown(1);
        }

        private void CreateTrayIcon(Player player)
        {
            var trayIcon = new TrayIcon
            {
                Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://Ares.Player/Assets/Ares.ico"))),
                ToolTipText = UIStrings.Player_notifyIcon,
                IsVisible = true,
            };
            trayIcon.Clicked += (s, e) => player.RestoreFromTray();
            TrayIcon.SetIcons(this, new TrayIcons { trayIcon });
        }
    }
}
