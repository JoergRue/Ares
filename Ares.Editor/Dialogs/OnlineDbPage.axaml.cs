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

namespace Ares.Editor.Dialogs
{
    partial class OnlineDbPage : UserControl
    {
        public OnlineDbPage()
        {
            InitializeComponent();
            var settings = Ares.Settings.Settings.Instance;
            mailAddressBox.Text = settings.OnlineDBUserId;
            downloadDialogBox.IsChecked = settings.ShowDialogAfterDownload;
            uploadDialogBox.IsChecked = settings.ShowDialogAfterUpload;
            productionButton.IsChecked = settings.OnlineDBTarget != 1 && settings.OnlineDBTarget != 2;
            testButton.IsChecked = settings.OnlineDBTarget == 1;
            customButton.IsChecked = settings.OnlineDBTarget == 2;
            customUrlBox.Text = settings.OnlineDBCustomUrl;
        }

        public void OnConfirm()
        {
            var settings = Ares.Settings.Settings.Instance;
            settings.OnlineDBUserId = mailAddressBox.Text ?? String.Empty;
            settings.ShowDialogAfterDownload = downloadDialogBox.IsChecked == true;
            settings.ShowDialogAfterUpload = uploadDialogBox.IsChecked == true;
            settings.OnlineDBTarget = testButton.IsChecked == true ? 1 : (customButton.IsChecked == true ? 2 : 0);
            settings.OnlineDBCustomUrl = (customUrlBox.Text ?? String.Empty).Trim();
        }
    }

    public class OnlineDbPageHost : Ares.CommonGUI.ISettingsDialogPage
    {
        private OnlineDbPage m_Page = new OnlineDbPage();

        public Control Page
        {
            get { return m_Page; }
        }

        public string PageTitle
        {
            get { return StringResources.OnlineDB; }
        }

        public void OnConfirm()
        {
            m_Page.OnConfirm();
        }
    }
}
