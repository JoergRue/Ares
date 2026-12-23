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
using Avalonia.Interactivity;
using Ares.CommonGUI;

namespace Ares.Editor.Dialogs
{
    public partial class OnlineDbResultDialog : DialogWindow
    {
        public OnlineDbResultDialog()
        {
            InitializeComponent();
            showLogButton.Click += showLogButton_Click;
            okButton.Click += okButton_Click;
            addIdsLabel.Click += addIdsLabel_LinkClicked;
        }

        private bool m_IsDownload = false;

        // the server, so that test and production can be told apart
        private static String MusicDb
        {
            get
            {
                try
                {
                    return new Uri(Ares.TagsImport.GlobalDb.BaseUrl).Host;
                }
                catch (Exception)
                {
                    return StringResources.OnlineDB;
                }
            }
        }

        public void SetIsDownload(int nrOfFiles, int nrOfFoundFiles, int nrOfFilesWithId)
        {
            m_IsDownload = true;
            resultLabel.Text = String.Format(StringResources.DownloadOperationSuccess, MusicDb);
            musicIdsLabel.Text = String.Format(StringResources.MusicIdStats, nrOfFilesWithId, nrOfFiles);
            secondLabel.Text = String.Format(StringResources.TagsDownloadStats, nrOfFoundFiles, nrOfFiles);
            if (nrOfFilesWithId == nrOfFiles)
            {
                addIdsLabel.IsVisible = false;
            }
        }

        public void SetIsUpload(int nrOfFiles, int nrOfFilesWithId)
        {
            m_IsDownload = false;
            resultLabel.Text = String.Format(StringResources.UploadOperationSuccess, MusicDb);
            musicIdsLabel.Text = String.Format(StringResources.MusicIdStats, nrOfFilesWithId, nrOfFiles);
            secondLabel.Text = String.Empty;
            secondLabel.IsVisible = false;
            if (nrOfFilesWithId == nrOfFiles)
            {
                addIdsLabel.IsVisible = false;
            }
        }

        public String Log { get; set; }

        private void okButton_Click(object sender, RoutedEventArgs e)
        {
            if (removeDialogBox.IsChecked == true)
            {
                if (m_IsDownload)
                {
                    Settings.Settings.Instance.ShowDialogAfterDownload = false;
                }
                else
                {
                    Settings.Settings.Instance.ShowDialogAfterUpload = false;
                }
                Settings.Settings.Instance.Commit();
            }
            Close(DialogResult.OK);
        }

        private async void showLogButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                String tempFileName = System.IO.Path.GetTempFileName() + ".txt";
                using (System.IO.StreamWriter writer = new System.IO.StreamWriter(tempFileName))
                {
                    writer.Write(Log);
                    writer.Flush();
                }
                await Ui.LaunchFile(this, tempFileName);
            }
            catch (Exception ex)
            {
                await MessageBoxes.Show(this, ex.Message, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void addIdsLabel_LinkClicked(object sender, RoutedEventArgs e)
        {
            await Launcher.LaunchUriAsync(new Uri("https://musicbrainz.org/doc/AcoustID"));
        }
    }
}
