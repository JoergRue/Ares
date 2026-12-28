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
using Ares.Editor.Actions;

namespace Ares.Editor.Controls
{
    public partial class FileVolumeDialog : DialogWindow
    {
        public ElementVolumeEffectsChangeAction Action { get; set; }

        /// <summary>For the XAML previewer.</summary>
        public FileVolumeDialog()
        {
            InitializeComponent();
        }

        public FileVolumeDialog(IList<IEffectsElement> elements, IProject project)
        {
            InitializeComponent();
            okButton.Click += (s, e) => Close(DialogResult.OK);
            cancelButton.Click += (s, e) => Close(DialogResult.Cancel);
            playButton.Click += playButton_Click;
            stopButton.Click += stopButton_Click;
            Closing += FileVolumeDialog_FormClosing;
            fixedVolumeButton.IsCheckedChanged += fixedVolumeButton_CheckedChanged;
            randomButton.IsCheckedChanged += randomButton_CheckedChanged;
            minRandomUpDown.ValueChanged += minRandomUpDown_ValueChanged;
            maxRandomUpDown.ValueChanged += maxRandomUpDown_ValueChanged;
            fadeInUnitBox.SelectionChanged += fadeInUnitBox_SelectedIndexChanged;
            fadeOutUnitBox.SelectionChanged += fadeOutUnitBox_SelectedIndexChanged;
            fadeOutUpDown.ValueChanged += fadeOutUpDown_ValueChanged;
            Element = elements[0];
            m_Project = project;
            Action = new ElementVolumeEffectsChangeAction(elements, Element.Effects.HasRandomVolume,
                Element.Effects.Volume, Element.Effects.MinRandomVolume, Element.Effects.MaxRandomVolume,
                Element.Effects.FadeInTime, Element.Effects.FadeOutTime, Element.Effects.CrossFading);
            randomButton.IsChecked = Element.Effects.HasRandomVolume;
            fixedVolumeButton.IsChecked = !Element.Effects.HasRandomVolume;
            volumeBar.Value = Element.Effects.Volume;
            minRandomUpDown.Value = Element.Effects.MinRandomVolume;
            maxRandomUpDown.Value = Element.Effects.MaxRandomVolume;
            fadeInUpDown.Value = Element.Effects.FadeInTime;
            fadeOutUpDown.Value = Element.Effects.FadeOutTime;
            fadeInUnitBox.SelectedIndex = 0;
            fadeOutUnitBox.SelectedIndex = 0;
            crossFadingBox.IsChecked = Element.Effects.CrossFading;
            crossFadingBox.IsEnabled = Element.Effects.FadeOutTime > 0;
        }

        private IEffectsElement Element { get; set; }
        private IProject m_Project;

        private void fixedVolumeButton_CheckedChanged(object sender, EventArgs e)
        {
            UpdateFixed();
        }

        private void UpdateFixed()
        {
            bool fix = (fixedVolumeButton.IsChecked == true);
            volumeBar.IsEnabled = fix;
            minRandomUpDown.IsEnabled = !fix;
            maxRandomUpDown.IsEnabled = !fix;
        }

        private void randomButton_CheckedChanged(object sender, EventArgs e)
        {
            UpdateFixed();
        }

        private void minRandomUpDown_ValueChanged(object sender, EventArgs e)
        {
            if (maxRandomUpDown.Value < minRandomUpDown.Value)
            {
                maxRandomUpDown.Value = minRandomUpDown.Value;
            }
        }

        private void maxRandomUpDown_ValueChanged(object sender, EventArgs e)
        {
            if (minRandomUpDown.Value > maxRandomUpDown.Value)
            {
                minRandomUpDown.Value = maxRandomUpDown.Value;
            }
        }

        public void UpdateAction()
        {
            bool random = (randomButton.IsChecked == true);
            int fixValue = (int)volumeBar.Value;
            int minRandomValue = (int)(minRandomUpDown.Value ?? 0);
            int maxRandomValue = (int)(maxRandomUpDown.Value ?? 0);
            int fadeIn = TimeConversion.GetTimeInMillis(fadeInUpDown, fadeInUnitBox);
            int fadeOut = TimeConversion.GetTimeInMillis(fadeOutUpDown, fadeOutUnitBox);
            bool crossFading = (crossFadingBox.IsChecked == true);
            Action.SetData(random, fixValue, minRandomValue, maxRandomValue, fadeIn, fadeOut, crossFading);
        }

        private bool m_InPlay = false;
        private readonly EffectPreview m_Preview = new EffectPreview();

        private void playButton_Click(object sender, EventArgs e)
        {
            m_InPlay = true;
            UpdateAction();
            UpdateControls();
            m_Preview.Apply(Action, m_Project);
            Actions.Playing.Instance.PlayElement(Element, () =>
            {
                m_InPlay = false;
                m_Preview.Revert();
                UpdateControls();
            }
            );
        }

        private void UpdateControls()
        {
            playButton.IsEnabled = !m_InPlay;
            stopButton.IsEnabled = m_InPlay;
            fixedVolumeButton.IsEnabled = !m_InPlay;
            volumeBar.IsEnabled = !m_InPlay;
            randomButton.IsEnabled = !m_InPlay;
            minRandomUpDown.IsEnabled = !m_InPlay;
            maxRandomUpDown.IsEnabled = !m_InPlay;
        }

        private void FileVolumeDialog_FormClosing(object sender, WindowClosingEventArgs e)
        {
            if (m_InPlay)
            {
                Actions.Playing.Instance.StopElement(Element);
            }
            // don\'t rely on the "playback finished" callback, it may arrive after the caller committed the change
            m_Preview.Revert();
        }

        private void stopButton_Click(object sender, EventArgs e)
        {
            Actions.Playing.Instance.StopElement(Element);
        }

        private TimeUnit m_FadeInUnit = TimeUnit.Milliseconds;
        private TimeUnit m_FadeOutUnit = TimeUnit.Milliseconds;

        private void fadeInUnitBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            int oldValue = TimeConversion.GetTimeInMillis((int)(fadeInUpDown.Value ?? 0), m_FadeInUnit);
            fadeInUpDown.Value = TimeConversion.GetTimeInUnit(oldValue, fadeInUnitBox);
            m_FadeInUnit = (TimeUnit)fadeInUnitBox.SelectedIndex;
        }

        private void fadeOutUnitBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            int oldValue = TimeConversion.GetTimeInMillis((int)(fadeOutUpDown.Value ?? 0), m_FadeOutUnit);
            fadeOutUpDown.Value = TimeConversion.GetTimeInUnit(oldValue, fadeOutUnitBox);
            m_FadeOutUnit = (TimeUnit)fadeOutUnitBox.SelectedIndex;
        }

        private void fadeOutUpDown_ValueChanged(object sender, EventArgs e)
        {
            crossFadingBox.IsEnabled = fadeOutUpDown.Value > 0;
        }
    }
}
