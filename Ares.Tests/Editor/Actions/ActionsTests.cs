/*
 Copyright (c) 2026  [Norbert Langermann]
 Ares is (c) Joerg Ruedenauer, tests added by Norbert Langermann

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
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Actions
{
    [TestClass]
    public class ActionsTests
    {
        private class CountingAction : Ares.Editor.Actions.Action
        {
            public int DoCount { get; private set; }
            public int UndoCount { get; private set; }

            public override void Do(Ares.Data.IProject project) { DoCount++; }
            public override void Undo(Ares.Data.IProject project) { UndoCount++; }
        }

        private Ares.Editor.Actions.Actions m_Actions;

        [TestInitialize]
        public void ResetSingleton()
        {
            m_Actions = Ares.Editor.Actions.Actions.Instance;
            m_Actions.Clear();
        }

        [TestMethod]
        public void AddNew_ExecutesActionAndMarksChanged()
        {
            var action = new CountingAction();

            m_Actions.AddNew(action, null);

            Assert.AreEqual(1, action.DoCount);
            Assert.IsTrue(m_Actions.IsChanged);
            Assert.IsTrue(m_Actions.CanUndo);
        }

        [TestMethod]
        public void Undo_BackToSavedState_IsNotChanged()
        {
            var action = new CountingAction();
            m_Actions.AddNew(action, null);

            m_Actions.Undo(null);

            Assert.AreEqual(1, action.UndoCount);
            Assert.IsFalse(m_Actions.IsChanged);
            Assert.IsTrue(m_Actions.CanRedo);
        }
    }
}
