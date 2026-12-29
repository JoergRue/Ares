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
using System.ComponentModel;
using System.Linq;
using System.Text;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Ares.CommonGUI;
using Ares.Data;

namespace Ares.Editor.ElementEditors
{
    partial class FileElementEditor : EditorBase
    {
        public FileElementEditor()
        {
            InitializeComponent();
            nameBox.TextChanged += nameBox_TextChanged;
            stopButton.Click += stopButton_Click;
            playButton.Click += playButton_Click;
        }

        protected override void OnClosed()
        {
            if (m_Element != null)
            {
                Actions.ElementChanges.Instance.RemoveListener(ElementId, Update);
            }
            base.OnClosed();
        }

        private IFileElement m_Element;
        private IProject m_Project;
        private bool listen = true;

        public void SetElement(IFileElement element, IGeneralElementContainer container, IProject project)
        {
            ElementId = element.Id;
            m_Element = element;
            m_Project = project;
            fileVolumeControl.SetEffects(element);
            fileVolumeControl.SetContainer(container, project);
            fileEffectsControl.SetEffects(element);
            fileEffectsControl.SetContainer(container, project);
            cutControl.SetEffects(element, project);
            UpdateStaticInfo();
            Update(m_Element.Id, Actions.ElementChanges.ChangeType.Renamed);
            Actions.ElementChanges.Instance.AddListener(ElementId, Update);
        }

        private void UpdateStaticInfo()
        {
            typeLabel.Text = m_Element.SoundFileType == SoundFileType.Music ? StringResources.Music : StringResources.Sounds;
            filePathLabel.Text = m_Element.FilePath;
            String path = m_Element.SoundFileType == SoundFileType.Music ? Settings.Settings.Instance.MusicDirectory : Settings.Settings.Instance.SoundDirectory;
            path = System.IO.Path.Combine(path, m_Element.FilePath);
            Ares.ModelInfo.AudioFileTags tag = Ares.ModelInfo.AudioFileTags.Read(path, true, true);
            if (tag != null)
            {
                titleLabel.Text = String.IsNullOrEmpty(tag.Title) ? StringResources.Unknown : tag.Title;
                artistLabel.Text = String.IsNullOrEmpty(tag.Artist) ? StringResources.Unknown : tag.Artist;
                albumLabel.Text = String.IsNullOrEmpty(tag.Album) ? StringResources.Unknown : tag.Album;
                TimeSpan duration = TimeSpan.FromSeconds(tag.Duration);
                LengthLabel.Text = (DateTime.Today + duration).ToString("HH:mm:ss.fff");
            }
            else
            {
                titleLabel.Text = StringResources.Unknown;
                artistLabel.Text = StringResources.Unknown;
                albumLabel.Text = StringResources.Unknown;
                LengthLabel.Text = StringResources.Unknown;
            }
        }

        private void Update(int elementId, Actions.ElementChanges.ChangeType changeType)
        {
            if (!listen)
                return;
            if (elementId == m_Element.Id)
            {
                if (changeType == Actions.ElementChanges.ChangeType.Renamed)
                {
                    listen = false;
                    this.Text = m_Element.Title;
                    nameBox.Text = m_Element.Title;
                    listen = true;
                }
                else if (changeType == Actions.ElementChanges.ChangeType.Removed)
                {
                    Close();
                }
                else if (changeType == Actions.ElementChanges.ChangeType.Played)
                {
                    DisableControls(false);
                }
                else if (changeType == Actions.ElementChanges.ChangeType.Stopped)
                {
                    EnableControls();
                }
            }
        }

        private void DisableControls(bool allowStop)
        {
            playButton.IsEnabled = false;
            stopButton.IsEnabled = allowStop;
            fileVolumeControl.IsEnabled = false;
            fileEffectsControl.IsEnabled = false;
            cutControl.IsEnabled = false;
            nameBox.IsEnabled = false;
        }

        private void EnableControls()
        {
            playButton.IsEnabled = true;
            stopButton.IsEnabled = false;
            fileVolumeControl.IsEnabled = true;
            fileEffectsControl.IsEnabled = true;
            cutControl.IsEnabled = true;
            nameBox.IsEnabled = true;
        }

        private void playButton_Click(object sender, RoutedEventArgs e)
        {
            if (m_Element != null)
            {
                listen = false;
                DisableControls(true);
                Actions.Playing.Instance.PlayElement(m_Element, () => { });
                listen = true;
            }
        }

        private void stopButton_Click(object sender, RoutedEventArgs e)
        {
            Actions.Playing.Instance.StopElement(m_Element);
        }

        private void nameBox_TextChanged(object sender, RoutedEventArgs e)
        {
            if (!listen)
                return;
            String newName = nameBox.Text;
            // Avalonia raises TextChanged after the text was set, also for changes by the program
            if (m_Element == null || newName == m_Element.Title)
                return;
            listen = false;
            Actions.ElementRenamedAction action = Actions.Actions.Instance.LastAction as Actions.ElementRenamedAction;
            if (action != null && action.Element == m_Element)
            {
                action.SetName(newName);
                action.Do(m_Project);
            }
            else
            {
                Actions.Actions.Instance.AddNew(new Actions.ElementRenamedAction(m_Element, newName), m_Project);
            }
            this.Text = newName;
            listen = true;
        }

    }
}
