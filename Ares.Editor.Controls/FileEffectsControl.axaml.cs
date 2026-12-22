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
using Avalonia.VisualTree;
using Ares.Data;

namespace Ares.Editor.Controls
{
    public partial class FileEffectsControl : UserControl
    {
        public FileEffectsControl()
        {
            InitializeComponent();
            foreach (var (box, button, allButton, onBox, onButton, onAll) in new (CheckBox, Button, Button, EventHandler<RoutedEventArgs>, EventHandler<RoutedEventArgs>, EventHandler<RoutedEventArgs>)[] {
                (balanceBox, balanceButton, allBalanceButton, balanceBox_CheckedChanged, balanceButton_Click, allBalanceButton_Click),
                (pitchBox, pitchButton, allPitchButton, pitchBox_CheckedChanged, pitchButton_Click, allPitchButton_Click),
                (volumeBox, volumeButton, allVolumeButton, volumeBox_CheckedChanged, volumeButton_Click, allVolumeButton_Click),
                (reverbBox, reverbButton, allReverbButton, reverbBox_CheckedChanged, reverbButton_Click, allReverbButton_Click),
                (speakerBox, speakerButton, allSpeakerButton, speakerBox_CheckedChanged, speakerButton_Click, allSpeakerButton_Click),
                (tempoBox, tempoButton, allTempoButton, tempoBox_CheckedChanged, tempoButton_Click, allTempoButton_Click) })
            {
                box.IsCheckedChanged += onBox;
                button.Click += onButton;
                allButton.Click += onAll;
                ToolTip.SetTip(allButton, StringResources.ForAllFileElements);
            }
        }

        private Ares.Data.IFileElement m_Element;
        private List<Ares.Data.IFileElement> m_ElementList;
        private bool listen = true;
        private Ares.Data.IGeneralElementContainer m_Container;
        private Ares.Data.IProject m_Project;

        public void SetContainer(Ares.Data.IGeneralElementContainer container, Ares.Data.IProject project)
        {
            m_Container = container;
            m_Project = project;
        }

        public void SetEffects(Ares.Data.IFileElement element)
        {
            if (m_Element != null && m_Listening)
            {
                Actions.ElementChanges.Instance.RemoveListener(m_Element.Id, Update);
                m_Listening = false;
            }
            m_Element = element;
            m_ElementList = new List<IFileElement>();
            m_ElementList.Add(m_Element);
            if (m_Element != null)
            {
                Update(m_Element.Id, Actions.ElementChanges.ChangeType.Changed);
                if (this.IsAttachedToVisualTree())
                {
                    Actions.ElementChanges.Instance.AddListener(m_Element.Id, Update);
                    m_Listening = true;
                }
                pitchButton.IsEnabled = true;
                allPitchButton.IsEnabled = true;
                balanceButton.IsEnabled = true;
                allBalanceButton.IsEnabled = true;
                volumeButton.IsEnabled = true;
                allVolumeButton.IsEnabled = true;
                speakerButton.IsEnabled = true;
                allSpeakerButton.IsEnabled = true;
                reverbButton.IsEnabled = true;
                allReverbButton.IsEnabled = true;
                tempoButton.IsEnabled = true;
                allTempoButton.IsEnabled = true;
            }
            else
            {
                pitchBox.IsChecked = false;
                pitchButton.IsEnabled = false;
                allPitchButton.IsEnabled = false;
                balanceButton.IsEnabled = false;
                allBalanceButton.IsEnabled = false;
                volumeButton.IsEnabled = false;
                allVolumeButton.IsEnabled = false;
                speakerButton.IsEnabled = false;
                allSpeakerButton.IsEnabled = false;
                reverbButton.IsEnabled = false;
                allReverbButton.IsEnabled = false;
                tempoButton.IsEnabled = false;
                allTempoButton.IsEnabled = false;
            }
        }

        private void Update(int id, Actions.ElementChanges.ChangeType changeType)
        {
            if (listen && changeType == Actions.ElementChanges.ChangeType.Changed)
            {
                listen = false;
                pitchBox.IsChecked = m_Element.Effects.Pitch.Active;
                balanceBox.IsChecked = m_Element.Effects.Balance.Active;
                volumeBox.IsChecked = m_Element.Effects.VolumeDB.Active;
                speakerBox.IsChecked = m_Element.Effects.SpeakerAssignment.Active;
                reverbBox.IsChecked = m_Element.Effects.Reverb.Active;
                tempoBox.IsChecked = m_Element.Effects.Tempo.Active;
                listen = true;
            }
        }


        // Listens to element changes only while shown; the element may have changed in between.
        protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            if (m_Element != null && !m_Listening)
            {
                Actions.ElementChanges.Instance.AddListener(m_Element.Id, Update);
                m_Listening = true;
                Update(m_Element.Id, Actions.ElementChanges.ChangeType.Changed);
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

        private void pitchBox_CheckedChanged(object sender, EventArgs e)
        {
            if (!listen)
                return;
            IIntEffect effect = m_Element.Effects.Pitch;
            List<IIntEffect> effects = new List<IIntEffect>();
            effects.Add(effect);
            Actions.Actions.Instance.AddNew(new Actions.IntEffectChangeAction(m_ElementList, effects,
                (pitchBox.IsChecked == true), effect.Random, effect.FixValue, effect.MinRandomValue, effect.MaxRandomValue), m_Project);
        }

        private async void pitchButton_Click(object sender, EventArgs e)
        {
            PitchDialog dialog = new PitchDialog(m_ElementList, m_Project);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                dialog.UpdateAction();
                Actions.Actions.Instance.AddNew(dialog.Action, m_Project);
            }
        }

