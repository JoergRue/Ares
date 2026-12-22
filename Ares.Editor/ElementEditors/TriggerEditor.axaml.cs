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
using Ares.ModelInfo;

namespace Ares.Editor.ElementEditors
{
    partial class TriggerEditor : EditorBase
    {
        public TriggerEditor()
            : this(null)
        {
        }

        public TriggerEditor(Ares.Data.IProject project)
        {
            InitializeComponent();
            m_Project = project;
            ToolTip.SetTip(allCrossFadeButton, StringResources.SetFadingForAll);
            ToolTip.SetTip(allSoundsFadeButton, StringResources.SetFadingForAll);
            selectKeyButton.Click += button1_Click;
            allSoundsFadeButton.Click += allSoundsFadeButton_Click;
            fadeOutSoundsUpDown.ValueChanged += fadeOutSoundsUpDown_ValueChanged;
            fadeOutSoundsBox.IsCheckedChanged += fadeOutSoundsBox_CheckedChanged;
            crossFadeButton.IsCheckedChanged += crossFadingBox_CheckedChanged;
            fadeButton.IsCheckedChanged += crossFadingBox_CheckedChanged;
            noFadeButton.IsCheckedChanged += crossFadingBox_CheckedChanged;
            allCrossFadeButton.Click += allCrossFadeButton_Click;
            crossFadingUpDown.ValueChanged += crossFadingUpDown_ValueChanged;
            stopMusicBox.IsCheckedChanged += stopMusicBox_CheckedChanged;
            stopSoundsBox.IsCheckedChanged += stopSoundsBox_CheckedChanged;
            hideInPlayerBox.IsCheckedChanged += checkBox1_CheckedChanged;
        }

        private readonly Dialogs.ErrorProvider errorProvider = new Dialogs.ErrorProvider();

        /// <summary>The selected key (virtual-key code), -1 for none.</summary>
        private int m_KeyCode = -1;

        private void SetKeyCode(int keyCode)
        {
            m_KeyCode = keyCode;
            selectKeyButton.Content = keyCode == -1 ? StringResources.NoKey : KeyCodes.GetName(keyCode);
        }

        protected override void OnClosed()
        {
            if (m_Element != null)
            {
                Actions.ElementChanges.Instance.RemoveListener(m_Element.Id, Update);
                Actions.ElementChanges.Instance.RemoveListener(-1, Update);
            }
            base.OnClosed();
        }

        private Ares.Data.IModeElement m_Element;
        private Ares.Data.IProject m_Project;

        public void SetElement(Ares.Data.IModeElement element)
        {
            m_Element = element;
            ElementId = element.Id;
            UpdateTitle();
            UpdateData();
            Actions.ElementChanges.Instance.AddListener(-1, Update);
            Actions.ElementChanges.Instance.AddListener(element.Id, Update);
        }

        private void Update(int elementID, Actions.ElementChanges.ChangeType changeType)
        {
            if (elementID != ElementId)
            {
                if (changeType == Actions.ElementChanges.ChangeType.Changed)
                {
                    listen = false;
                    UpdateTriggerDesc();
                    listen = true;
                }
                else if (changeType == Actions.ElementChanges.ChangeType.TriggerChanged)
                {
                    UpdateErrorProvider();
                }
            }
            else
            {
                if (changeType == Actions.ElementChanges.ChangeType.Renamed)
                    UpdateTitle();
                else if (changeType == Actions.ElementChanges.ChangeType.TriggerChanged)
                    UpdateData();
                else if (changeType == Actions.ElementChanges.ChangeType.Removed)
                    Close();
            }
        }

        private void UpdateTitle()
        {
            this.Text = String.Format(StringResources.TriggerEditorTitle, m_Element.Title);
        }

        private void UpdateData()
        {
            listen = false;

            Ares.Data.ITrigger trigger = m_Element.Trigger;
            if (trigger != null)
            {
                if (trigger.TriggerType == Data.TriggerType.Key)
                {
                    Ares.Data.IKeyTrigger keyTrigger = trigger as Ares.Data.IKeyTrigger;
                    SetKeyCode(keyTrigger.KeyCode);
                }
                else
                {
                    SetKeyCode(-1);
                }
                stopMusicBox.IsChecked = trigger.StopMusic;
                stopSoundsBox.IsChecked = trigger.StopSounds;
                crossFadeButton.IsChecked = trigger.CrossFadeMusic;
                fadeButton.IsChecked = trigger.FadeMusic;
                noFadeButton.IsChecked = !trigger.FadeMusic && !trigger.CrossFadeMusic;
                crossFadingUpDown.Value = trigger.FadeMusicTime;
                fadeOutSoundsBox.IsChecked = trigger.FadeSounds;
                fadeOutSoundsUpDown.Value = trigger.FadeSoundTime;
            }
            else
            {
                SetKeyCode(-1);
                stopMusicBox.IsChecked = false;
                stopSoundsBox.IsChecked = false;
                crossFadeButton.IsChecked = false;
                fadeButton.IsChecked = false;
                noFadeButton.IsChecked = true;
                crossFadingUpDown.Value = 0;
                fadeOutSoundsBox.IsChecked = false;
                fadeOutSoundsBox.IsEnabled = false;
                fadeOutSoundsUpDown.Value = 0;
            }
            UpdateTriggerDesc();
            UpdateErrorProvider();
            hideInPlayerBox.IsChecked = !m_Element.IsVisibleInPlayer;

            listen = true;
        }

