/*
 Copyright (c) 2026  [Norbert Langermann]
 Ares is (c) Joerg Ruedenauer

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
using Ares.Data;
using Ares.Editor.Actions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Actions
{
    /// <summary>
    /// Undoing an add in the Project Explorer takes the elements out of the repository again,
    /// redoing it puts them back. Elements left in the repository kept their ids taken: after
    /// cut, paste, undo, undo the cut elements were registered under other ids, so the Editor
    /// resolved their ids (links, element editors) to the pasted copy.
    /// </summary>
    [TestClass]
    public class AddActionsRepositoryTests
    {
        private ISequentialContainer m_Inner;
        private IFileElement m_File;

        [TestInitialize]
        public void CreateElements()
        {
            Ares.Editor.Actions.Actions.Instance.Clear();
            m_Inner = DataModule.ElementFactory.CreateSequentialContainer("Inner");
            m_File = DataModule.ElementFactory.CreateFileElement("a.wav", SoundFileType.SoundEffect);
            m_Inner.AddElement(m_File);
        }

        [TestMethod]
        public void AddModeElement_UndoUnregisters_RedoRegisters()
        {
            IMode mode = DataModule.ProjectManager.CreateProject("Test").AddMode("Mode");
            IModeElement modeElement = DataModule.ElementFactory.CreateModeElement("Scene", m_Inner);
            TreeNode modeNode = new TreeNode("Mode") { Tag = mode };

            Ares.Editor.Actions.Actions.Instance.AddNew(new AddModeElementAction(modeNode, modeElement, new TreeNode("Scene") { Tag = modeElement }), null);
            AssertRegistered(modeElement);
            Ares.Editor.Actions.Actions.Instance.Undo(null);
            AssertNotRegistered(modeElement);
            Ares.Editor.Actions.Actions.Instance.Redo(null);
            AssertRegistered(modeElement);
        }

        [TestMethod]
        public void AddElementToContainer_UndoUnregisters_RedoRegisters()
        {
            ISequentialContainer outer = DataModule.ElementFactory.CreateSequentialContainer("Outer");
            TreeNode outerNode = new TreeNode("Outer") { Tag = outer };
            TreeNode node;

            Ares.Editor.Actions.Actions.Instance.AddNew(new AddElementAction(outerNode, outer, m_Inner, element => new TreeNode(element.Title) { Tag = element }, out node), null);
            AssertRegistered(null);
            Ares.Editor.Actions.Actions.Instance.Undo(null);
            AssertNotRegistered(null);
            Ares.Editor.Actions.Actions.Instance.Redo(null);
            AssertRegistered(null);
        }

        [TestMethod]
        public void AddSoundChoice_UndoUnregisters_RedoRegisters()
        {
            IBackgroundSounds sounds = DataModule.ElementFactory.CreateBackgroundSounds("Sounds");
            TreeNode soundsNode = new TreeNode("Sounds") { Tag = sounds };
            IElement choice = null;
            TreeNode node;

            Ares.Editor.Actions.Actions.Instance.AddNew(new AddSoundChoiceAction(soundsNode, sounds, "Choice", element => { choice = element; return new TreeNode(element.Title) { Tag = element }; }, out node), null);
            Assert.AreSame(choice, DataModule.ElementRepository.GetElement(choice.Id));
            Ares.Editor.Actions.Actions.Instance.Undo(null);
            Assert.IsNull(DataModule.ElementRepository.GetElement(choice.Id));
            Ares.Editor.Actions.Actions.Instance.Redo(null);
            Assert.AreSame(choice, DataModule.ElementRepository.GetElement(choice.Id));
        }

        [TestMethod]
        public void AddImportedMode_UndoUnregisters_RedoRegisters()
        {
            IProject project = DataModule.ProjectManager.CreateProject("Test");
            IMode mode = DataModule.ProjectManager.CreateProject("Source").AddMode("Imported");
            IModeElement modeElement = DataModule.ElementFactory.CreateModeElement("Scene", m_Inner);
            mode.AddElement(modeElement);
            TreeNode projectNode = new TreeNode("Test") { Tag = project };
            TreeNode modeNode;

            Ares.Editor.Actions.Actions.Instance.AddNew(new AddModeAction(projectNode, mode, out modeNode), project);
            AssertRegistered(modeElement);
            Ares.Editor.Actions.Actions.Instance.Undo(project);
            AssertNotRegistered(modeElement);
            Ares.Editor.Actions.Actions.Instance.Redo(project);
            AssertRegistered(modeElement);
        }

        [TestMethod]
        public void UndoOfAddModeElement_ReportsTheElementsAsRemoved()
        {
            IMode mode = DataModule.ProjectManager.CreateProject("Test").AddMode("Mode");
            IModeElement modeElement = DataModule.ElementFactory.CreateModeElement("Scene", m_Inner);
            TreeNode modeNode = new TreeNode("Mode") { Tag = mode };
            Ares.Editor.Actions.Actions.Instance.AddNew(new AddModeElementAction(modeNode, modeElement, new TreeNode("Scene") { Tag = modeElement }), null);

            // open element editors close on "removed"
            AssertReportedRemovedOnUndo(m_File.Id);
        }

        [TestMethod]
        public void UndoOfAddElementToContainer_ReportsTheElementsAsRemoved()
        {
            ISequentialContainer outer = DataModule.ElementFactory.CreateSequentialContainer("Outer");
            TreeNode node;
            Ares.Editor.Actions.Actions.Instance.AddNew(new AddElementAction(new TreeNode("Outer") { Tag = outer }, outer, m_Inner, element => new TreeNode(element.Title) { Tag = element }, out node), null);

            AssertReportedRemovedOnUndo(m_File.Id);
        }

        private static void AssertReportedRemovedOnUndo(int elementId)
        {
            bool removed = false;
            Action<int, ElementChanges.ChangeType> listener = (id, change) => removed |= change == ElementChanges.ChangeType.Removed;
            ElementChanges.Instance.AddListener(elementId, listener);
            try
            {
                Ares.Editor.Actions.Actions.Instance.Undo(null);
            }
            finally
            {
                ElementChanges.Instance.RemoveListener(elementId, listener);
            }
            Assert.IsTrue(removed, "not reported as removed");
        }

        private void AssertRegistered(IModeElement modeElement)
        {
            if (modeElement != null)
                Assert.AreSame(modeElement, DataModule.ElementRepository.GetElement(modeElement.Id), "mode element");
            Assert.AreSame(m_Inner, DataModule.ElementRepository.GetElement(m_Inner.Id), "container");
            Assert.AreSame(m_File, DataModule.ElementRepository.GetElement(m_File.Id), "sub-element");
        }

        private void AssertNotRegistered(IModeElement modeElement)
        {
            if (modeElement != null)
                Assert.IsNull(DataModule.ElementRepository.GetElement(modeElement.Id), "mode element");
            Assert.IsNull(DataModule.ElementRepository.GetElement(m_Inner.Id), "container");
            Assert.IsNull(DataModule.ElementRepository.GetElement(m_File.Id), "sub-element");
        }
    }
}
