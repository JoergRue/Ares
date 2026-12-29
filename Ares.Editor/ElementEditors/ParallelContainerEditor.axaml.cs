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

namespace Ares.Editor.ElementEditors
{
    partial class ParallelContainerEditor : ContainerEditorBase
    {
        public ParallelContainerEditor()
        {
            InitializeComponent();
            AttachOtherEvents(playButton, stopButton);
            parallelContainerControl.ActiveRowChanged += parallelContainerControl_ActiveRowChanged;
        }

        protected override Controls.ContainerControl ContainerControl
        {
            get
            {
                return parallelContainerControl;
            }
        }

        private bool m_HasActiveElement = false;

        public void SetContainer(Ares.Data.IElementContainer<Ares.Data.IParallelElement> container, Ares.Data.IProject project)
        {
            ElementId = container.Id;
            m_Element = container;
            parallelContainerControl.SetContainer(container, project);
            volumeControl.SetElement(container, project);
            ElementSet(project);
            UpdateActiveElement();
            Actions.ElementChanges.Instance.AddListener(-1, Update);
        }

        protected override void DisableControls(bool allowStop)
        {
            playButton.IsEnabled = false;
            stopButton.IsEnabled = allowStop;
            parallelContainerControl.IsEnabled = false;
            volumeControl.IsEnabled = false;
            delayableControl.IsEnabled = false;
            repeatableControl.IsEnabled = false;
        }

        protected override void EnableControls()
        {
            playButton.IsEnabled = true;
            stopButton.IsEnabled = false;
            parallelContainerControl.IsEnabled = true;
            volumeControl.IsEnabled = true;
            delayableControl.IsEnabled = m_HasActiveElement;
            repeatableControl.IsEnabled = m_HasActiveElement;
        }

        private void parallelContainerControl_ActiveRowChanged(object sender, EventArgs e)
        {
            UpdateActiveElement();
        }

        private void UpdateActiveElement()
        {
            Ares.Data.IParallelElement element = parallelContainerControl.ActiveElement;
            if (element != null)
            {
                m_HasActiveElement = true;
                delayableControl.SetElement(element, Project);
                repeatableControl.SetElement(element, Project);
                bool enabled = !Actions.Playing.Instance.IsElementOrSubElementPlaying(m_Element);
                delayableControl.IsEnabled = enabled;
                repeatableControl.IsEnabled = enabled;
            }
            else
            {
                m_HasActiveElement = false;
                delayableControl.SetElement(null, Project);
                repeatableControl.SetElement(null, Project);
                delayableControl.IsEnabled = false;
                repeatableControl.IsEnabled = false;
            }
        }

    }
}
