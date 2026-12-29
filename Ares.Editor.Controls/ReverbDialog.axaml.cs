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
using System.ComponentModel;
using System.Linq;
using System.Text;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Ares.CommonGUI;
using Ares.Data;

namespace Ares.Editor.Controls
{
    public partial class ReverbDialog : DialogWindow
    {
        private IFileElement m_Element;
        private IProject m_Project;

        public Actions.ReverbEffectChangeAction Action { get; set; }

        /// <summary>For the XAML previewer.</summary>
        public ReverbDialog()
        {
            InitializeComponent();
        }

        public ReverbDialog(IList<IFileElement> elements, IProject project)
        {
            InitializeComponent();
            okButton.Click += (s, e) => Close(DialogResult.OK);
            cancelButton.Click += (s, e) => Close(DialogResult.Cancel);
            playButton.Click += playButton_Click;
            stopButton.Click += stopButton_Click;
            Closing += ReverbDialog_FormClosing;
            m_Project = project;
            m_Element = elements[0];
            Action = new Actions.ReverbEffectChangeAction(elements, true);
            volumeUpDown.Value = m_Element.Effects.Reverb.Level;
            delayUpDown.Value = m_Element.Effects.Reverb.Delay;
        }

        public void UpdateAction()
        {
            Action.SetData(true, (int)(volumeUpDown.Value ?? 0), (int)(delayUpDown.Value ?? 0));
        }

        private void UpdateControls()
        {
            volumeUpDown.IsEnabled = !m_InPlay;
            delayUpDown.IsEnabled = !m_InPlay;
        }

        private bool m_InPlay = false;
        private readonly EffectPreview m_Preview = new EffectPreview();

        private void playButton_Click(object sender, EventArgs e)
        {
            m_InPlay = true;
            UpdateAction();
            UpdateControls();
            m_Preview.Apply(Action, m_Project);
            Actions.Playing.Instance.PlayElement(m_Element, () =>
            {
                m_InPlay = false;
                m_Preview.Revert();
                UpdateControls();
            }
            );
        }

        private void stopButton_Click(object sender, EventArgs e)
        {
            Actions.Playing.Instance.StopElement(m_Element);
        }

        private void ReverbDialog_FormClosing(object sender, WindowClosingEventArgs e)
        {
            if (m_InPlay)
            {
                Actions.Playing.Instance.StopElement(m_Element);
            }
            // don\'t rely on the "playback finished" callback, it may arrive after the caller committed the change
            m_Preview.Revert();
        }
    }
}
