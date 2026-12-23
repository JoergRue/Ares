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
    public partial class NetworkPage : UserControl
    {
        public NetworkPage()
        {
            InitializeComponent();
            SetData();
        }

        private bool listen = true;

        private void SetData()
        {
            listen = false;
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
            enableCustomIpBox.IsChecked = settings.UseLegacyNetwork;
            enableWebBox.IsChecked = settings.UseWebNetwork;
            customIpPortUpDown.Value = settings.TcpPort;
            webPortUpDown.Value = settings.WebTcpPort;
            webPortUpDown.IsEnabled = settings.UseWebNetwork;
            customIpPortUpDown.IsEnabled = settings.UseLegacyNetwork;
            udpPortUpDown.Value = settings.UdpPort;
            bool foundAddress = false;
            bool foundIPv4Address = false;
            int ipv4AddressIndex = 0;

            var addresses = new System.Collections.Generic.List<String>();
            foreach (System.Net.IPAddress address in Ares.Settings.LocalAddresses.Get())
            {
                if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !foundIPv4Address)
                {
                    foundIPv4Address = true;
                    ipv4AddressIndex = addresses.Count;
                }
                String s = address.ToString();
                addresses.Add(s);
                if (s == settings.IPAddress)
                    foundAddress = true;
            }
            ipAddressBox.ItemsSource = addresses;
            if (foundAddress)
            {
                ipAddressBox.SelectedItem = settings.IPAddress;
            }
            else if (addresses.Count > 0)
            {
                ipAddressBox.SelectedIndex = foundIPv4Address ? ipv4AddressIndex : 0;
                settings.IPAddress = ipAddressBox.SelectedItem.ToString();
            }
            else
            {
                ipAddressBox.IsEnabled = false;
                enableCustomIpBox.IsEnabled = false;
                enableWebBox.IsEnabled = false;
                customIpPortUpDown.IsEnabled = false;
                webPortUpDown.IsEnabled = false;
                udpPortUpDown.IsEnabled = false;
            }

            listen = true;
        }

        private void SaveData()
        {
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
            settings.UseLegacyNetwork = enableCustomIpBox.IsChecked == true;
            settings.UseWebNetwork = enableWebBox.IsChecked == true;
            int webPort = (int)(webPortUpDown.Value ?? settings.WebTcpPort);
            if (webPort != settings.WebTcpPort)
            {
                Ares.Players.WinSecurity.ChangePort(settings.WebTcpPort, webPort);
                settings.WebTcpPort = webPort;
            }
            settings.TcpPort = (int)(customIpPortUpDown.Value ?? settings.TcpPort);
            if (ipAddressBox.SelectedItem != null)
                settings.IPAddress = ipAddressBox.SelectedItem.ToString();
            settings.UdpPort = (int)(udpPortUpDown.Value ?? settings.UdpPort);
        }

        public void OnConfirm()
        {
            SaveData();
        }

        private void EnableWebBox_IsCheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!listen)
                return;
            webPortUpDown.IsEnabled = enableWebBox.IsChecked == true;
        }

        private void EnableCustomIpBox_IsCheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!listen)
                return;
            customIpPortUpDown.IsEnabled = enableCustomIpBox.IsChecked == true;
        }
    }

    class NetworkPageHost : Ares.CommonGUI.ISettingsDialogPage
    {
        private NetworkPage m_Page = new NetworkPage();

        public Control Page
        {
            get { return m_Page; }
        }

        public string PageTitle
        {
            get { return StringResources.Network; }
        }

        public void OnConfirm()
        {
            m_Page.OnConfirm();
        }
    }
}
