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
using Ares.Data;
using Ares.Editor.Controls;
using Ares.Editor.ElementEditorControls;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Controls
{
    /// <summary>
    /// Double-clicking a column header of an element list must neither crash nor open an editor.
    /// </summary>
    [TestClass]
    public class ColumnHeaderDoubleClickTests
    {
        private IProject m_Project;
        private GridHost m_Host;
        private bool m_EditorOpened;

        [TestInitialize]
        public void CreateProject()
        {
            UiTest.Run(() =>
            {
                Ares.Editor.Actions.Actions.Instance.Clear();
                m_Project = DataModule.ProjectManager.CreateProject("Test");
                m_EditorOpened = false;
            });
        }

        [TestCleanup]
        public void CloseWindow()
        {
            UiTest.Run(() => m_Host?.Close());
        }

        [TestMethod]
        public void SequentialList_HeaderDoubleClick_DoesNothing()
        {
            UiTest.Run(() =>
            {
                ISequentialContainer container = DataModule.ElementFactory.CreateSequentialContainer("Sequence");
                container.AddElement(CreateFile("A"));
                SequentialContainerControl control = new SequentialContainerControl();
                Host(control);
                control.SetContainer(container, m_Project, false);

                DoubleClickHeader(0);

                Assert.IsFalse(m_EditorOpened);
            });
        }

        [TestMethod]
        public void ParallelList_HeaderDoubleClick_DoesNothing()
        {
            UiTest.Run(() =>
            {
                IElementContainer<IParallelElement> container = DataModule.ElementFactory.CreateParallelContainer("Parallel");
                container.AddElement(CreateFile("A"));
                ParallelContainerControl control = new ParallelContainerControl();
                control.ActiveRowChanged += (sender, args) => { };
                Host(control);
                control.SetContainer(container, m_Project);

                DoubleClickHeader(0);

                Assert.IsFalse(m_EditorOpened);
            });
        }

        [TestMethod]
        public void RandomList_HeaderDoubleClick_DoesNothing()
        {
            UiTest.Run(() =>
            {
                IRandomBackgroundMusicList container = DataModule.ElementFactory.CreateRandomBackgroundMusicList("List");
                container.AddElement(CreateFile("A"));
                ChoiceContainerControl control = new ChoiceContainerControl();
                Host(control);
                control.SetContainer(container, m_Project, false);

                DoubleClickHeader(0);

                Assert.IsFalse(m_EditorOpened);
            });
        }

        [TestMethod]
        public void Macro_HeaderDoubleClick_DoesNothing()
        {
            UiTest.Run(() =>
            {
                IMacro macro = DataModule.MacroFactory.CreateMacro("Macro");
                macro.AddElement(DataModule.MacroFactory.CreateWaitTime(1000, MacroConditionType.None, null));
                MacroControl control = new MacroControl();
                Host(control);
                control.SetContainer(macro, m_Project);

                DoubleClickHeader(0);

                Assert.IsFalse(m_EditorOpened);
            });
        }

        private static IFileElement CreateFile(string name)
        {
            return DataModule.ElementFactory.CreateFileElement(name + ".wav", SoundFileType.SoundEffect);
        }

        private void Host(Ares.Editor.Controls.ContainerControl control)
        {
            control.ElementDoubleClick += (sender, args) => m_EditorOpened = true;
            m_Host = new GridHost(control);
        }

        private void DoubleClickHeader(int column)
        {
            m_Host.Layout();
            m_Host.DoubleClick(m_Host.PointInColumnHeader(column));
            // the double click reaches the grid: on the first row it opens the editor
            Assert.IsFalse(m_EditorOpened, "the header double click opened an editor");
        }
    }
}
