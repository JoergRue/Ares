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
using System.Reflection;
using System.Windows.Forms;
using Ares.Data;
using Ares.Editor.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Controls
{
    /// <summary>
    /// Drives a real sequential-container list hosted in a form.
    /// </summary>
    [TestClass]
    public class SequentialContainerControlTests
    {
        private const int FixedDelayColumn = 3; // after Name, Artist, Album
        private const int RandomDelayColumn = 4;

        private Form m_Form;
        private SequentialContainerControl m_Control;
        private DataGridView m_Grid;
        private ISequentialContainer m_Container;

        [TestInitialize]
        public void CreateContainerWithTwoEntries()
        {
            Ares.Editor.Actions.Actions.Instance.Clear();
            IProject project = DataModule.ProjectManager.CreateProject("Test");
            m_Container = DataModule.ElementFactory.CreateSequentialContainer("Sequence");
            foreach (string name in new[] { "A", "B" })
                m_Container.AddElement(DataModule.ElementFactory.CreateFileElement(name + ".wav", SoundFileType.SoundEffect));

            m_Form = new Form();
            m_Control = new SequentialContainerControl();
            m_Form.Controls.Add(m_Control);
            m_Form.CreateControl();
            m_Control.SetContainer(m_Container, project, false);
            m_Grid = FindGrid(m_Control);
        }

        [TestCleanup]
        public void DisposeForm()
        {
            m_Form.Dispose();
        }

        [TestMethod]
        public void FixedDelayEdit_ChangesTheElementsFixedDelay()
        {
            EditCell(1, FixedDelayColumn, 1500);

            Assert.AreEqual(TimeSpan.FromMilliseconds(1500), m_Container.GetElements()[1].FixedStartDelay);
        }

        [TestMethod]
        public void RandomDelayEdit_ChangesTheElementsRandomDelay()
        {
            EditCell(1, RandomDelayColumn, 2500);

            Assert.AreEqual(TimeSpan.FromMilliseconds(2500), m_Container.GetElements()[1].MaximumRandomStartDelay);
        }

        [TestMethod]
        public void DelayEdit_CanBeUndone()
        {
            TimeSpan oldDelay = m_Container.GetElements()[1].FixedStartDelay;
            EditCell(1, FixedDelayColumn, 1500);
            Assert.IsTrue(Ares.Editor.Actions.Actions.Instance.CanUndo, "delay edit is not an undoable action");

            Ares.Editor.Actions.Actions.Instance.Undo(null);

            Assert.AreEqual(oldDelay, m_Container.GetElements()[1].FixedStartDelay);
        }

        [TestMethod]
        public void UndoWhileEditingADelay_KeepsTheDelaysAndTheRedoStep()
        {
            SelectRow(0);
            PressDelete(); // [B]
            StartEditingCell(0, FixedDelayColumn, 1500); // B's delay, not committed yet

            Ares.Editor.Actions.Actions.Instance.Undo(null); // [A, B]: refilling the grid ends the edit

            CollectionAssert.AreEqual(new[] { TimeSpan.Zero, TimeSpan.Zero }, m_Container.GetElements().Select(element => element.FixedStartDelay).ToArray());
            Assert.IsTrue(Ares.Editor.Actions.Actions.Instance.CanRedo, "the undone delete can't be redone");
        }

        [TestMethod]
        public void DelayEditWithoutChange_AddsNoUndoStep()
        {
            EditCell(1, FixedDelayColumn, 0);

            Assert.IsFalse(Ares.Editor.Actions.Actions.Instance.CanUndo);
        }

        private void SelectRow(int row)
        {
            m_Grid.ClearSelection();
            m_Grid.CurrentCell = m_Grid.Rows[row].Cells[0];
            m_Grid.Rows[row].Selected = true;
        }

        private void PressDelete()
        {
            // Enters where a real key press ends up: OnKeyDown raises KeyDown, then the grid's own key handling runs.
            MethodInfo onKeyDown = typeof(DataGridView).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic);
            onKeyDown.Invoke(m_Grid, new object[] { new KeyEventArgs(System.Windows.Forms.Keys.Delete) });
        }

        private void StartEditingCell(int row, int column, decimal value)
        {
            // the grid only edits when it is visible: show the form off-screen
            m_Form.StartPosition = FormStartPosition.Manual;
            m_Form.Location = new System.Drawing.Point(-10000, -10000);
            m_Form.ShowInTaskbar = false;
            m_Form.Show();
            m_Grid.CurrentCell = m_Grid.Rows[row].Cells[column];
            Assert.IsTrue(m_Grid.BeginEdit(false), "cell edit not started");
            ((NumericUpDown)m_Grid.EditingControl).Value = value;
        }

        private void EditCell(int row, int column, object value)
        {
            // Mirrors what the grid does when the user finishes editing a cell: the new value, then CellEndEdit.
            m_Grid.Rows[row].Cells[column].Value = value;
            MethodInfo onCellEndEdit = typeof(DataGridView).GetMethod("OnCellEndEdit", BindingFlags.Instance | BindingFlags.NonPublic);
            onCellEndEdit.Invoke(m_Grid, new object[] { new DataGridViewCellEventArgs(column, row) });
        }

        private static DataGridView FindGrid(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                if (child is DataGridView)
                    return (DataGridView)child;
                DataGridView grid = FindGrid(child);
                if (grid != null)
                    return grid;
            }
            return null;
        }
    }
}
