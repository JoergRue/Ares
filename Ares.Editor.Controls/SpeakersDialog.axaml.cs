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

namespace Ares.Editor.Controls
{
    public partial class SpeakersDialog : DialogWindow
    {
        private Data.IFileElement Element { get; set; }
        private Data.IProject m_Project;
        private bool m_InPlay = false;
        private readonly EffectPreview m_Preview = new EffectPreview();

        public Actions.SpeakerChangeAction Action { get; set; }

        /// <summary>For the XAML previewer.</summary>
        public SpeakersDialog()
        {
            InitializeComponent();
        }

        public SpeakersDialog(IList<Data.IFileElement> elements, Ares.Data.IProject project)
        {
            InitializeComponent();
            okButton.Click += (s, e) => Close(DialogResult.OK);
            cancelButton.Click += (s, e) => Close(DialogResult.Cancel);
            playButton.Click += playButton_Click;
            stopButton.Click += stopButton_Click;
            Closing += SpeakersDialog_FormClosing;
            defaultButton.IsCheckedChanged += defaultButton_CheckedChanged;
            oneSpeakerButton.IsCheckedChanged += oneSpeakerButton_CheckedChanged;
            twoSpeakersButton.IsCheckedChanged += twoSpeakersButton_CheckedChanged;
            allSpeakersButton.IsCheckedChanged += allSpeakersButton_CheckedChanged;
            randomButton.IsCheckedChanged += randomButton_CheckedChanged;
            Element = elements[0];
            m_Project = project;
            Action = new Actions.SpeakerChangeAction(elements, true, Element.Effects.SpeakerAssignment.Random, Element.Effects.SpeakerAssignment.Assignment);
            if (Element.Effects.SpeakerAssignment.Random)
            {
                randomButton.IsChecked = true;
                defaultButton.IsChecked = false;
                oneSpeakerBox.IsEnabled = false;
                oneSpeakerBox.SelectedIndex = 0;
                oneSpeakerButton.IsChecked = false;
                twoSpeakersBox.IsEnabled = false;
                twoSpeakersBox.SelectedIndex = 0;
                twoSpeakersButton.IsChecked = false;
                allSpeakersButton.IsChecked = false;
            }
            else
            {
                randomButton.IsChecked = false;
                switch (Element.Effects.SpeakerAssignment.Assignment)
                {
                    case Data.SpeakerAssignment.LeftFront:
                        oneSpeakerBox.SelectedIndex = 0;
                        oneSpeakerButton.IsChecked = true;
                        twoSpeakersBox.SelectedIndex = 0;
                        twoSpeakersBox.IsEnabled = false;
                        twoSpeakersButton.IsChecked = false;
                        defaultButton.IsChecked = false;
                        allSpeakersButton.IsChecked = false;
                        break;
                    case Data.SpeakerAssignment.RightFront:
                        oneSpeakerBox.SelectedIndex = 1;
                        oneSpeakerButton.IsChecked = true;
                        twoSpeakersBox.SelectedIndex = 0;
                        twoSpeakersBox.IsEnabled = false;
                        twoSpeakersButton.IsChecked = false;
                        defaultButton.IsChecked = false;
                        allSpeakersButton.IsChecked = false;
                        break;
                    case Data.SpeakerAssignment.Center:
                        oneSpeakerBox.SelectedIndex = 2;
                        oneSpeakerButton.IsChecked = true;
                        twoSpeakersBox.SelectedIndex = 0;
                        twoSpeakersBox.IsEnabled = false;
                        twoSpeakersButton.IsChecked = false;
                        defaultButton.IsChecked = false;
                        allSpeakersButton.IsChecked = false;
                        break;
                    case Data.SpeakerAssignment.LeftBack:
                        oneSpeakerBox.SelectedIndex = 3;
                        oneSpeakerButton.IsChecked = true;
                        twoSpeakersBox.SelectedIndex = 0;
                        twoSpeakersBox.IsEnabled = false;
                        twoSpeakersButton.IsChecked = false;
                        defaultButton.IsChecked = false;
                        allSpeakersButton.IsChecked = false;
                        break;
                    case Data.SpeakerAssignment.RightBack:
                        oneSpeakerBox.SelectedIndex = 4;
                        oneSpeakerButton.IsChecked = true;
                        twoSpeakersBox.SelectedIndex = 0;
                        twoSpeakersBox.IsEnabled = false;
                        twoSpeakersButton.IsChecked = false;
                        defaultButton.IsChecked = false;
                        allSpeakersButton.IsChecked = false;
                        break;
                    case Data.SpeakerAssignment.LeftCenterBack:
                        oneSpeakerBox.SelectedIndex = 5;
                        oneSpeakerButton.IsChecked = true;
                        twoSpeakersBox.SelectedIndex = 0;
                        twoSpeakersBox.IsEnabled = false;
                        twoSpeakersButton.IsChecked = false;
                        defaultButton.IsChecked = false;
                        allSpeakersButton.IsChecked = false;
                        break;
                    case Data.SpeakerAssignment.RightCenterBack:
                        oneSpeakerBox.SelectedIndex = 6;
                        oneSpeakerButton.IsChecked = true;
                        twoSpeakersBox.SelectedIndex = 0;
                        twoSpeakersBox.IsEnabled = false;
                        twoSpeakersButton.IsChecked = false;
                        defaultButton.IsChecked = false;
                        allSpeakersButton.IsChecked = false;
                        break;
                    case Data.SpeakerAssignment.Subwoofer:
                        oneSpeakerBox.SelectedIndex = 7;
                        oneSpeakerButton.IsChecked = true;
                        twoSpeakersBox.SelectedIndex = 0;
                        twoSpeakersBox.IsEnabled = false;
                        twoSpeakersButton.IsChecked = false;
                        defaultButton.IsChecked = false;
                        allSpeakersButton.IsChecked = false;
                        break;
                    case Data.SpeakerAssignment.BothFronts:
                        oneSpeakerBox.SelectedIndex = 0;
                        oneSpeakerBox.IsEnabled = false;
                        oneSpeakerButton.IsChecked = false;
                        twoSpeakersBox.SelectedIndex = 0;
                        twoSpeakersButton.IsChecked = true;
                        defaultButton.IsChecked = false;
                        allSpeakersButton.IsChecked = false;
                        break;
                    case Data.SpeakerAssignment.BothRears:
                        oneSpeakerBox.SelectedIndex = 0;
                        oneSpeakerBox.IsEnabled = false;
                        oneSpeakerButton.IsChecked = false;
                        twoSpeakersBox.SelectedIndex = 1;
                        twoSpeakersButton.IsChecked = true;
                        defaultButton.IsChecked = false;
                        allSpeakersButton.IsChecked = false;
                        break;
                    case Data.SpeakerAssignment.BothCenterRears:
                        oneSpeakerBox.SelectedIndex = 0;
                        oneSpeakerBox.IsEnabled = false;
                        oneSpeakerButton.IsChecked = false;
                        twoSpeakersBox.SelectedIndex = 2;
                        twoSpeakersButton.IsChecked = true;
                        defaultButton.IsChecked = false;
                        allSpeakersButton.IsChecked = false;
                        break;
                    case Data.SpeakerAssignment.CenterAndSubwoofer:
                        oneSpeakerBox.SelectedIndex = 0;
                        oneSpeakerBox.IsEnabled = false;
                        oneSpeakerButton.IsChecked = false;
                        twoSpeakersBox.SelectedIndex = 3;
                        twoSpeakersButton.IsChecked = true;
                        defaultButton.IsChecked = false;
                        allSpeakersButton.IsChecked = false;
                        break;
                    case Data.SpeakerAssignment.AllSpeakers:
                        oneSpeakerBox.SelectedIndex = 0;
                        oneSpeakerBox.IsEnabled = false;
                        oneSpeakerButton.IsChecked = false;
                        twoSpeakersBox.SelectedIndex = 0;
                        twoSpeakersButton.IsChecked = false;
                        twoSpeakersBox.IsEnabled = false;
                        defaultButton.IsChecked = false;
                        allSpeakersButton.IsChecked = true;
                        break;
                    case Data.SpeakerAssignment.Default:
                    default:
                        oneSpeakerBox.SelectedIndex = 0;
                        oneSpeakerBox.IsEnabled = false;
                        oneSpeakerButton.IsChecked = false;
                        twoSpeakersBox.SelectedIndex = 0;
                        twoSpeakersButton.IsChecked = false;
                        twoSpeakersBox.IsEnabled = false;
                        defaultButton.IsChecked = true;
                        allSpeakersButton.IsChecked = false;
                        break;
                }
            }
        }

