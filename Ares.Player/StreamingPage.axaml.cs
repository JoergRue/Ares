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
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Ares.CommonGUI;

namespace Ares.Player
{
    public partial class StreamingPage : UserControl
    {
        private static readonly int[] s_Bitrates = { 32, 48, 64, 96, 128, 144, 192 };

        public StreamingPage()
        {
            InitializeComponent();
            SetData();
        }

        private bool listen = true;

        private List<Ares.Playing.BassInit.OutputDevice> m_OutputDevices;

        private void SetData()
        {
            listen = false;
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
            m_OutputDevices = Ares.Playing.BassInit.GetDevices();
            int outputDeviceIndex = 0;
            var names = new List<String>();
            for (int i = 0; i < m_OutputDevices.Count; ++i)
            {
                var device = m_OutputDevices[i];
                names.Add(device.Name);
                if (device.Index == settings.OutputDeviceIndex)
                    outputDeviceIndex = i;
            }
            outputDeviceCombo.ItemsSource = names;
            outputDeviceCombo.SelectedIndex = names.Count > 0 ? outputDeviceIndex : -1;
            streamingBox.IsChecked = settings.UseStreaming;
            webAudioBox.IsChecked = settings.WebAudioStream;
            serverAddressBox.Text = settings.StreamingServerAddress;
            serverPortUpDown.Value = settings.StreamingServerPort;
            passwordBox.Text = settings.StreamingPassword;
            encodingBox.SelectedIndex = (settings.StreamingEncoder == (int)Playing.StreamEncoding.Ogg) ? 0 :
                ((settings.StreamingEncoder == (int)Playing.StreamEncoding.Opus) ? 2 : 1);
            int bitrateIndex = Array.IndexOf(s_Bitrates, settings.StreamingBitrate);
            bitrateBox.SelectedIndex = bitrateIndex != -1 ? bitrateIndex : 4;
            streamNameBox.Text = settings.StreamingStreamName;
            userNameBox.Text = settings.StreamingUserName;
            UpdateUrl();
            listen = true;
        }

        private void UpdateUrl()
        {
            String urlText = "Client URL: http://" + serverAddressBox.Text + ":" + serverPortUpDown.Value + "/" + streamNameBox.Text;
            if (encodingBox.SelectedIndex == 0)
                urlText += ".ogg";
            else if (encodingBox.SelectedIndex == 2)
                urlText += ".opus";
            urlLabel.Text = urlText;
        }

        private void SaveData()
        {
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
            if (outputDeviceCombo.SelectedIndex >= 0)
                settings.OutputDeviceIndex = m_OutputDevices[outputDeviceCombo.SelectedIndex].Index;
            settings.UseStreaming = streamingBox.IsChecked == true;
            settings.StreamingServerAddress = serverAddressBox.Text;
            settings.StreamingServerPort = (int)(serverPortUpDown.Value ?? settings.StreamingServerPort);
            settings.StreamingPassword = passwordBox.Text;
            if (encodingBox.SelectedIndex == 1)
                settings.StreamingEncoder = (int)Playing.StreamEncoding.Lame;
            else if (encodingBox.SelectedIndex == 2)
                settings.StreamingEncoder = (int)Playing.StreamEncoding.Opus;
            else
                settings.StreamingEncoder = (int)Playing.StreamEncoding.Ogg;
            settings.StreamingBitrate = bitrateBox.SelectedIndex >= 0 ? s_Bitrates[bitrateBox.SelectedIndex] : 128;
            settings.StreamingStreamName = String.IsNullOrEmpty(streamNameBox.Text) ? "Ares" : streamNameBox.Text;
            settings.StreamingUserName = userNameBox.Text;
            bool webAudio = webAudioBox.IsChecked == true;
            if (webAudio != settings.WebAudioStream)
            {
                settings.WebAudioStream = webAudio;
                Ares.Players.PlayingControl.WebAudioStreamChanged();
            }
        }


        private void EncodingBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!listen) return;
            if (encodingBox.SelectedIndex == 1)
            {
                _ = MessageBoxes.Show(TopLevel.GetTopLevel(this) as Window, StringResources.GetLameYourself, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            UpdateUrl();
        }

        public void OnConfirm()
        {
            SaveData();
        }

        private void UrlPart_Changed(object sender, TextChangedEventArgs e)
        {
            if (!listen) return;
            UpdateUrl();
        }

        private void ServerPortUpDown_ValueChanged(object sender, NumericUpDownValueChangedEventArgs e)
        {
            if (!listen) return;
            UpdateUrl();
        }
    }

    class StreamingPageHost : Ares.CommonGUI.ISettingsDialogPage
    {
        private StreamingPage m_Page = new StreamingPage();

        public Control Page
        {
            get { return m_Page; }
        }

        public string PageTitle
        {
            get { return StringResources.Output; }
        }

        public void OnConfirm()
        {
            m_Page.OnConfirm();
        }
    }
}
