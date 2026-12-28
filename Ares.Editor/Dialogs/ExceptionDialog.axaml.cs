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
using System.Text;
using Avalonia.Interactivity;
using Ares.CommonGUI;

namespace Ares.Editor.Dialogs
{
    partial class ExceptionDialog : DialogWindow
    {
        public ExceptionDialog()
        {
            InitializeComponent();
            continueButton.Click += (s, e) => Close(DialogResult.OK);
            quitButton.Click += (s, e) => { Quit = true; Close(DialogResult.Cancel); };
            copyButton.Click += copyButton_Click;
            mailLabel.Click += mailLabel_LinkClicked;
        }

        /// <summary>The user chose to quit the editor.</summary>
        public bool Quit { get; private set; }

        public void SetException(Exception ex)
        {
            StringBuilder builder = new StringBuilder();
            String assemblyVersion = (new System.Reflection.AssemblyName(System.Reflection.Assembly.GetExecutingAssembly().FullName)).Version.ToString();
            builder.AppendFormat("Ares Editor Version {0}", assemblyVersion);
            builder.AppendLine();
            builder.AppendLine();
            builder.Append(ex.GetType().Name);
            builder.Append(": ");
            builder.AppendLine(ex.Message);
            builder.AppendLine();
            builder.Append(ex.StackTrace);
            infoBox.Text = builder.ToString();
        }

        private async void copyButton_Click(object sender, RoutedEventArgs e)
        {
            String text = infoBox.Text;
            if (Clipboard != null)
            {
                await Avalonia.Input.Platform.ClipboardExtensions.SetTextAsync(Clipboard, text);
            }
        }

        private async void mailLabel_LinkClicked(object sender, RoutedEventArgs e)
        {
            // a new issue on GitHub, with the version in its title
            String title = "Exception in Ares Editor " + (new System.Reflection.AssemblyName(System.Reflection.Assembly.GetExecutingAssembly().FullName)).Version.ToString();
            String linkTarget = "https://github.com/JoergRue/Ares/issues/new?title=" + Uri.EscapeDataString(title);
            await Launcher.LaunchUriAsync(new Uri(linkTarget));
        }
    }
}
