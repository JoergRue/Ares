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
    public partial class CutControl : UserControl
    {
        private Ares.Data.IProject m_Project;
        private Ares.Data.IEffectsElement m_Element;
        private bool listen = true;

        public CutControl()
        {
            InitializeComponent();
            cueInActive.IsCheckedChanged += cueInActive_CheckedChanged;
            cueOutActive.IsCheckedChanged += cueOutActive_CheckedChanged;
            cueInTime.LostFocus += cueInTime_Leave;
            cueOutTime.LostFocus += cueOutTime_Leave;
        }

        public void SetEffects(Ares.Data.IEffectsElement element, Ares.Data.IProject project)
        {
            m_Project = project;
            if (m_Element != null && m_Listening)
            {
                Actions.ElementChanges.Instance.RemoveListener(m_Element.Id, Update);
                m_Listening = false;
            }
            m_Element = element;
            if (m_Element != null)
            {
                IsEnabled = true;
                Update(m_Element.Id, Actions.ElementChanges.ChangeType.Changed);
                if (this.IsAttachedToVisualTree())
                {
                    Actions.ElementChanges.Instance.AddListener(m_Element.Id, Update);
                    m_Listening = true;
                }
            }
            else
            {
                IsEnabled = false;
            }

        }

        private void Update(int id, Actions.ElementChanges.ChangeType changeType)
        {
            if (listen && changeType == Actions.ElementChanges.ChangeType.Changed)
            {
                listen = false;

                cueOutActive.IsChecked = m_Element.Effects.CueOut.Active;
                cueInActive.IsChecked = m_Element.Effects.CueIn.Active;
                cueInTime.IsEnabled = (cueInActive.IsChecked == true);
                cueOutTime.IsEnabled = (cueOutActive.IsChecked == true);
                setCueTime(cueOutTime, m_Element.Effects.CueOut.Position);
                setCueTime(cueInTime, m_Element.Effects.CueIn.Position);

                listen = true;
            }
        }

        private void commitCueIn()
        {
            if (m_Element == null)
                return;
            listen = false;
            Actions.Action action = Actions.Actions.Instance.LastAction;
            if (action != null && action is Actions.CueInEffectChangeAction)
            {
                Actions.CueInEffectChangeAction eeca = action as Actions.CueInEffectChangeAction;
                if (eeca.Elements[0] == m_Element)
                {
                    eeca.SetData((cueInActive.IsChecked == true), getCueTime(cueInTime, m_Element.Effects.CueIn.Position));
                    eeca.Do(m_Project);
                    listen = true;
                    return;
                }
            }
            List<Ares.Data.IEffectsElement> elements = new List<Ares.Data.IEffectsElement>();
            elements.Add(m_Element);
            Actions.Actions.Instance.AddNew(new Actions.CueInEffectChangeAction(elements, (cueInActive.IsChecked == true), getCueTime(cueInTime, m_Element.Effects.CueIn.Position)), m_Project);
            listen = true;
        }

        private void commitCueOut()
        {
            if (m_Element == null)
                return;
            listen = false;
            Actions.Action action = Actions.Actions.Instance.LastAction;
            if (action != null && action is Actions.CueOutEffectChangeAction)
            {
                Actions.CueOutEffectChangeAction eeca = action as Actions.CueOutEffectChangeAction;
                if (eeca.Elements[0] == m_Element)
                {
                    eeca.SetData((cueOutActive.IsChecked == true), getCueTime(cueOutTime, m_Element.Effects.CueOut.Position));
                    eeca.Do(m_Project);
                    listen = true;
                    return;
                }
            }
            List<Ares.Data.IEffectsElement> elements = new List<Ares.Data.IEffectsElement>();
            elements.Add(m_Element);
            Actions.Actions.Instance.AddNew(new Actions.CueOutEffectChangeAction(elements, (cueOutActive.IsChecked == true), getCueTime(cueOutTime, m_Element.Effects.CueOut.Position)), m_Project);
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

        private double getCueTime(MaskedTextBox maskedInput, double original)
        {
            try
            {
                DateTime dt = DateTime.ParseExact(maskedInput.Text, "mm:ss:fff", System.Globalization.CultureInfo.InvariantCulture);
                DateTime dt0 = DateTime.ParseExact("00:00:000", "mm:ss:fff", System.Globalization.CultureInfo.InvariantCulture);
                return TimeSpan.FromTicks(
                     dt.Ticks - dt0.Ticks
                 ).TotalSeconds;
            }
            catch (FormatException)
            {
                setCueTime(maskedInput, original);
                return original;
            }
        }

        private void setCueTime(MaskedTextBox maskedInput, double cueTime)
        {
            TimeSpan ts = TimeSpan.FromSeconds(cueTime);
            maskedInput.Text = new DateTime(ts.Ticks).ToString("mm:ss:fff");
        }

        private void cueInActive_CheckedChanged(object sender, EventArgs e)
        {
            if (listen)
            {
                commitCueIn();
                cueInTime.IsEnabled = (cueInActive.IsChecked == true);
            }
        }

        private void cueOutActive_CheckedChanged(object sender, EventArgs e)
        {
            if (listen)
            {
                commitCueOut();
                cueOutTime.IsEnabled = (cueOutActive.IsChecked == true);
            }
        }

        private void cueInTime_Leave(object sender, EventArgs e)
        {
            if (listen)
                commitCueIn();
        }


        private void cueOutTime_Leave(object sender, EventArgs e)
        {
            if (listen)
                commitCueOut();
        }

    }
}