        private void allPitchButton_Click(object sender, EventArgs e)
        {
            IIntEffect effect = m_Element.Effects.Pitch;
            Actions.Actions.Instance.AddNew(new Actions.AllFileElementsPitchChangeAction(m_Container,
                (pitchBox.IsChecked == true), effect.Random, effect.FixValue, effect.MinRandomValue, effect.MaxRandomValue), m_Project);
        }

        private void balanceBox_CheckedChanged(object sender, EventArgs e)
        {
            if (!listen)
                return;
            Actions.Actions.Instance.AddNew(new Actions.BalanceChangeAction(m_ElementList, (balanceBox.IsChecked == true)), m_Project);
        }

        private async void balanceButton_Click(object sender, EventArgs e)
        {
            BalanceDialog dialog = new BalanceDialog(m_ElementList, m_Project);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                dialog.UpdateAction();
                Actions.Actions.Instance.AddNew(dialog.Action, m_Project);
            }
        }

        private void allBalanceButton_Click(object sender, EventArgs e)
        {
            IBalanceEffect effect = m_Element.Effects.Balance;
            Actions.Actions.Instance.AddNew(new Actions.AllFileElementsBalanceChangeAction(m_Container, effect), m_Project);
        }

        private void volumeBox_CheckedChanged(object sender, EventArgs e)
        {
            if (!listen)
                return;
            IIntEffect effect = m_Element.Effects.VolumeDB;
            List<IIntEffect> effects = new List<IIntEffect>();
            effects.Add(effect);
            Actions.Actions.Instance.AddNew(new Actions.IntEffectChangeAction(m_ElementList, effects,
                (volumeBox.IsChecked == true), effect.Random, effect.FixValue, effect.MinRandomValue, effect.MaxRandomValue), m_Project);
        }

        private async void volumeButton_Click(object sender, EventArgs e)
        {
            VolumeDBDialog dialog = new VolumeDBDialog(m_ElementList, m_Project);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                dialog.UpdateAction();
                Actions.Actions.Instance.AddNew(dialog.Action, m_Project);
            }
        }

        private void allVolumeButton_Click(object sender, EventArgs e)
        {
            IIntEffect effect = m_Element.Effects.VolumeDB;
            Actions.Actions.Instance.AddNew(new Actions.AllFileElementsVolumeDBChangeAction(m_Container,
                (volumeBox.IsChecked == true), effect.Random, effect.FixValue, effect.MinRandomValue, effect.MaxRandomValue), m_Project);
        }

        private void speakerBox_CheckedChanged(object sender, EventArgs e)
        {
            if (!listen)
                return;
            ISpeakerAssignmentEffect effect = m_Element.Effects.SpeakerAssignment;
            Actions.Actions.Instance.AddNew(new Actions.SpeakerChangeAction(m_ElementList, (speakerBox.IsChecked == true),
                effect.Random, effect.Assignment), m_Project);
        }

        private async void speakerButton_Click(object sender, EventArgs e)
        {
            SpeakersDialog dialog = new SpeakersDialog(m_ElementList, m_Project);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                dialog.UpdateAction();
                Actions.Actions.Instance.AddNew(dialog.Action, m_Project);
            }
        }

        private void allSpeakerButton_Click(object sender, EventArgs e)
        {
            ISpeakerAssignmentEffect effect = m_Element.Effects.SpeakerAssignment;
            Actions.Actions.Instance.AddNew(new Actions.AllFileElementsSpeakerChangeAction(m_Container,
                (speakerBox.IsChecked == true), effect.Random, effect.Assignment), m_Project);
        }

        private void reverbBox_CheckedChanged(object sender, EventArgs e)
        {
            if (!listen)
                return;
            Actions.Actions.Instance.AddNew(new Actions.ReverbEffectChangeAction(m_ElementList, (reverbBox.IsChecked == true)), m_Project);
        }

        private async void reverbButton_Click(object sender, EventArgs e)
        {
            ReverbDialog dialog = new ReverbDialog(m_ElementList, m_Project);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                dialog.UpdateAction();
                Actions.Actions.Instance.AddNew(dialog.Action, m_Project);
            }
        }

        private void allReverbButton_Click(object sender, EventArgs e)
        {
            Actions.Actions.Instance.AddNew(new Actions.AllFileElementsReverbChangeAction(m_Container,
                m_Element.Effects.Reverb), m_Project);
        }

        private async void tempoButton_Click(object sender, EventArgs e)
        {
            TempoDialog dialog = new TempoDialog(m_ElementList, m_Project);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                dialog.UpdateAction();
                Actions.Actions.Instance.AddNew(dialog.Action, m_Project);
            }
        }

        private void allTempoButton_Click(object sender, EventArgs e)
        {
            IIntEffect effect = m_Element.Effects.Tempo;
            Actions.Actions.Instance.AddNew(new Actions.AllFileElementsTempoChangeAction(m_Container,
                (tempoBox.IsChecked == true), effect.Random, effect.FixValue, effect.MinRandomValue, effect.MaxRandomValue), m_Project);
        }

        private void tempoBox_CheckedChanged(object sender, EventArgs e)
        {
            if (!listen)
                return;
            IIntEffect effect = m_Element.Effects.Tempo;
            List<IIntEffect> effects = new List<IIntEffect>();
            effects.Add(effect);
            Actions.Actions.Instance.AddNew(new Actions.IntEffectChangeAction(m_ElementList, effects,
                (tempoBox.IsChecked == true), effect.Random, effect.FixValue, effect.MinRandomValue, effect.MaxRandomValue), m_Project);
        }
    }
}
