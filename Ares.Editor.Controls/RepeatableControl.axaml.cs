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

using Ares.Data;
using Ares.Editor.Controls;

namespace Ares.Editor.ElementEditors
{
    public partial class RepeatableControl : UserControl
    {
        public RepeatableControl()
        {
            InitializeComponent();
            fixedUnitBox.SelectedIndex = 0;
            randomUnitBox.SelectedIndex = 0;
            fixedDelayUpDown.ValueChanged += fixedDelayUpDown_ValueChanged;
            maxDelayUpDown.ValueChanged += maxDelayUpDown_ValueChanged;
            repeatCountUpDown.ValueChanged += repeatCountUpDown_ValueChanged;
            noLoopButton.IsCheckedChanged += noLoopButton_CheckedChanged;
            loopButton.IsCheckedChanged += loopButton_CheckedChanged;
            fixedUnitBox.SelectionChanged += fixedUnitBox_SelectedIndexChanged;
            randomUnitBox.SelectionChanged += randomUnitBox_SelectedIndexChanged;
        }

        private Ares.Data.IProject m_Project;

        public void SetElement(IRepeatableElement element, Ares.Data.IProject project)
        {
            if (m_Element != null && m_Listening)
            {
                Actions.ElementChanges.Instance.RemoveListener(m_Element.Id, Update);
                m_Listening = false;
            }
            m_Element = element;
            m_Project = project;
            if (m_Element != null)
            {
                Update(element.Id, Actions.ElementChanges.ChangeType.Changed);
                if (this.IsAttachedToVisualTree())
                {
                    Actions.ElementChanges.Instance.AddListener(element.Id, Update);
                    m_Listening = true;
                }
            }
            else
            {
                loopButton.IsChecked = false;
                noLoopButton.IsChecked = true;
                repeatCountUpDown.Value = 1;
                fixedDelayUpDown.Value = 0;
                maxDelayUpDown.Value = 0;
            }
        }

        private void Update(int elementID, Actions.ElementChanges.ChangeType changeType)
        {
            if (listen && changeType == Actions.ElementChanges.ChangeType.Changed)
            {
                listen = false;
                loopButton.IsChecked = m_Element.RepeatCount == -1;
                noLoopButton.IsChecked = m_Element.RepeatCount != -1;
                repeatCountUpDown.Value = m_Element.RepeatCount == -1 ? 1 : m_Element.RepeatCount;
                fixedDelayUpDown.Value = TimeConversion.GetTimeInUnit(m_Element.FixedIntermediateDelay, fixedUnitBox);
                maxDelayUpDown.Value = TimeConversion.GetTimeInUnit(m_Element.MaximumRandomIntermediateDelay, randomUnitBox);
                UpdateControlActivation();
                                listen = true;
            }
        }

        private void Commit()
        {
            if (m_Element == null)
                return;
            listen = false;
            int repeatCount = (loopButton.IsChecked == true) ? -1 : (int)(repeatCountUpDown.Value ?? 0);
            Actions.Action action = Actions.Actions.Instance.LastAction;
            if (action != null && action is Actions.RepeatableElementChangeAction)
            {
                Actions.RepeatableElementChangeAction reca = action as Actions.RepeatableElementChangeAction;
                if (reca.Element == m_Element)
                {
                    reca.SetData(repeatCount, 
                        TimeConversion.GetTimeInMillis(fixedDelayUpDown, fixedUnitBox, m_Element.FixedIntermediateDelay),
                        TimeConversion.GetTimeInMillis(maxDelayUpDown, randomUnitBox, m_Element.MaximumRandomIntermediateDelay));
                    reca.Do(m_Project);
                    listen = true;
                    return;
                }
            }
            Actions.Actions.Instance.AddNew(new Actions.RepeatableElementChangeAction(m_Element,
                repeatCount,
                TimeConversion.GetTimeInMillis(fixedDelayUpDown, fixedUnitBox, m_Element.FixedIntermediateDelay),
                TimeConversion.GetTimeInMillis(maxDelayUpDown, randomUnitBox, m_Element.MaximumRandomIntermediateDelay)), m_Project);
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

        private IRepeatableElement m_Element;
        private bool listen = true;

        private void UpdateControlActivation()
        {
            bool repeat = (loopButton.IsChecked == true) || repeatCountUpDown.Value > 1;
            repeatCountUpDown.IsEnabled = (noLoopButton.IsChecked == true);
            fixedDelayUpDown.IsEnabled = repeat;
            maxDelayUpDown.IsEnabled = repeat;
        }

        private void fixedDelayUpDown_ValueChanged(object sender, EventArgs e)
        {
            if (!listen) return;
            Commit();
        }

        private void maxDelayUpDown_ValueChanged(object sender, EventArgs e)
        {
            if (!listen) return;
            Commit();
        }

        private void noLoopButton_CheckedChanged(object sender, EventArgs e)
        {
            if (!listen) return;
            UpdateControlActivation();
            Commit();
        }

        private void loopButton_CheckedChanged(object sender, EventArgs e)
        {
            if (!listen) return;
            UpdateControlActivation();
            Commit();
        }

        private void repeatCountUpDown_ValueChanged(object sender, EventArgs e)
        {
            if (!listen) return;
            UpdateControlActivation();
            Commit();
        }

        private void fixedUnitBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (m_Element == null)
                return;
            listen = false;
            fixedDelayUpDown.Value = TimeConversion.GetTimeInUnit(m_Element.FixedIntermediateDelay, fixedUnitBox);
            listen = true;
        }

        private void randomUnitBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (m_Element == null)
                return;
            listen = false;
            maxDelayUpDown.Value = TimeConversion.GetTimeInUnit(m_Element.MaximumRandomIntermediateDelay, randomUnitBox);
            listen = true;
        }

    }
}
