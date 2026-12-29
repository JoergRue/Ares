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
using Avalonia.VisualTree;

namespace Ares.Editor.Controls
{
    public partial class VolumeControl : UserControl
    {
        public VolumeControl()
        {
            InitializeComponent();
            setsMusicBox.IsCheckedChanged += setsMusicBox_CheckedChanged;
            setsSoundBox.IsCheckedChanged += setsSoundBox_CheckedChanged;
            musicVolumeBar.ValueChanged += musicVolumeBar_ValueChanged;
            soundVolumeBar.ValueChanged += soundVolumeBar_ValueChanged;
            currentMusicVolumeButton.Click += currentMusicVolumeButton_Click;
            currentSoundVolumeButton.Click += currentSoundVolumeButton_Click;
            ToolTip.SetTip(setsMusicBox, StringResources.SetGlobalMusicVolume);
            ToolTip.SetTip(musicVolumeBar, StringResources.SetGlobalMusicVolume);
            ToolTip.SetTip(soundVolumeBar, StringResources.SetGlobalSoundVolume);
            ToolTip.SetTip(setsSoundBox, StringResources.SetGlobalSoundVolume);
        }

        private Ares.Data.IProject m_Project;

        public void SetElement(Ares.Data.IElement element, Ares.Data.IProject project)
        {
            if (m_Element != null && m_Listening)
            {
                Actions.ElementChanges.Instance.RemoveListener(m_Element.Id, Update);
                m_Listening = false;
            }
            m_Element = element;
            m_Project = project;
            listen = false;
            UpdateData();
            if (this.IsAttachedToVisualTree())
            {
                Actions.ElementChanges.Instance.AddListener(m_Element.Id, Update);
                m_Listening = true;
            }
            listen = true;
        }

        private void setsMusicBox_CheckedChanged(object sender, EventArgs e)
        {
            musicVolumeBar.IsEnabled = (setsMusicBox.IsChecked == true);
            Commit();
        }

        private void setsSoundBox_CheckedChanged(object sender, EventArgs e)
        {
            soundVolumeBar.IsEnabled = (setsSoundBox.IsChecked == true);
            Commit();
        }

        private void musicVolumeBar_ValueChanged(object sender, EventArgs e)
        {
            Commit();
        }

        private void Update(int id, Actions.ElementChanges.ChangeType changeType)
        {
            if (listen && changeType == Actions.ElementChanges.ChangeType.Changed)
            {
                listen = false;
                UpdateData();
                listen = true;
            }
        }

        private void UpdateData()
        {
            setsMusicBox.IsChecked = m_Element.SetsMusicVolume;
            setsSoundBox.IsChecked = m_Element.SetsSoundVolume;
            musicVolumeBar.Value = m_Element.MusicVolume;
            soundVolumeBar.Value = m_Element.SoundVolume;
            musicVolumeBar.IsEnabled = m_Element.SetsMusicVolume;
            soundVolumeBar.IsEnabled = m_Element.SetsSoundVolume;
        }

        private void Commit()
        {
            if (!listen)
                return;
            listen = false;
            Actions.Action action = Actions.Actions.Instance.LastAction;
            if (action != null && (action is Actions.ElementVolumeChangeAction))
            {
                Actions.ElementVolumeChangeAction evca = action as Actions.ElementVolumeChangeAction;
                if (evca.Element == m_Element)
                {
                    evca.SetData((setsMusicBox.IsChecked == true), (setsSoundBox.IsChecked == true), (int)musicVolumeBar.Value, (int)soundVolumeBar.Value);
                    evca.Do(m_Project);
                    listen = true;
                    return;
                }
            }
            Actions.Actions.Instance.AddNew(new Actions.ElementVolumeChangeAction(m_Element, (setsMusicBox.IsChecked == true), (setsSoundBox.IsChecked == true),
                (int)musicVolumeBar.Value, (int)soundVolumeBar.Value), m_Project);
            listen = true;
        }


        // Listens to element changes only while shown; the element may have changed in between.
        protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            if (m_Element != null && !m_Listening)
            {
                Actions.ElementChanges.Instance.AddListener(m_Element.Id, Update);
                m_Listening = true;
                listen = false; UpdateData(); listen = true;
            }
        }

        protected override void OnDetachedFromVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            if (m_Element != null && m_Listening)
            {
                Actions.ElementChanges.Instance.RemoveListener(m_Element.Id, Update);
            }
            m_Listening = false;
        }

        private bool m_Listening;

        private Ares.Data.IElement m_Element;
        private bool listen;

        private void currentSoundVolumeButton_Click(object sender, EventArgs e)
        {
            listen = false;
            setsSoundBox.IsChecked = true;
            soundVolumeBar.Value = Ares.Settings.Settings.Instance.SoundVolume;
            listen = true;
            Commit();
        }

        private void currentMusicVolumeButton_Click(object sender, EventArgs e)
        {
            listen = false;
            setsMusicBox.IsChecked = true;
            musicVolumeBar.Value = Ares.Settings.Settings.Instance.MusicVolume;
            listen = true;
            Commit();
        }

        private void soundVolumeBar_ValueChanged(object sender, EventArgs e)
        {
            Commit();
        }

    }
}
