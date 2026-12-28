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
using System;
using System.Linq;
using Ares.Data;
using Ares.Editor.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Controls
{
    /// <summary>
    /// Drives a real sequential-container list hosted in a window.
    /// </summary>
    [TestClass]
    public class SequentialContainerControlTests
    {
        private const int FixedDelayColumn = 3; // after Name, Artist, Album
        private const int RandomDelayColumn = 4;

        private GridHost m_Host;
        private ISequentialContainer m_Container;

        [TestInitialize]
        public void CreateContainerWithTwoEntries()
        {
            UiTest.Run(() =>
            {
                Ares.Editor.Actions.Actions.Instance.Clear();
                IProject project = DataModule.ProjectManager.CreateProject("Test");
                m_Container = DataModule.ElementFactory.CreateSequentialContainer("Sequence");
                foreach (string name in new[] { "A", "B" })
                    m_Container.AddElement(DataModule.ElementFactory.CreateFileElement(name + ".wav", SoundFileType.SoundEffect));

                SequentialContainerControl control = new SequentialContainerControl();
                m_Host = new GridHost(control);
                control.SetContainer(m_Container, project, false);
                m_Host.Layout();
            });
        }

        [TestCleanup]
        public void CloseWindow()
        {
            UiTest.Run(() => m_Host.Close());
        }

        [TestMethod]
        public void FixedDelayEdit_ChangesTheElementsFixedDelay()
        {
            UiTest.Run(() =>
            {
                m_Host.EditCell(1, FixedDelayColumn, 1500);

                Assert.AreEqual(TimeSpan.FromMilliseconds(1500), m_Container.GetElements()[1].FixedStartDelay);
            });
        }

        [TestMethod]
        public void RandomDelayEdit_ChangesTheElementsRandomDelay()
        {
            UiTest.Run(() =>
            {
                m_Host.EditCell(1, RandomDelayColumn, 2500);

                Assert.AreEqual(TimeSpan.FromMilliseconds(2500), m_Container.GetElements()[1].MaximumRandomStartDelay);
            });
        }

        [TestMethod]
        public void DelayEdit_CanBeUndone()
        {
            UiTest.Run(() =>
            {
                TimeSpan oldDelay = m_Container.GetElements()[1].FixedStartDelay;
                m_Host.EditCell(1, FixedDelayColumn, 1500);
                Assert.IsTrue(Ares.Editor.Actions.Actions.Instance.CanUndo, "delay edit is not an undoable action");

                Ares.Editor.Actions.Actions.Instance.Undo(null);

                Assert.AreEqual(oldDelay, m_Container.GetElements()[1].FixedStartDelay);
            });
        }

        [TestMethod]
        public void UndoWhileEditingADelay_KeepsTheDelaysAndTheRedoStep()
        {
            UiTest.Run(() =>
            {
                m_Host.SelectRows(0);
                m_Host.PressDelete(); // [B]
                m_Host.StartEditingCell(0, FixedDelayColumn, 1500); // B's delay, not committed yet

                Ares.Editor.Actions.Actions.Instance.Undo(null); // [A, B]: refilling the grid ends the edit
                m_Host.Layout();

                CollectionAssert.AreEqual(new[] { TimeSpan.Zero, TimeSpan.Zero }, m_Container.GetElements().Select(element => element.FixedStartDelay).ToArray());
                Assert.IsTrue(Ares.Editor.Actions.Actions.Instance.CanRedo, "the undone delete can't be redone");
            });
        }

        [TestMethod]
        public void DelayEditWithoutChange_AddsNoUndoStep()
        {
            UiTest.Run(() =>
            {
                m_Host.EditCell(1, FixedDelayColumn, 0);

                Assert.IsFalse(Ares.Editor.Actions.Actions.Instance.CanUndo);
            });
        }
    }
}
