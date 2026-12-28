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
using Avalonia.Input;
using Ares.Editor.Actions;
using Ares.Editor.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Controls
{
    [TestClass]
    public class TreeDropRulesTests
    {
        private TreeNode m_Parent;
        private TreeNode m_Dragged;
        private TreeNode m_Child;
        private TreeNode m_GrandChild;
        private TreeNode m_Sibling;

        [TestInitialize]
        public void CreateTree()
        {
            m_Parent = new TreeNode("Mode");
            m_Dragged = new TreeNode("Sequential list");
            m_Child = new TreeNode("Child list");
            m_GrandChild = new TreeNode("File");
            m_Sibling = new TreeNode("Other list");
            m_Parent.Nodes.Add(m_Dragged);
            m_Parent.Nodes.Add(m_Sibling);
            m_Dragged.Nodes.Add(m_Child);
            m_Child.Nodes.Add(m_GrandChild);
        }

        [TestMethod]
        public void Move_OntoTheDraggedNodeItself_IsRejected()
        {
            Assert.AreEqual(DragDropEffects.None, TreeDropRules.AllowedEffect(DragDropEffects.Move, m_Dragged, new[] { m_Dragged }));
        }

        [TestMethod]
        public void Move_OntoADescendantOfTheDraggedNode_IsRejected()
        {
            Assert.AreEqual(DragDropEffects.None, TreeDropRules.AllowedEffect(DragDropEffects.Move, m_GrandChild, new[] { m_Dragged }));
        }

        [TestMethod]
        public void Move_OntoADescendantOfAnyDraggedNode_IsRejected()
        {
            Assert.AreEqual(DragDropEffects.None, TreeDropRules.AllowedEffect(DragDropEffects.Move, m_Child, new[] { m_Sibling, m_Dragged }));
        }

        [TestMethod]
        public void Move_OntoASibling_IsAllowed()
        {
            Assert.AreEqual(DragDropEffects.Move, TreeDropRules.AllowedEffect(DragDropEffects.Move, m_Sibling, new[] { m_Dragged }));
        }

        [TestMethod]
        public void Move_OntoTheParent_IsAllowed()
        {
            Assert.AreEqual(DragDropEffects.Move, TreeDropRules.AllowedEffect(DragDropEffects.Move, m_Parent, new[] { m_Dragged }));
        }

        [TestMethod]
        public void Move_FromOutsideThisTree_IsAllowed()
        {
            Assert.AreEqual(DragDropEffects.Move, TreeDropRules.AllowedEffect(DragDropEffects.Move, m_Dragged, null));
        }

        [TestMethod]
        public void Copy_OntoTheDraggedNodeItself_IsAllowed()
        {
            Assert.AreEqual(DragDropEffects.Copy, TreeDropRules.AllowedEffect(DragDropEffects.Copy, m_Dragged, new[] { m_Dragged }));
        }

        [TestMethod]
        public void Link_OntoTheDraggedNodeItself_IsAllowed()
        {
            // Self-links are a separate problem (T7), not decided here.
            Assert.AreEqual(DragDropEffects.Link, TreeDropRules.AllowedEffect(DragDropEffects.Link, m_Dragged, new[] { m_Dragged }));
        }

        [TestMethod]
        public void AfterMove_OnlyNodesAddedAtTheTarget_AreRemoved()
        {
            // T2: e.g. a mode and a mode element dragged onto a mode; only the mode element is added there.
            CollectionAssert.AreEqual(new[] { m_Sibling },
                TreeDropRules.NodesToRemoveAfterMove(new[] { m_Dragged, m_Sibling }, new[] { false, true }));
        }

        [TestMethod]
        public void AfterMove_AllNodesAddedAtTheTarget_AreAllRemoved()
        {
            CollectionAssert.AreEqual(new[] { m_Dragged, m_Sibling },
                TreeDropRules.NodesToRemoveAfterMove(new[] { m_Dragged, m_Sibling }, new[] { true, true }));
        }

        [TestMethod]
        public void AfterMove_WithoutKnownDropResult_NothingIsRemoved()
        {
            Assert.AreEqual(0, TreeDropRules.NodesToRemoveAfterMove(new[] { m_Dragged }, null).Count);
        }

        [TestMethod]
        public void AfterMove_WithDropResultForOtherNodes_NothingIsRemoved()
        {
            Assert.AreEqual(0, TreeDropRules.NodesToRemoveAfterMove(new[] { m_Dragged, m_Sibling }, new[] { true }).Count);
        }
    }
}
