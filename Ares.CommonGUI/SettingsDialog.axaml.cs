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
using Avalonia.Controls;
using Avalonia.Interactivity;
using Ares.Settings;

namespace Ares.CommonGUI
{
    public partial class SettingsDialog : DialogWindow
    {
        private List<ISettingsDialogPage> m_Pages = new System.Collections.Generic.List<ISettingsDialogPage>();

        public SettingsDialog()
        {
            InitializeComponent();
        }

        public SettingsDialog(Ares.Settings.Settings settings, BasicSettings basicSettings)
            : this()
        {
            musicDirLabel.Text = settings.MusicDirectory;
            soundDirLabel.Text = settings.SoundDirectory;
            if (basicSettings.UserSettingsLocation == BasicSettings.SettingsLocation.Custom)
            {
                otherDirButton.IsChecked = true;
            }
            else if (basicSettings.UserSettingsLocation == BasicSettings.SettingsLocation.AppDir && BasicSettings.IsAppDirAllowed())
            {
                appDirButton.IsChecked = true;
            }
            else
            {
                userDirButton.IsChecked = true;
            }
            otherDirLabel.Text = basicSettings.CustomSettingsDirectory;
            userDirLabel.Text = basicSettings.GetSettingsDir(BasicSettings.SettingsLocation.AppDataDir);
            appDirLabel.Text = basicSettings.GetSettingsDir(BasicSettings.SettingsLocation.AppDir);
            appDirButton.IsEnabled = BasicSettings.IsAppDirAllowed();
            updateCheckBox.IsChecked = settings.CheckForUpdate;
            appearanceBox.SelectedIndex = settings.Appearance >= 0 && settings.Appearance <= 2 ? settings.Appearance : 0;
            m_Settings = settings;
            m_BasicSettings = basicSettings;
        }

        public void AddPage(ISettingsDialogPage page)
        {
            tabControl.Items.Add(new TabItem { Header = page.PageTitle, Content = page.Page });
            m_Pages.Add(page);
        }

        private static int s_lastPage = -1;

        public void SetVisiblePage(int index)
        {
            if (index == -1)
                index = s_lastPage;
            if (index < 0 || index >= tabControl.ItemCount)
                index = 0;
            tabControl.SelectedIndex = index;
        }

        private async void OkButton_Click(object sender, RoutedEventArgs e)
        {
            s_lastPage = tabControl.SelectedIndex;

            if (otherDirButton.IsChecked == true && String.IsNullOrEmpty(otherDirLabel.Text))
            {
                await MessageBoxes.Show(this, StringResources.NeedDirectory, "Ares", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            foreach (var page in m_Pages)
            {
                page.OnConfirm();
            }

            if (otherDirButton.IsChecked == true)
            {
                m_BasicSettings.UserSettingsLocation = BasicSettings.SettingsLocation.Custom;
            }
            else if (appDirButton.IsChecked == true && BasicSettings.IsAppDirAllowed())
            {
                m_BasicSettings.UserSettingsLocation = BasicSettings.SettingsLocation.AppDir;
            }
            else
            {
                m_BasicSettings.UserSettingsLocation = BasicSettings.SettingsLocation.AppDataDir;
            }
            m_Settings.MusicDirectory = musicDirLabel.Text;
            m_Settings.SoundDirectory = soundDirLabel.Text;
            m_Settings.CheckForUpdate = updateCheckBox.IsChecked == true;
            m_Settings.Appearance = Math.Max(appearanceBox.SelectedIndex, 0);
            Ui.ApplyAppearance(m_Settings.Appearance);
            m_BasicSettings.CustomSettingsDirectory = otherDirLabel.Text;
            m_Settings.Commit();
            Close(DialogResult.OK);
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close(DialogResult.Cancel);
        }

        private Ares.Settings.Settings m_Settings { get; set; }
        private BasicSettings m_BasicSettings { get; set; }

        private void SelectMusicButton_Click(object sender, RoutedEventArgs e)
        {
            SelectDirectory(musicDirLabel);
        }

        private async void SelectDirectory(TextBlock label)
        {
            String path = await Ui.SelectFolder(this, null, label.Text);
            if (path != null)
            {
                label.Text = path;
            }
        }

        private void SelectSoundButton_Click(object sender, RoutedEventArgs e)
        {
            SelectDirectory(soundDirLabel);
        }

        private void SelectOtherDirButton_Click(object sender, RoutedEventArgs e)
        {
            SelectDirectory(otherDirLabel);
        }
    }

    public interface ISettingsDialogPage
    {
        Control Page { get; }
        String PageTitle { get; }
        void OnConfirm();
    }
}
