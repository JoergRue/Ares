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

namespace Ares.Editor.Actions
{
    public class Actions
    {
        public static Actions Instance 
        { 
            get 
            { 
                if (s_Instance == null) 
                    s_Instance = new Actions(); 
                return s_Instance; 
            } 
        }

        public Action LastAction
        {
            get
            {
                // An undone or saved action must not be merged into; after an undo or a save the next edit must be a new action.
                bool hasUndoneActions = m_Index < m_Actions.Count;
                bool isSaved = m_Index == m_NoChangeIndex;
                return (m_Index > 0 && !hasUndoneActions && !isSaved && !m_ChangedSinceLastAction) ? m_Actions[m_Index - 1] : null;
            }
        }

        public void AddNew(Action action, Ares.Data.IProject project)
        {
            if (m_Actions.Count > m_Index)
            {
                if (m_NoChangeIndex > m_Index)
                {
                    // the saved state is among the discarded actions and can't be reached again
                    m_NoChangeIndex = -1;
                }
                m_Actions.RemoveRange(m_Index, m_Actions.Count - m_Index);
            }
            m_Actions.Add(action);
            m_Index++;
            m_ChangedSinceLastAction = false;
            Ares.ModelInfo.ModelChecks.Instance.CancelChecks();
            action.Do(project);
            if (UpdateGUI != null) UpdateGUI();
        }

        public void Clear()
        {
            m_Actions.Clear();
            m_Index = 0;
            m_NoChangeIndex = 0;
            m_ChangedSinceLastAction = false;
        }

        public void SetCurrentAsNoChange()
        {
            m_NoChangeIndex = m_Index;
            if (UpdateGUI != null) UpdateGUI();
        }

        /// <summary>
        /// The project was changed outside the undo history (e.g. element paths adapted
        /// after a file move). No undo or redo can reach the saved state any more.
        /// </summary>
        public void SetChangedNotUndoable()
        {
            m_NoChangeIndex = -1;
            // the next edit must not be merged into an action from before this change (like after a save)
            m_ChangedSinceLastAction = true;
            if (UpdateGUI != null) UpdateGUI();
        }

        public bool CanUndo
        {
            get
            {
                return m_Index > 0;
            }
        }

        public void Undo(Ares.Data.IProject project)
        {
            if (CanUndo)
            {
                Ares.ModelInfo.ModelChecks.Instance.CancelChecks();
                m_Actions[--m_Index].Undo(project);
                if (UpdateGUI != null) UpdateGUI();
            }
        }

        public bool CanRedo
        {
            get
            {
                return m_Index < m_Actions.Count;
            }
        }

        public void Redo(Ares.Data.IProject project)
        {
            if (CanRedo)
            {
                Ares.ModelInfo.ModelChecks.Instance.CancelChecks();
                m_Actions[m_Index++].Do(project);
                if (UpdateGUI != null) UpdateGUI();
            }
        }

        public bool IsChanged
        {
            get
            {
                return m_Index != m_NoChangeIndex;
            }
        }
  
        private static Actions s_Instance;
        private List<Action> m_Actions = new List<Action>();
        private int m_Index = 0;
        private int m_NoChangeIndex = 0;
        private bool m_ChangedSinceLastAction = false;

        public System.Action UpdateGUI { get; set; }
    }
}
