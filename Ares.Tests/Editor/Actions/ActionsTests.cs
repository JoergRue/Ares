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

        [TestMethod]
        public void LastAction_WithoutUndo_ReturnsTheLastAction()
        {
            var first = new CountingAction();
            var second = new CountingAction();
            m_Actions.AddNew(first, null);
            m_Actions.AddNew(second, null);

            Assert.AreSame(second, m_Actions.LastAction);
        }

        [TestMethod]
        public void LastAction_AfterUndo_IsNotTheUndoneAction()
        {
            var action = new CountingAction();
            m_Actions.AddNew(action, null);

            m_Actions.Undo(null);

            Assert.IsNull(m_Actions.LastAction);
        }

        [TestMethod]
        public void LastAction_AfterUndoWithEarlierAction_IsNullSoTheNextEditDiscardsRedo()
        {
            var first = new CountingAction();
            var second = new CountingAction();
            m_Actions.AddNew(first, null);
            m_Actions.AddNew(second, null);

            m_Actions.Undo(null);

            Assert.IsNull(m_Actions.LastAction);
        }

        [TestMethod]
        public void LastAction_AfterUndoAndNewEdit_IsTheNewAction()
        {
            m_Actions.AddNew(new CountingAction(), null);
            m_Actions.Undo(null);
            var newAction = new CountingAction();

            m_Actions.AddNew(newAction, null);

            Assert.AreSame(newAction, m_Actions.LastAction);
            Assert.IsTrue(m_Actions.CanUndo);
            Assert.IsFalse(m_Actions.CanRedo);
        }

        [TestMethod]
        public void LastAction_RightAfterSave_IsNullSoTheNextEditIsANewAction()
        {
            m_Actions.AddNew(new CountingAction(), null);

            m_Actions.SetCurrentAsNoChange();

            Assert.IsNull(m_Actions.LastAction);
        }

        [TestMethod]
        public void LastAction_AfterSaveAndNewEdit_IsTheNewAction()
        {
            m_Actions.AddNew(new CountingAction(), null);
            m_Actions.SetCurrentAsNoChange();
            var newAction = new CountingAction();

            m_Actions.AddNew(newAction, null);

            Assert.AreSame(newAction, m_Actions.LastAction);
            Assert.IsTrue(m_Actions.IsChanged);
        }

        [TestMethod]
        public void IsChanged_EditSavedUndoneAndEditedAgain_IsTrue()
        {
            m_Actions.AddNew(new CountingAction(), null);
            m_Actions.SetCurrentAsNoChange();
            m_Actions.Undo(null);

            m_Actions.AddNew(new CountingAction(), null);

            Assert.IsTrue(m_Actions.IsChanged);
        }

        [TestMethod]
        public void IsChanged_ThreeEditsSavedOneUndoneAndOtherEdit_IsTrue()
        {
            m_Actions.AddNew(new CountingAction(), null);
            m_Actions.AddNew(new CountingAction(), null);
            m_Actions.AddNew(new CountingAction(), null);
            m_Actions.SetCurrentAsNoChange();
            m_Actions.Undo(null);

            m_Actions.AddNew(new CountingAction(), null);

            Assert.IsTrue(m_Actions.IsChanged);
        }

        [TestMethod]
        public void IsChanged_DiscardedSavedStateThenUndoneToStart_IsTrue()
        {
            m_Actions.AddNew(new CountingAction(), null);
            m_Actions.SetCurrentAsNoChange();
            m_Actions.Undo(null);
            m_Actions.AddNew(new CountingAction(), null);

            m_Actions.Undo(null);

            Assert.IsTrue(m_Actions.IsChanged);
        }

        [TestMethod]
        public void SetChangedNotUndoable_AtSavedState_IsChanged()
        {
            m_Actions.AddNew(new CountingAction(), null);
            m_Actions.SetCurrentAsNoChange();

            m_Actions.SetChangedNotUndoable();

            Assert.IsTrue(m_Actions.IsChanged);
        }

        [TestMethod]
        public void SetChangedNotUndoable_ThenUndoAndRedoBackToSavedState_StaysChanged()
        {
            m_Actions.AddNew(new CountingAction(), null);
            m_Actions.SetCurrentAsNoChange();
            m_Actions.SetChangedNotUndoable();

            m_Actions.Undo(null);
            m_Actions.Redo(null);

            Assert.IsTrue(m_Actions.IsChanged);
        }

        [TestMethod]
        public void SetChangedNotUndoable_ThenUndoToStart_StaysChanged()
        {
            m_Actions.AddNew(new CountingAction(), null);
            m_Actions.SetChangedNotUndoable();

            m_Actions.Undo(null);

            Assert.IsTrue(m_Actions.IsChanged);
        }

        [TestMethod]
        public void SetChangedNotUndoable_ThenSaved_IsNotChanged()
        {
            m_Actions.SetChangedNotUndoable();

            m_Actions.SetCurrentAsNoChange();

            Assert.IsFalse(m_Actions.IsChanged);
        }

        [TestMethod]
        public void LastAction_AfterSaveAndSetChangedNotUndoable_IsNullSoTheNextEditIsANewAction()
        {
            m_Actions.AddNew(new CountingAction(), null);
            m_Actions.SetCurrentAsNoChange();

            m_Actions.SetChangedNotUndoable();

            Assert.IsNull(m_Actions.LastAction);
        }

        [TestMethod]
        public void LastAction_AfterSetChangedNotUndoableAndNewEdit_IsTheNewAction()
        {
            m_Actions.AddNew(new CountingAction(), null);
            m_Actions.SetChangedNotUndoable();
            var newAction = new CountingAction();

            m_Actions.AddNew(newAction, null);

            Assert.AreSame(newAction, m_Actions.LastAction);
        }

        [TestMethod]
        public void SetChangedNotUndoable_UpdatesTheGui()
        {
            System.Action previousUpdateGui = m_Actions.UpdateGUI;
            bool guiUpdated = false;
            m_Actions.UpdateGUI = () => guiUpdated = true;
            try
            {
                m_Actions.SetChangedNotUndoable();
            }
            finally
            {
                m_Actions.UpdateGUI = previousUpdateGui;
            }

            Assert.IsTrue(guiUpdated);
        }
    }
}
