/*
 Copyright (c) 2026 [Joerg Ruedenauer]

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
using Ares.Data;
using Ares.Editor.Actions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Actions
{
    /// <summary>
    /// After elements are added to a container through an element editor, or a removal is undone,
    /// the element repository must know the elements themselves and their sub-elements (X10).
    /// </summary>
    [TestClass]
    public class ContainerElementsRepositoryTests
    {
        private ISequentialContainer m_List;
        private ISequentialContainer m_Inner;
        private IFileElement m_File;

        [TestInitialize]
        public void CreateElements()
        {
            Ares.Editor.Actions.Actions.Instance.Clear();
            m_List = DataModule.ElementFactory.CreateSequentialContainer("List");
            m_Inner = DataModule.ElementFactory.CreateSequentialContainer("Inner");
            m_File = DataModule.ElementFactory.CreateFileElement("a.wav", SoundFileType.SoundEffect);
            m_Inner.AddElement(m_File);
        }

        [TestMethod]
        public void AddedContainer_IsInTheRepositoryWithItsSubElements()
        {
            Ares.Editor.Actions.Actions.Instance.AddNew(new AddContainerElementsAction(null, m_List, new List<IElement> { m_Inner }, 0), null);

            AssertRegistered();
        }

        [TestMethod]
        public void UndoOfARemoval_PutsTheContainerAndItsSubElementsBack()
        {
            m_List.AddElement(m_Inner);
            Ares.Editor.Actions.Actions.Instance.AddNew(new RemoveContainerElementsAction(null, m_List, new List<IElement> { m_List.GetGeneralElements()[0] }), null);
            Assert.IsNull(DataModule.ElementRepository.GetElement(m_File.Id), "the removal must unregister the sub-elements");

            Ares.Editor.Actions.Actions.Instance.Undo(null);

            AssertRegistered();
        }

        [TestMethod]
        public void RedoOfAnAdd_PutsTheContainerAndItsSubElementsBack()
        {
            Ares.Editor.Actions.Actions.Instance.AddNew(new AddContainerElementsAction(null, m_List, new List<IElement> { m_Inner }, 0), null);
            Ares.Editor.Actions.Actions.Instance.Undo(null);

            Ares.Editor.Actions.Actions.Instance.Redo(null);

            AssertRegistered();
        }

        private void AssertRegistered()
        {
            Assert.AreSame(m_Inner, DataModule.ElementRepository.GetElement(m_Inner.Id), "the id must map to the container, not to its wrapper");
            Assert.AreSame(m_File, DataModule.ElementRepository.GetElement(m_File.Id), "the sub-element must be registered");
        }
    }
}