        private void UpdateErrorProvider()
        {
            int keyCode = GetCurrentKeyCode();
            if (keyCode == -1)
            {
                errorProvider.SetError(selectKeyButton, String.Empty);
            }
            else
            {
                errorProvider.SetError(selectKeyButton, Ares.CommonGUI.KeyChecks.GetErrorForKey(m_Project, m_Element, keyCode));
            }
        }

        private int GetCurrentKeyCode()
        {
            return m_KeyCode;
        }

        private void UpdateTriggerDesc()
        {
            if (m_Element.IsEndless())
            {
                triggerDescLabel.Text = StringResources.ElementIsEndless;
            }
            else
            {
                triggerDescLabel.Text = StringResources.ElementIsSingle;
            }
            if (m_Element.AlwaysStartsMusic())
            {
                stopMusicBox.IsChecked = true;
                stopMusicBox.IsEnabled = false;
                stopMusicLabel.IsVisible = true;
            }
            else
            {
                stopMusicBox.IsEnabled = true;
                stopMusicLabel.IsVisible = false;
            }
            crossFadeButton.IsEnabled = (stopMusicBox.IsChecked == true);
            fadeButton.IsEnabled = (stopMusicBox.IsChecked == true);
            noFadeButton.IsEnabled = (stopMusicBox.IsChecked == true);
            crossFadingUpDown.IsEnabled = (stopMusicBox.IsChecked == true) && ((crossFadeButton.IsChecked == true) || (fadeButton.IsChecked == true));
            allCrossFadeButton.IsEnabled = (stopMusicBox.IsChecked == true);
            fadeOutSoundsBox.IsEnabled = (stopSoundsBox.IsChecked == true) && (!(stopMusicBox.IsChecked == true) || !(crossFadeButton.IsChecked == true));
            fadeOutSoundsUpDown.IsEnabled = (stopSoundsBox.IsChecked == true) && fadeOutSoundsBox.IsEnabled && (fadeOutSoundsBox.IsChecked == true);
            allSoundsFadeButton.IsEnabled = (stopSoundsBox.IsChecked == true);
        }

        private void Commit()
        {
            if (m_KeyCode != -1)
            {
                Ares.Data.IKeyTrigger trigger = Ares.Data.DataModule.ElementFactory.CreateKeyTrigger();
                trigger.KeyCode = GetCurrentKeyCode();
                trigger.StopMusic = (stopMusicBox.IsChecked == true);
                trigger.StopSounds = (stopSoundsBox.IsChecked == true);
                trigger.CrossFadeMusic = (crossFadeButton.IsChecked == true);
                trigger.FadeMusic = (fadeButton.IsChecked == true);
                trigger.FadeMusicTime = (Int32)(crossFadingUpDown.Value ?? 0);
                trigger.FadeSounds = (fadeOutSoundsBox.IsChecked == true);
                trigger.FadeSoundTime = (Int32)(fadeOutSoundsUpDown.Value ?? 0);
                Ares.Editor.Actions.Actions.Instance.AddNew(new Ares.Editor.Actions.SetModeElementTriggerAction(m_Element, trigger), m_Project);
            }
            else
            {
                Ares.Data.ITrigger trigger = Ares.Data.DataModule.ElementFactory.CreateNoTrigger();
                trigger.StopMusic = (stopMusicBox.IsChecked == true);
                trigger.StopSounds = (stopSoundsBox.IsChecked == true);
                trigger.CrossFadeMusic = (crossFadeButton.IsChecked == true);
                trigger.FadeMusic = (fadeButton.IsChecked == true);
                trigger.FadeMusicTime = (Int32)(crossFadingUpDown.Value ?? 0);
                trigger.FadeSounds = (fadeOutSoundsBox.IsChecked == true);
                trigger.FadeSoundTime = (Int32)(fadeOutSoundsUpDown.Value ?? 0);
                Ares.Editor.Actions.Actions.Instance.AddNew(new Ares.Editor.Actions.SetModeElementTriggerAction(m_Element, trigger), m_Project);
            }
        }

