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
    public partial class FileVolumeControl : UserControl
    {
        public FileVolumeControl()
        {
            InitializeComponent();
            volumeBar.ValueChanged += volumeBar_ValueChanged;
            allVolumeButton.Click += allVolumeButton_Click;
            fadeInUpDown.ValueChanged += fadeInUpDown_ValueChanged;
            allFadeInButton.Click += allFadeInButton_Click;
            fadeOutUpDown.ValueChanged += fadeOutUpDown_ValueChanged;
            allFadeOutButton.Click += allFadeOutButton_Click;
            fadeInUnitBox.SelectionChanged += fadeInUnitBox_SelectedIndexChanged;
            fadeOutUnitBox.SelectionChanged += fadeOutUnitBox_SelectedIndexChanged;
            fixedVolumeButton.IsCheckedChanged += fixedVolumeButton_CheckedChanged;
            randomButton.IsCheckedChanged += randomButton_CheckedChanged;
            minRandomUpDown.ValueChanged += minRandomUpDown_ValueChanged;
            maxRandomUpDown.ValueChanged += maxRandomUpDown_ValueChanged;
            crossFadingBox.IsCheckedChanged += crossFadingBox_CheckedChanged;
            allCrossFadeButton.Click += allCrossFadeButton_Click;
            ToolTip.SetTip(allVolumeButton, StringResources.ForAllFileElements);
            ToolTip.SetTip(allFadeInButton, StringResources.ForAllFileElements);
            ToolTip.SetTip(allFadeOutButton, StringResources.ForAllFileElements);
            ToolTip.SetTip(allCrossFadeButton, StringResources.ForAllFileElements);
            fadeInUnitBox.SelectedIndex = 0;
            fadeOutUnitBox.SelectedIndex = 0;
            ToolTip.SetTip(crossFadingBox, StringResources.CrossfadingTooltip);
        }

        private Ares.Data.IProject m_Project;

        public void SetContainer(Ares.Data.IGeneralElementContainer container, Ares.Data.IProject project)
        {
            m_Container = container;
            bool hasContainer = (m_Container != null);
            allFadeInButton.IsEnabled = hasContainer;
            allFadeOutButton.IsEnabled = hasContainer;
            allVolumeButton.IsEnabled = hasContainer;
            allCrossFadeButton.IsEnabled = hasContainer;
            allFadeInButton.IsVisible = hasContainer;
            allFadeOutButton.IsVisible = hasContainer;
            allVolumeButton.IsVisible = hasContainer;
            allCrossFadeButton.IsVisible = hasContainer;
            m_Project = project;
        }

        public void SetEffects(Ares.Data.IEffectsElement element)
        {
            if (m_Element != null && m_Listening)
            {
                Actions.ElementChanges.Instance.RemoveListener(m_Element.Id, Update);
                m_Listening = false;
            }
            m_Element = element;
            if (m_Element != null)
            {
                Update(m_Element.Id, Actions.ElementChanges.ChangeType.Changed);
                if (this.IsAttachedToVisualTree())
                {
                    Actions.ElementChanges.Instance.AddListener(m_Element.Id, Update);
                    m_Listening = true;
                }
                if (m_Element is Ares.Data.IWebRadioElement)
                {
                    fadeOutUnitBox.IsEnabled = false;
                    fadeOutUpDown.IsEnabled = false;
                }
            }
            else
            {
                volumeBar.Value = 100;
                fadeInUpDown.Value = 0;
                fadeOutUpDown.Value = 0;
            }
        }

        private void Update(int id, Actions.ElementChanges.ChangeType changeType)
        {
            if (listen && changeType == Actions.ElementChanges.ChangeType.Changed)
            {
                listen = false;
                fixedVolumeButton.IsChecked = !m_Element.Effects.HasRandomVolume;
                randomButton.IsChecked = m_Element.Effects.HasRandomVolume;
                volumeBar.Value = m_Element.Effects.Volume;
                minRandomUpDown.Value = m_Element.Effects.MinRandomVolume;
                maxRandomUpDown.Value = m_Element.Effects.MaxRandomVolume;
                fadeInUpDown.Value = TimeConversion.GetTimeInUnit(m_Element.Effects.FadeInTime, fadeInUnitBox);
                fadeOutUpDown.Value = TimeConversion.GetTimeInUnit(m_Element.Effects.FadeOutTime, fadeOutUnitBox);
                crossFadingBox.IsEnabled = m_Element.Effects.FadeOutTime > 0;
                crossFadingBox.IsChecked = m_Element.Effects.CrossFading;

                listen = true;
            }
        }

        private void Commit()
        {
            if (m_Element == null)
                return;
            listen = false;
            Actions.Action action = Actions.Actions.Instance.LastAction;
            if (action != null && action is Actions.ElementVolumeEffectsChangeAction)
            {
                Actions.ElementVolumeEffectsChangeAction eeca = action as Actions.ElementVolumeEffectsChangeAction;
                // an action for several files (Effects > Volume dialog) must not be merged into, it would apply this file's values to all of them
                if (eeca.Elements.Count == 1 && eeca.Elements[0] == m_Element)
                {
                    eeca.SetData(
                        (randomButton.IsChecked == true),
                        (int)volumeBar.Value, 
                        (int)(minRandomUpDown.Value ?? 0),
                        (int)(maxRandomUpDown.Value ?? 0),
                        TimeConversion.GetTimeInMillis(fadeInUpDown, fadeInUnitBox, m_Element.Effects.FadeInTime), 
                        TimeConversion.GetTimeInMillis(fadeOutUpDown, fadeOutUnitBox, m_Element.Effects.FadeOutTime),
                        (crossFadingBox.IsChecked == true));
                    eeca.Do(m_Project);
                    listen = true;
                    return;
                }
            }
            List<Ares.Data.IEffectsElement> elements = new List<Ares.Data.IEffectsElement>();
            elements.Add(m_Element);
            Actions.Actions.Instance.AddNew(new Actions.ElementVolumeEffectsChangeAction(elements,
                (randomButton.IsChecked == true),
                (int)volumeBar.Value,
                (int)(minRandomUpDown.Value ?? 0),
                (int)(maxRandomUpDown.Value ?? 0),
                TimeConversion.GetTimeInMillis(fadeInUpDown, fadeInUnitBox, m_Element.Effects.FadeInTime),
                TimeConversion.GetTimeInMillis(fadeOutUpDown, fadeOutUnitBox, m_Element.Effects.FadeOutTime),
                (crossFadingBox.IsChecked == true))
              , m_Project);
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

        private Ares.Data.IEffectsElement m_Element;
        private bool listen = true;

        private void volumeBar_ValueChanged(object sender, EventArgs e)
        {
            if (!listen)
                return;
            Commit();
        }

        private void allVolumeButton_Click(object sender, EventArgs e)
        {
            if (m_Element == null || m_Container == null)
                return;
            listen = false;
            Actions.Actions.Instance.AddNew(new Actions.AllFileElementsVolumeChangeAction(m_Container, 
                (randomButton.IsChecked == true),
                (int)volumeBar.Value,
                (int)(minRandomUpDown.Value ?? 0),
                (int)(maxRandomUpDown.Value ?? 0)), m_Project);
            listen = true;
        }

        private Ares.Data.IGeneralElementContainer m_Container;

        private void allFadeInButton_Click(object sender, EventArgs e)
        {
            if (m_Element == null || m_Container == null)
                return;
            listen = false;
            Actions.Actions.Instance.AddNew(new Actions.AllFileElementsFadingChangeAction(m_Container,
                TimeConversion.GetTimeInMillis(fadeInUpDown, fadeInUnitBox, m_Element.Effects.FadeInTime), true), m_Project);
            listen = true;
        }

        private void allFadeOutButton_Click(object sender, EventArgs e)
        {
            if (m_Element == null || m_Container == null)
                return;
            listen = false;
            Actions.Actions.Instance.AddNew(new Actions.AllFileElementsFadingChangeAction(m_Container,
                TimeConversion.GetTimeInMillis(fadeOutUpDown, fadeOutUnitBox, m_Element.Effects.FadeOutTime), false), m_Project);
            listen = true;
        }

        private void allCrossFadeButton_Click(object sender, EventArgs e)
        {
            if (m_Element == null || m_Container == null)
                return;
            listen = false;
            Actions.Actions.Instance.AddNew(new Actions.AllFileElementsCrossFadingChangeAction(m_Container,
                (crossFadingBox.IsChecked == true)), m_Project);
            listen = true;
        }

        private void fadeInUpDown_ValueChanged(object sender, EventArgs e)
        {
            if (!listen)
                return;
            Commit();
        }

        private void fadeOutUpDown_ValueChanged(object sender, EventArgs e)
        {
            if (!listen)
                return;
            crossFadingBox.IsEnabled = fadeOutUpDown.Value > 0;
            Commit();
        }

        private void fadeInUnitBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (m_Element == null)
                return;
            listen = false;
            fadeInUpDown.Value = TimeConversion.GetTimeInUnit(m_Element.Effects.FadeInTime, fadeInUnitBox);
            listen = true;
        }

        private void fadeOutUnitBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (m_Element == null)
                return;
            listen = false;
            fadeOutUpDown.Value = TimeConversion.GetTimeInUnit(m_Element.Effects.FadeOutTime, fadeOutUnitBox);
            listen = true;
        }

        private void fixedVolumeButton_CheckedChanged(object sender, EventArgs e)
        {
            ChangeRandom();
        }

        private void ChangeRandom()
        {
            bool fixedVol = (fixedVolumeButton.IsChecked == true);
            volumeBar.IsEnabled = fixedVol;
            minRandomUpDown.IsEnabled = !fixedVol;
            maxRandomUpDown.IsEnabled = !fixedVol;
            if (listen)
                Commit();
        }

        private void minRandomUpDown_ValueChanged(object sender, EventArgs e)
        {
            if (minRandomUpDown.Value > maxRandomUpDown.Value)
            {
                maxRandomUpDown.Value = minRandomUpDown.Value;
            }
            if (listen)
                Commit();
        }

        private void maxRandomUpDown_ValueChanged(object sender, EventArgs e)
        {
            if (maxRandomUpDown.Value < minRandomUpDown.Value)
            {
                minRandomUpDown.Value = maxRandomUpDown.Value;
            }
            if (listen)
                Commit();
        }

        private void randomButton_CheckedChanged(object sender, EventArgs e)
        {
            ChangeRandom();
        }

        private void crossFadingBox_CheckedChanged(object sender, EventArgs e)
        {
            if (listen)
                Commit();
        }

    }
}
