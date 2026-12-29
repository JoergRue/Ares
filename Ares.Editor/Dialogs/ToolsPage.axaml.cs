/*
 Copyright (c) 2015  [Joerg Ruedenauer]
 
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
using Avalonia.Controls;
using Avalonia.Interactivity;
using Ares.CommonGUI;

namespace Ares.Editor.Dialogs
{
    partial class ToolsPage : UserControl
    {
        public ToolsPage()
        {
            InitializeComponent();
            selectFileEditorButton.Click += selectFileEditorButton_Click;
            selectMusicPlayerButton.Click += selectMusicPlayerButton_Click;
            audioFileEditorBox.Text = Ares.Settings.Settings.Instance.SoundFileEditor;
            musicPlayerBox.Text = Ares.Settings.Settings.Instance.ExternalMusicPlayer;
            allowFileMoveBox.IsChecked = Ares.Settings.Settings.Instance.AllowFileMove;
        }

        public void OnConfirm()
        {
            Ares.Settings.Settings.Instance.SoundFileEditor = audioFileEditorBox.Text ?? String.Empty;
            Ares.Settings.Settings.Instance.ExternalMusicPlayer = musicPlayerBox.Text ?? String.Empty;
            Ares.Settings.Settings.Instance.AllowFileMove = allowFileMoveBox.IsChecked == true;
        }

        private static String ExecutableFilter
        {
            get
            {
                // Executables have no common extension outside of Windows
                return OperatingSystem.IsWindows() ? UIStrings.ToolsPage_openFileDialog1_Filter : null;
            }
        }

        private static String ProgramsFolder
        {
            get
            {
                return OperatingSystem.IsWindows() ? System.Environment.GetFolderPath(System.Environment.SpecialFolder.ProgramFiles) : "/usr/bin";
            }
        }

        private async void selectFileEditorButton_Click(object sender, RoutedEventArgs e)
        {
            String fileName = await Ui.OpenFile(this, null, ExecutableFilter, ProgramsFolder);
            if (!String.IsNullOrEmpty(fileName))
            {
                audioFileEditorBox.Text = fileName;
            }
        }

        private async void selectMusicPlayerButton_Click(object sender, RoutedEventArgs e)
        {
            String fileName = await Ui.OpenFile(this, null, ExecutableFilter, ProgramsFolder);
            if (!String.IsNullOrEmpty(fileName))
            {
                musicPlayerBox.Text = fileName;
            }
        }
    }

    public class ToolsPageHost : Ares.CommonGUI.ISettingsDialogPage
    {
        private ToolsPage m_Page = new ToolsPage();

        public Control Page
        {
            get { return m_Page; }
        }

        public string PageTitle
        {
            get { return StringResources.Tools; }
        }

        public void OnConfirm()
        {
            m_Page.OnConfirm();
        }
    }
}
