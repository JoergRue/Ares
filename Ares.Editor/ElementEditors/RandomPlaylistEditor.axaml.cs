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
    partial class RandomPlaylistOrBGSoundChoiceEditor : ContainerEditorBase
    {
        public RandomPlaylistOrBGSoundChoiceEditor()
        {
            InitializeComponent();
            AttachOtherEvents(playButton, stopButton);
        }

        protected override Controls.ContainerControl ContainerControl
        {
            get
            {
                return choiceContainerControl;
            }
        }

        protected override Control BigLabel
        {
            get
            {
                return label1;
            }
        }

        public void SetPlaylist(IRandomBackgroundMusicList playList, IProject project)
        {
            ElementId = playList.Id;
            m_Element = playList;
            delayableControl.SetElement(playList, project);
            repeatableControl.SetElement(playList, project);
            choiceContainerControl.SetContainer(playList, project, true);
            volumeControl.SetElement(playList, project);
            label1.Text = String.Format(label1.Text, String.Format(StringResources.FileExplorerTitle, StringResources.Music));
            ElementSet(project);
        }

        public void SetBGSoundChoice(IBackgroundSoundChoice bgSoundChoice, IProject project)
        {
            ElementId = bgSoundChoice.Id;
            m_Element = bgSoundChoice;
            delayableControl.SetElement(bgSoundChoice, project);
            repeatableControl.SetElement(bgSoundChoice, project);
            choiceContainerControl.SetContainer(bgSoundChoice, project, false);
            volumeControl.SetElement(bgSoundChoice, project);
            label1.Text = String.Format(label1.Text, String.Format(StringResources.FileExplorerTitle, StringResources.Sounds));
            ElementSet(project);
        }

        protected override void DisableControls(bool allowStop)
        {
            playButton.IsEnabled = false;
            stopButton.IsEnabled = allowStop;
            choiceContainerControl.IsEnabled = false;
            delayableControl.IsEnabled = false;
            repeatableControl.IsEnabled = false;
            volumeControl.IsEnabled = false;
        }

        protected override void EnableControls()
        {
            playButton.IsEnabled = true;
            stopButton.IsEnabled = false;
            choiceContainerControl.IsEnabled = true;
            delayableControl.IsEnabled = true;
            repeatableControl.IsEnabled = true;
            volumeControl.IsEnabled = true;
        }

    }
}