        private void UpdateControls()
        {
            oneSpeakerBox.IsEnabled = (oneSpeakerButton.IsChecked == true) && !m_InPlay;
            twoSpeakersBox.IsEnabled = (twoSpeakersButton.IsChecked == true) && !m_InPlay;
            oneSpeakerButton.IsEnabled = !m_InPlay;
            twoSpeakersButton.IsEnabled = !m_InPlay;
            defaultButton.IsEnabled = !m_InPlay;
            randomButton.IsEnabled = !m_InPlay;
            playButton.IsEnabled = !m_InPlay;
            stopButton.IsEnabled = m_InPlay;
        }

        private void defaultButton_CheckedChanged(object sender, EventArgs e)
        {
            UpdateControls();
        }

        public void UpdateAction()
        {
            Data.SpeakerAssignment assignment = Data.SpeakerAssignment.Default;
            bool random = (randomButton.IsChecked == true);
            if (!random && !(defaultButton.IsChecked == true))
            {
                if ((oneSpeakerButton.IsChecked == true))
                {
                    switch (oneSpeakerBox.SelectedIndex)
                    {
                        case 0:
                            assignment = Data.SpeakerAssignment.LeftFront;
                            break;
                        case 1:
                            assignment = Data.SpeakerAssignment.RightFront;
                            break;
                        case 2:
                            assignment = Data.SpeakerAssignment.Center;
                            break;
                        case 3:
                            assignment = Data.SpeakerAssignment.LeftBack;
                            break;
                        case 4:
                            assignment = Data.SpeakerAssignment.RightBack;
                            break;
                        case 5:
                            assignment = Data.SpeakerAssignment.LeftCenterBack;
                            break;
                        case 6:
                            assignment = Data.SpeakerAssignment.RightCenterBack;
                            break;
                        case 7:
                            assignment = Data.SpeakerAssignment.Subwoofer;
                            break;
                        default:
                            assignment = Data.SpeakerAssignment.Default;
                            break;
                    }
                }
                else if ((twoSpeakersButton.IsChecked == true))
                {
                    switch (twoSpeakersBox.SelectedIndex)
                    {
                        case 0:
                            assignment = Data.SpeakerAssignment.BothFronts;
                            break;
                        case 1:
                            assignment = Data.SpeakerAssignment.BothRears;
                            break;
                        case 2:
                            assignment = Data.SpeakerAssignment.BothCenterRears;
                            break;
                        case 3:
                            assignment = Data.SpeakerAssignment.CenterAndSubwoofer;
                            break;
                        default:
                            assignment = Data.SpeakerAssignment.Default;
                            break;
                    }
                }
                else if ((allSpeakersButton.IsChecked == true))
                {
                    assignment = Data.SpeakerAssignment.AllSpeakers;
                }
            }
            Action.SetData(true, random, assignment);
        }

        private void oneSpeakerButton_CheckedChanged(object sender, EventArgs e)
        {
            UpdateControls();
        }

        private void twoSpeakersButton_CheckedChanged(object sender, EventArgs e)
        {
            UpdateControls();
        }

        private void randomButton_CheckedChanged(object sender, EventArgs e)
        {
            UpdateControls();
        }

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

        private void stopButton_Click(object sender, EventArgs e)
        {
            Actions.Playing.Instance.StopElement(Element);
        }

        private void SpeakersDialog_FormClosing(object sender, WindowClosingEventArgs e)
        {
            if (m_InPlay)
            {
                Actions.Playing.Instance.StopElement(Element);
            }
            // don\'t rely on the "playback finished" callback, it may arrive after the caller committed the change
            m_Preview.Revert();
        }

        private void allSpeakersButton_CheckedChanged(object sender, EventArgs e)
        {
            UpdateControls();
        }


    }
}
