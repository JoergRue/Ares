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
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Ares.Data;
using Ares.Editor.ElementEditorControls;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Controls
{
    /// <summary>
    /// Drives a real element-editor list (random playlist) hosted in a form.
    /// </summary>
    [TestClass]
    public class ContainerControlTests
    {
        private Form m_Form;
        private ChoiceContainerControl m_Control;
        private DataGridView m_Grid;
        private IRandomBackgroundMusicList m_List;
        private IFileElement[] m_Files;

        [TestInitialize]
        public void CreateListWithFourEntries()
        {
            Ares.Editor.Actions.Actions.Instance.Clear();
            IProject project = DataModule.ProjectManager.CreateProject("Test");
            m_List = DataModule.ElementFactory.CreateRandomBackgroundMusicList("List");
            m_Files = new[] { "A", "B", "C", "D" }
                .Select(name => DataModule.ElementFactory.CreateFileElement(name + ".mp3", SoundFileType.Music))
                .ToArray();
            foreach (IFileElement file in m_Files)
                m_List.AddElement(file);

            m_Form = new Form();
            m_Control = new ChoiceContainerControl();
            m_Form.Controls.Add(m_Control);
            m_Form.CreateControl();
            m_Control.SetContainer(m_List, project, false);
            m_Grid = FindGrid(m_Control);
        }

        [TestCleanup]
        public void DisposeForm()
        {
            m_Form.Dispose();
        }

        [TestMethod]
        public void DeleteKey_RemovesTheSelectedElement()
        {
            SelectRows(1);

            PressDelete();

            CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[2], m_Files[3] }, ListContent());
            Assert.AreEqual(3, m_Grid.Rows.Count);
        }

        [TestMethod]
        public void DeleteKey_OnLastRow_RemovesTheLastElement()
        {
            SelectRows(3);

            PressDelete();

            CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[1], m_Files[2] }, ListContent());
        }

        [TestMethod]
        public void DeleteKey_TwiceInARow_RemovesBothSelectedElements()
        {
            SelectRows(1);
            PressDelete();
            SelectRows(1); // now C

            PressDelete();

            CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[3] }, ListContent());
        }

        [TestMethod]
        public void DeleteKey_PressedTwice_RemovesTheFollowingElementNext()
        {
            SelectRows(1);

            PressDelete();
            PressDelete();

            CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[3] }, ListContent());
        }

        [TestMethod]
        public void DeleteKey_WithNameColumnHidden_RemovesTheSelectedElement()
        {
            m_Grid.Columns[0].Visible = false; // the user can hide it via the column header menu
            SelectRows(1);

            PressDelete();

            CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[2], m_Files[3] }, ListContent());
        }

        [TestMethod]
        public void DeleteKey_IsOneUndoStep()
        {
            SelectRows(1);
            PressDelete();

            Ares.Editor.Actions.Actions.Instance.Undo(null);

            CollectionAssert.AreEqual(m_Files, ListContent());
        }

        [TestMethod]
        public void UndoOfANonContiguousDelete_RestoresTheOriginalOrder()
        {
            SelectRows(1, 3); // B and D
            PressDelete();

            Ares.Editor.Actions.Actions.Instance.Undo(null);

            CollectionAssert.AreEqual(m_Files, ListContent());
        }

        [TestMethod]
        public void RedoOfANonContiguousDelete_RemovesTheSameElementsAgain()
        {
            SelectRows(1, 3); // B and D
            PressDelete();
            Ares.Editor.Actions.Actions.Instance.Undo(null);

            Ares.Editor.Actions.Actions.Instance.Redo(null);
            CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[2] }, ListContent());

            Ares.Editor.Actions.Actions.Instance.Undo(null);
            CollectionAssert.AreEqual(m_Files, ListContent());
        }

        [TestMethod]
        public void DropBelowTheLastRow_MovesTheDraggedElementToTheEnd()
        {
            SelectRows(1);
            DragEventArgs drop = StartMoveDragHere(new List<int> { 1 }, PointBelowTheLastRow());

            int row;
            bool dropped = m_Control.PerformDrop(drop, out row);

            Assert.IsTrue(dropped);
            CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[2], m_Files[3], m_Files[1] }, ListContent());
        }

        [TestMethod]
        public void DropBelowTheLastRow_IsOneUndoStep()
        {
            SelectRows(1);
            DragEventArgs drop = StartMoveDragHere(new List<int> { 1 }, PointBelowTheLastRow());
            int row;
            m_Control.PerformDrop(drop, out row);

            Ares.Editor.Actions.Actions.Instance.Undo(null);

            CollectionAssert.AreEqual(m_Files, ListContent());
        }

        [TestMethod]
        public void DropOnTheColumnHeader_MovesTheDraggedElementToTheEnd()
        {
            // like a drop from another editor's list onto the header, which appends too
            SelectRows(1);
            DragEventArgs drop = StartMoveDragHere(new List<int> { 1 }, PointInTheColumnHeader());

            int row;
            bool dropped = m_Control.PerformDrop(drop, out row);

            Assert.IsTrue(dropped);
            CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[2], m_Files[3], m_Files[1] }, ListContent());
        }

        [TestMethod]
        public void DropOnARow_MovesTheDraggedElementBeforeThatRow()
        {
            SelectRows(1);
            DragEventArgs drop = StartMoveDragHere(new List<int> { 1 }, PointInRow(3));

            int row;
            bool dropped = m_Control.PerformDrop(drop, out row);

            Assert.IsTrue(dropped);
            CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[2], m_Files[1], m_Files[3] }, ListContent());
        }

        [TestMethod]
        public void ChanceEdit_ChangesTheElementsChance()
        {
            EditCell(1, ChanceColumn, 7);

            Assert.AreEqual(7, m_List.GetElements()[1].RandomChance);
        }

        [TestMethod]
        public void ChanceEdit_CanBeUndone()
        {
            int oldChance = m_List.GetElements()[1].RandomChance;
            EditCell(1, ChanceColumn, 7);
            Assert.IsTrue(Ares.Editor.Actions.Actions.Instance.CanUndo, "chance edit is not an undoable action");

            Ares.Editor.Actions.Actions.Instance.Undo(null);

            Assert.AreEqual(oldChance, m_List.GetElements()[1].RandomChance);
        }

        [TestMethod]
        public void DoubleClickOnChance_DoesNotOpenTheElementEditor()
        {
            bool editorOpened = false;
            m_Control.ElementDoubleClick += (sender, args) => editorOpened = true;
            m_Grid.CurrentCell = m_Grid.Rows[1].Cells[ChanceColumn];

            MethodInfo onCellDoubleClick = typeof(DataGridView).GetMethod("OnCellDoubleClick", BindingFlags.Instance | BindingFlags.NonPublic);
            onCellDoubleClick.Invoke(m_Grid, new object[] { new DataGridViewCellEventArgs(ChanceColumn, 1) });

            Assert.IsFalse(editorOpened);
        }

        [TestMethod]
        public void DoubleClickOnTheChanceHeader_DoesNotEditTheCurrentChance()
        {
            ShowFormOffScreen(); // the grid only edits when it is visible
            m_Grid.CurrentCell = m_Grid.Rows[1].Cells[ChanceColumn];

            MethodInfo onCellDoubleClick = typeof(DataGridView).GetMethod("OnCellDoubleClick", BindingFlags.Instance | BindingFlags.NonPublic);
            onCellDoubleClick.Invoke(m_Grid, new object[] { new DataGridViewCellEventArgs(ChanceColumn, -1) }); // -1: column header

            Assert.IsFalse(m_Grid.IsCurrentCellInEditMode);
        }

        [TestMethod]
        public void UndoWhileEditingAChance_KeepsTheChancesAndTheRedoStep()
        {
            int[] oldChances = Chances();
            SelectRows(1);
            PressDelete(); // [A, C, D]
            StartEditingCell(2, ChanceColumn, 30); // D's chance, not committed yet

            Ares.Editor.Actions.Actions.Instance.Undo(null); // [A, B, C, D]: refilling the grid ends the edit

            CollectionAssert.AreEqual(oldChances, Chances());
            Assert.IsTrue(Ares.Editor.Actions.Actions.Instance.CanRedo, "the undone delete can't be redone");
        }

        [TestMethod]
        public void ChanceEditWithoutChange_AddsNoUndoStep()
        {
            EditCell(1, ChanceColumn, m_List.GetElements()[1].RandomChance);

            Assert.IsFalse(Ares.Editor.Actions.Actions.Instance.CanUndo);
        }

        private const int ChanceColumn = 3; // after Name, Artist, Album

        private int[] Chances()
        {
            return m_List.GetElements().Select(element => element.RandomChance).ToArray();
        }

        private void StartEditingCell(int row, int column, decimal value)
        {
            ShowFormOffScreen(); // the grid only edits when it is visible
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

        private Point PointBelowTheLastRow()
        {
            Rectangle lastRow = DisplayedRow(m_Grid.Rows.Count - 1);
            return GridPointOfType(new Point(lastRow.Left + 5, lastRow.Bottom + 10), DataGridViewHitTestType.None);
        }

        private Point PointInRow(int row)
        {
            Rectangle rowBounds = DisplayedRow(row);
            return GridPointOfType(new Point(rowBounds.Left + 5, rowBounds.Top + rowBounds.Height / 2), DataGridViewHitTestType.Cell);
        }

        private Point PointInTheColumnHeader()
        {
            Rectangle firstRow = DisplayedRow(0);
            return GridPointOfType(new Point(firstRow.Left + 5, firstRow.Top - m_Grid.ColumnHeadersHeight / 2), DataGridViewHitTestType.ColumnHeader);
        }

        private Rectangle DisplayedRow(int row)
        {
            // the grid only lays out its rows when it is visible
            ShowFormOffScreen();
            Rectangle bounds = m_Grid.GetRowDisplayRectangle(row, false);
            Assert.IsFalse(bounds.IsEmpty, "row " + row + " has no display bounds; grid " + m_Grid.Bounds + ", visible " + m_Grid.Visible + ", displayed rows " + m_Grid.DisplayedRowCount(true));
            return bounds;
        }

        private void ShowFormOffScreen()
        {
            if (!m_Form.Visible)
            {
                m_Form.StartPosition = FormStartPosition.Manual;
                m_Form.Location = new Point(-10000, -10000);
                m_Form.ShowInTaskbar = false;
                m_Form.ClientSize = new Size(800, 600);
                m_Control.Dock = DockStyle.Fill;
                m_Form.Show();
            }
        }

        /// <returns>the client point in screen coordinates, after checking what the grid sees there</returns>
        private Point GridPointOfType(Point clientPoint, DataGridViewHitTestType expectedType)
        {
            Assert.IsTrue(m_Grid.ClientRectangle.Contains(clientPoint), "point " + clientPoint + " is outside the grid " + m_Grid.ClientRectangle);
            Assert.AreEqual(expectedType, m_Grid.HitTest(clientPoint.X, clientPoint.Y).Type, "wrong drop point " + clientPoint);
            return m_Grid.PointToScreen(clientPoint);
        }

        private DragEventArgs StartMoveDragHere(List<int> draggedRows, Point screenPoint)
        {
            // Mirrors Grid_MouseMove: the drag data, then the flag that marks the drag as started in this grid.
            Type dataType = typeof(Ares.Editor.Controls.ContainerControl).Assembly.GetType("Ares.Editor.Controls.GridDataExchangeData", true);
            object data = Activator.CreateInstance(dataType);
            dataType.GetProperty("SelectedRows").SetValue(data, draggedRows);
            dataType.GetProperty("SerializedData").SetValue(data, String.Empty);
            DataObject dataObject = new DataObject(data);
            typeof(Ares.Editor.Controls.ContainerControl).GetField("dragStartedHere", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(m_Control, true);

            DragEventArgs dragEnter = new DragEventArgs(dataObject, 0, screenPoint.X, screenPoint.Y, DragDropEffects.Copy | DragDropEffects.Move, DragDropEffects.None);
            Assert.IsTrue(m_Control.PerformDragEnter(dragEnter), "drag enter not accepted");
            return new DragEventArgs(dataObject, 0, screenPoint.X, screenPoint.Y, DragDropEffects.Copy | DragDropEffects.Move, DragDropEffects.Move);
        }

        private IElement[] ListContent()
        {
            return m_List.GetGeneralElements().Select(element => element.InnerElement).ToArray();
        }

        private void SelectRows(params int[] rows)
        {
            m_Grid.ClearSelection();
            int firstVisibleColumn = m_Grid.Columns.GetFirstColumn(DataGridViewElementStates.Visible).Index;
            m_Grid.CurrentCell = m_Grid.Rows[rows[0]].Cells[firstVisibleColumn];
            foreach (int row in rows)
                m_Grid.Rows[row].Selected = true;
        }

        private void PressDelete()
        {
            // Enters where a real key press ends up (skipping the window-message routing):
            // OnKeyDown raises KeyDown, then the grid's own key handling runs.
            MethodInfo onKeyDown = typeof(DataGridView).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic);
            onKeyDown.Invoke(m_Grid, new object[] { new KeyEventArgs(System.Windows.Forms.Keys.Delete) });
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
