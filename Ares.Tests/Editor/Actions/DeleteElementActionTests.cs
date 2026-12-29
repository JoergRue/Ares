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
using System.Linq;
using Ares.Data;
using Ares.Editor.Actions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Actions
{
    /// <summary>
    /// The project tree hides file elements, so a node's tree index can differ
    /// from the element's index in its container.
    /// </summary>
    [TestClass]
    public class DeleteElementActionTests
    {
        [TestInitialize]
        public void ResetActions()
        {
            Ares.Editor.Actions.Actions.Instance.Clear();
        }

        [TestMethod]
        public void Undo_FileElementBeforeDeletedElement_RestoresDeletedElement()
        {
            ISequentialContainer list = DataModule.ElementFactory.CreateSequentialContainer("L");
            IFileElement file = DataModule.ElementFactory.CreateFileElement("F.mp3", SoundFileType.Music);
            ISequentialContainer subList = DataModule.ElementFactory.CreateSequentialContainer("S");
            list.AddElement(file);
            list.AddElement(subList);
            TreeNode subListNode = CreateTree(list, subList);

            Ares.Editor.Actions.Actions.Instance.AddNew(new DeleteElementAction(subListNode), null);
            Ares.Editor.Actions.Actions.Instance.Undo(null);

            CollectionAssert.AreEqual(new IElement[] { file, subList }, InnerElements(list));
        }

        [TestMethod]
        public void Undo_FileElementBetweenShownElements_RestoresDeletedElementAtItsPosition()
        {
            ISequentialContainer list = DataModule.ElementFactory.CreateSequentialContainer("L");
            ISequentialContainer first = DataModule.ElementFactory.CreateSequentialContainer("S1");
            IFileElement file = DataModule.ElementFactory.CreateFileElement("F.mp3", SoundFileType.Music);
            ISequentialContainer last = DataModule.ElementFactory.CreateSequentialContainer("S2");
            list.AddElement(first);
            list.AddElement(file);
            list.AddElement(last);
            TreeNode[] nodes = CreateTree(list, first, last).Parent.Nodes.Cast<TreeNode>().ToArray();

            Ares.Editor.Actions.Actions.Instance.AddNew(new DeleteElementAction(nodes[1]), null);
            Ares.Editor.Actions.Actions.Instance.Undo(null);

            CollectionAssert.AreEqual(new IElement[] { first, file, last }, InnerElements(list));
        }

        [TestMethod]
        public void Redo_AfterUndo_DeletesTheSameElementAgain()
        {
            ISequentialContainer list = DataModule.ElementFactory.CreateSequentialContainer("L");
            ISequentialContainer first = DataModule.ElementFactory.CreateSequentialContainer("S1");
            IFileElement file = DataModule.ElementFactory.CreateFileElement("F.mp3", SoundFileType.Music);
            ISequentialContainer last = DataModule.ElementFactory.CreateSequentialContainer("S2");
            list.AddElement(first);
            list.AddElement(file);
            list.AddElement(last);
            TreeNode lastNode = CreateTree(list, first, last);

            Ares.Editor.Actions.Actions.Instance.AddNew(new DeleteElementAction(lastNode), null);
            Ares.Editor.Actions.Actions.Instance.Undo(null);
            Ares.Editor.Actions.Actions.Instance.Redo(null);

            CollectionAssert.AreEqual(new IElement[] { first, file }, InnerElements(list));
        }

        /// <summary>
        /// Builds the nodes the project explorer shows for the container
        /// (file elements have no node) and returns the last child node.
        /// </summary>
        private static TreeNode CreateTree(IElement container, params IElement[] shownChildren)
        {
            TreeNode parent = new TreeNode(container.Title) { Tag = container };
            TreeNode child = null;
            foreach (IElement element in shownChildren)
            {
                child = new TreeNode(element.Title) { Tag = element };
                parent.Nodes.Add(child);
            }
            return child;
        }

        private static IElement[] InnerElements(IGeneralElementContainer container)
        {
            return container.GetGeneralElements().Select(e => e.InnerElement).ToArray();
        }
    }
}
