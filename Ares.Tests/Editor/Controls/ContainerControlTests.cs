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
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Ares.Data;
using Ares.Editor.ElementEditorControls;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Controls
{
    /// <summary>
    /// Drives a real element-editor list (random playlist) hosted in a window.
    /// </summary>
    [TestClass]
    public class ContainerControlTests
    {
        private const int ChanceColumn = 3; // after Name, Artist, Album

        private GridHost m_Host;
        private ChoiceContainerControl m_Control;
        private IRandomBackgroundMusicList m_List;
        private IFileElement[] m_Files;

        [TestInitialize]
        public void CreateListWithFourEntries()
        {
            UiTest.Run(() =>
            {
                Ares.Editor.Actions.Actions.Instance.Clear();
                IProject project = DataModule.ProjectManager.CreateProject("Test");
                m_List = DataModule.ElementFactory.CreateRandomBackgroundMusicList("List");
                m_Files = new[] { "A", "B", "C", "D" }
                    .Select(name => DataModule.ElementFactory.CreateFileElement(name + ".mp3", SoundFileType.Music))
                    .ToArray();
                foreach (IFileElement file in m_Files)
                    m_List.AddElement(file);

                m_Control = new ChoiceContainerControl();
                m_Host = new GridHost(m_Control);
                m_Control.SetContainer(m_List, project, false);
                m_Host.Layout();
            });
        }

        [TestCleanup]
        public void CloseWindow()
        {
            UiTest.Run(() => m_Host.Close());
        }

        [TestMethod]
        public void DeleteKey_RemovesTheSelectedElement()
        {
            UiTest.Run(() =>
            {
                m_Host.SelectRows(1);

                m_Host.PressDelete();

                CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[2], m_Files[3] }, ListContent());
                Assert.AreEqual(3, m_Host.Rows.Count);
            });
        }

        [TestMethod]
        public void DeleteKey_OnLastRow_RemovesTheLastElement()
        {
            UiTest.Run(() =>
            {
                m_Host.SelectRows(3);

                m_Host.PressDelete();

                CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[1], m_Files[2] }, ListContent());
            });
        }

        [TestMethod]
        public void DeleteKey_TwiceInARow_RemovesBothSelectedElements()
        {
            UiTest.Run(() =>
            {
                m_Host.SelectRows(1);
                m_Host.PressDelete();
                m_Host.SelectRows(1); // now C

                m_Host.PressDelete();

                CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[3] }, ListContent());
            });
        }

        [TestMethod]
        public void DeleteKey_PressedTwice_RemovesTheFollowingElementNext()
        {
            UiTest.Run(() =>
            {
                m_Host.SelectRows(1);

                m_Host.PressDelete();
                m_Host.PressDelete();

                CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[3] }, ListContent());
            });
        }

        [TestMethod]
        public void DeleteKey_WithNameColumnHidden_RemovesTheSelectedElement()
        {
            UiTest.Run(() =>
            {
                m_Host.Grid.Columns[0].IsVisible = false;
                m_Host.SelectRows(1);

                m_Host.PressDelete();

                CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[2], m_Files[3] }, ListContent());
            });
        }

        [TestMethod]
        public void DeleteKey_IsOneUndoStep()
        {
            UiTest.Run(() =>
            {
                m_Host.SelectRows(1);
                m_Host.PressDelete();

                Ares.Editor.Actions.Actions.Instance.Undo(null);

                CollectionAssert.AreEqual(m_Files, ListContent());
            });
        }

        [TestMethod]
        public void UndoOfANonContiguousDelete_RestoresTheOriginalOrder()
        {
            UiTest.Run(() =>
            {
                m_Host.SelectRows(1, 3); // B and D
                m_Host.PressDelete();

                Ares.Editor.Actions.Actions.Instance.Undo(null);

                CollectionAssert.AreEqual(m_Files, ListContent());
            });
        }

        [TestMethod]
        public void RedoOfANonContiguousDelete_RemovesTheSameElementsAgain()
        {
            UiTest.Run(() =>
            {
                m_Host.SelectRows(1, 3); // B and D
                m_Host.PressDelete();
                Ares.Editor.Actions.Actions.Instance.Undo(null);

                Ares.Editor.Actions.Actions.Instance.Redo(null);
                CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[2] }, ListContent());

                Ares.Editor.Actions.Actions.Instance.Undo(null);
                CollectionAssert.AreEqual(m_Files, ListContent());
            });
        }

        [TestMethod]
        public void DropBelowTheLastRow_MovesTheDraggedElementToTheEnd()
        {
            UiTest.Run(() =>
            {
                m_Host.SelectRows(1);

                m_Host.DropOwnRowsAsMove(new List<int> { 1 }, m_Host.PointBelowTheLastRow());

                Assert.IsTrue(m_Host.LastDropAccepted);
                CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[2], m_Files[3], m_Files[1] }, ListContent());
            });
        }

        [TestMethod]
        public void DropBelowTheLastRow_IsOneUndoStep()
        {
            UiTest.Run(() =>
            {
                m_Host.SelectRows(1);
                m_Host.DropOwnRowsAsMove(new List<int> { 1 }, m_Host.PointBelowTheLastRow());

                Ares.Editor.Actions.Actions.Instance.Undo(null);

                CollectionAssert.AreEqual(m_Files, ListContent());
            });
        }

        [TestMethod]
        public void DropOnTheColumnHeader_MovesTheDraggedElementToTheEnd()
        {
            UiTest.Run(() =>
            {
                // like a drop from another editor's list onto the header, which appends too
                m_Host.SelectRows(1);

                m_Host.DropOwnRowsAsMove(new List<int> { 1 }, m_Host.PointInColumnHeader(0));

                Assert.IsTrue(m_Host.LastDropAccepted);
                CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[2], m_Files[3], m_Files[1] }, ListContent());
            });
        }

        [TestMethod]
        public void DropOnARow_MovesTheDraggedElementBeforeThatRow()
        {
            UiTest.Run(() =>
            {
                m_Host.SelectRows(1);

                m_Host.DropOwnRowsAsMove(new List<int> { 1 }, m_Host.PointInRow(3));

                Assert.IsTrue(m_Host.LastDropAccepted);
                CollectionAssert.AreEqual(new IElement[] { m_Files[0], m_Files[2], m_Files[1], m_Files[3] }, ListContent());
            });
        }

        [TestMethod]
        public void ChanceEdit_ChangesTheElementsChance()
        {
            UiTest.Run(() =>
            {
                m_Host.EditCell(1, ChanceColumn, 7);

                Assert.AreEqual(7, m_List.GetElements()[1].RandomChance);
            });
        }

        [TestMethod]
        public void ChanceEdit_CanBeUndone()
        {
            UiTest.Run(() =>
            {
                int oldChance = m_List.GetElements()[1].RandomChance;
                m_Host.EditCell(1, ChanceColumn, 7);
                Assert.IsTrue(Ares.Editor.Actions.Actions.Instance.CanUndo, "chance edit is not an undoable action");

                Ares.Editor.Actions.Actions.Instance.Undo(null);

                Assert.AreEqual(oldChance, m_List.GetElements()[1].RandomChance);
            });
        }

        [TestMethod]
        public void DoubleClickOnChance_DoesNotOpenTheElementEditor()
        {
            UiTest.Run(() =>
            {
                bool editorOpened = false;
                m_Control.ElementDoubleClick += (sender, args) => editorOpened = true;
                m_Host.SelectRows(1);
                m_Host.Grid.CurrentColumn = m_Host.Grid.Columns[ChanceColumn];

                m_Host.DoubleClick(PointInChanceCell(1));

                Assert.IsFalse(editorOpened);
            });
        }

        [TestMethod]
        public void DoubleClickOnARowsName_OpensTheElementEditor()
        {
            UiTest.Run(() =>
            {
                bool editorOpened = false;
                m_Control.ElementDoubleClick += (sender, args) => editorOpened = true;

                m_Host.DoubleClick(m_Host.PointInRow(1));

                Assert.IsTrue(editorOpened, "the double click didn't reach the grid");
            });
        }

        [TestMethod]
        public void DoubleClickOnTheChanceHeader_DoesNotEditTheCurrentChance()
        {
            UiTest.Run(() =>
            {
                m_Host.SelectRows(1);
                m_Host.Grid.CurrentColumn = m_Host.Grid.Columns[ChanceColumn];

                m_Host.DoubleClick(m_Host.PointInColumnHeader(ChanceColumn));

                Assert.IsFalse(m_Host.Grid.GetVisualDescendants().OfType<NumericUpDown>().Any(), "a cell is being edited");
            });
        }

        [TestMethod]
        public void UndoWhileEditingAChance_KeepsTheChancesAndTheRedoStep()
        {
            UiTest.Run(() =>
            {
                int[] oldChances = Chances();
                m_Host.SelectRows(1);
                m_Host.PressDelete(); // [A, C, D]
                m_Host.StartEditingCell(2, ChanceColumn, 30); // D's chance, not committed yet

                Ares.Editor.Actions.Actions.Instance.Undo(null); // [A, B, C, D]: refilling the grid ends the edit
                m_Host.Layout();

                CollectionAssert.AreEqual(oldChances, Chances());
                Assert.IsTrue(Ares.Editor.Actions.Actions.Instance.CanRedo, "the undone delete can't be redone");
            });
        }

        [TestMethod]
        public void ChanceEditWithoutChange_AddsNoUndoStep()
        {
            UiTest.Run(() =>
            {
                m_Host.EditCell(1, ChanceColumn, m_List.GetElements()[1].RandomChance);

                Assert.IsFalse(Ares.Editor.Actions.Actions.Instance.CanUndo);
            });
        }

        private Point PointInChanceCell(int row)
        {
            DataGridRow rowVisual = m_Host.RowVisual(row);
            DataGridCell cell = m_Host.Grid.Columns[ChanceColumn].GetCellContent(rowVisual).FindAncestorOfType<DataGridCell>();
            return cell.TranslatePoint(new Point(cell.Bounds.Width / 2, cell.Bounds.Height / 2), m_Host.Window).Value;
        }

        private int[] Chances()
        {
            return m_List.GetElements().Select(element => element.RandomChance).ToArray();
        }

        private IElement[] ListContent()
        {
            return m_List.GetGeneralElements().Select(element => element.InnerElement).ToArray();
        }
    }

}