        private void stopSoundsBox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!listen)
                return;
            Commit();
            fadeOutSoundsBox.IsEnabled = (stopSoundsBox.IsChecked == true) && (!(stopMusicBox.IsChecked == true) || !(crossFadeButton.IsChecked == true));
            fadeOutSoundsUpDown.IsEnabled = (stopSoundsBox.IsChecked == true) && (fadeOutSoundsBox.IsChecked == true);
            allSoundsFadeButton.IsEnabled = (stopSoundsBox.IsChecked == true);
        }

        private async void SelectKey()
        {
            var (result, keyCode) = await Dialogs.KeyDialog.Show(this);
            if (result != DialogResult.Cancel)
            {
                if (keyCode == (int)Ares.Data.Keys.Delete)
                {
                    SetKeyCode(-1);
                }
                else
                {
                    SetKeyCode(keyCode);
                }
                UpdateErrorProvider();
                Commit();
            }
        }

        private bool listen = true;

        private void stopMusicBox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!listen)
                return;
            Commit();
            crossFadeButton.IsEnabled = (stopMusicBox.IsChecked == true);
            fadeButton.IsEnabled = (stopMusicBox.IsChecked == true);
            noFadeButton.IsEnabled = (stopMusicBox.IsChecked == true);
            crossFadingUpDown.IsEnabled = (stopMusicBox.IsChecked == true) && ((crossFadeButton.IsChecked == true) || (fadeButton.IsChecked == true));
            allCrossFadeButton.IsEnabled = (stopMusicBox.IsChecked == true);
            fadeOutSoundsBox.IsEnabled = !(stopMusicBox.IsChecked == true) || !(crossFadeButton.IsChecked == true);
            fadeOutSoundsUpDown.IsEnabled = (stopSoundsBox.IsChecked == true) && fadeOutSoundsBox.IsEnabled && (fadeOutSoundsBox.IsChecked == true);
            if ((stopMusicBox.IsChecked == true) && (crossFadeButton.IsChecked == true))
                fadeOutSoundsBox.IsChecked = false;
        }

        private void button1_Click(object sender, RoutedEventArgs e)
        {
            SelectKey();
        }

        private void crossFadingBox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!listen)
                return;
            crossFadingUpDown.IsEnabled = (stopMusicBox.IsChecked == true) && ((crossFadeButton.IsChecked == true) || (fadeButton.IsChecked == true));
            allCrossFadeButton.IsEnabled = (stopMusicBox.IsChecked == true);
            if ((crossFadeButton.IsChecked == true))
            {
                fadeOutSoundsBox.IsChecked = false;
                fadeOutSoundsBox.IsEnabled = false;
                fadeOutSoundsUpDown.IsEnabled = false;
            }
            else
            {
                fadeOutSoundsBox.IsEnabled = true;
                fadeOutSoundsUpDown.IsEnabled = (stopSoundsBox.IsChecked == true) && (fadeOutSoundsBox.IsChecked == true);
            }
            Commit();
        }

        private void crossFadingUpDown_ValueChanged(object sender, RoutedEventArgs e)
        {
            if (!listen)
                return;
            Commit();
        }

        private void allCrossFadeButton_Click(object sender, RoutedEventArgs e)
        {
            Ares.Editor.Actions.Actions.Instance.AddNew(new Ares.Editor.Actions.SetAllTriggerMusicFadingAction(
                (fadeButton.IsChecked == true), (crossFadeButton.IsChecked == true), (int)(crossFadingUpDown.Value ?? 0), m_Project), m_Project);
        }

        private void checkBox1_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!listen)
                return;
            Ares.Editor.Actions.Actions.Instance.AddNew(new Ares.Editor.Actions.SetModeElementVisibleAction(
                m_Element, !(hideInPlayerBox.IsChecked == true)), m_Project);
        }

        private void fadeOutSoundsBox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!listen)
                return;
            fadeOutSoundsUpDown.IsEnabled = (stopSoundsBox.IsChecked == true) && fadeOutSoundsBox.IsEnabled && (fadeOutSoundsBox.IsChecked == true);
            allSoundsFadeButton.IsEnabled = (stopSoundsBox.IsChecked == true);
            Commit();
        }

        private void fadeOutSoundsUpDown_ValueChanged(object sender, RoutedEventArgs e)
        {
            if (!listen)
                return;
            Commit();
        }

        private void allSoundsFadeButton_Click(object sender, RoutedEventArgs e)
        {
            Ares.Editor.Actions.Actions.Instance.AddNew(new Ares.Editor.Actions.SetAllTriggerSoundFadingAction(
                (fadeOutSoundsBox.IsChecked == true), (int)(fadeOutSoundsUpDown.Value ?? 0), m_Project), m_Project);
        }


    }
}
