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
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Ares.Player
{
    public partial class MusicPage : UserControl
    {
        public MusicPage()
        {
            InitializeComponent();
            SetData();
        }

        private bool listen = true;

        private void SetData()
        {
            listen = false;
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
            allChannelsCheckBox.IsChecked = settings.PlayMusicOnAllSpeakers;
            noFadeButton.IsChecked = settings.ButtonMusicFadeMode == 0;
            fadeButton.IsChecked = settings.ButtonMusicFadeMode == 1;
            crossFadeButton.IsChecked = settings.ButtonMusicFadeMode == 2;
            crossFadingUpDown.Value = settings.ButtonMusicFadeTime;
            crossFadingUpDown.IsEnabled = settings.ButtonMusicFadeMode != 0;
            listen = true;
        }

        private void SaveData()
        {
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
            settings.PlayMusicOnAllSpeakers = allChannelsCheckBox.IsChecked == true;
            if (noFadeButton.IsChecked == true)
                settings.ButtonMusicFadeMode = 0;
            else if (fadeButton.IsChecked == true)
                settings.ButtonMusicFadeMode = 1;
            else
                settings.ButtonMusicFadeMode = 2;
            settings.ButtonMusicFadeTime = (int)(crossFadingUpDown.Value ?? settings.ButtonMusicFadeTime);
        }

        public void OnConfirm()
        {
            SaveData();
        }

        private void FadeButton_IsCheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!listen) return;
            crossFadingUpDown.IsEnabled = noFadeButton.IsChecked != true;
        }
    }

    class MusicPageHost : Ares.CommonGUI.ISettingsDialogPage
    {
        private MusicPage m_Page = new MusicPage();

        public Control Page
        {
            get { return m_Page; }
        }

        public string PageTitle
        {
            get { return StringResources.Music; }
        }

        public void OnConfirm()
        {
            m_Page.OnConfirm();
        }
    }
}
