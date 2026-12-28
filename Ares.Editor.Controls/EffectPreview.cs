/*
 Copyright (c) 2026  [Norbert Langermann]
 Ares is (c) Joerg Ruedenauer, fix added by Norbert Langermann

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
using Ares.Data;

namespace Ares.Editor.Controls
{
    /// <summary>
    /// Applies an effect dialog's change while it is previewed and reverts it afterwards.
    /// Reverting is done only once, so a "playback finished" callback that arrives after
    /// the dialog was closed (and its change committed) doesn't undo the committed change.
    /// The callback may run on a player thread, hence the lock.
    /// </summary>
    public class EffectPreview
    {
        private readonly object m_Lock = new object();
        private Ares.Editor.Actions.Action m_Action;
        private IProject m_Project;
        private bool m_Applied;

        public void Apply(Ares.Editor.Actions.Action action, IProject project)
        {
            lock (m_Lock)
            {
                m_Action = action;
                m_Project = project;
                m_Action.Do(m_Project);
                m_Applied = true;
            }
        }

        public void Revert()
        {
            lock (m_Lock)
            {
                if (!m_Applied)
                    return;
                m_Action.Undo(m_Project);
                m_Applied = false;
            }
        }
    }
}
