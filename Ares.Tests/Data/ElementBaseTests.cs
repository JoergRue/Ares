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
using Ares.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Data
{
    /// <summary>
    /// Ids, clones and the properties that container elements pass on to their inner element.
    /// </summary>
    [TestClass]
    public class ElementBaseTests
    {
        [TestMethod]
        public void Clone_RepositoryResolvesCloneIdToTheClone()
        {
            IElement original = DataModule.ElementFactory.CreateSequentialContainer("Original");

            IElement clone = original.Clone();

            Assert.AreNotEqual(original.Id, clone.Id);
            Assert.AreSame(clone, DataModule.ElementRepository.GetElement(clone.Id));
            Assert.AreSame(original, DataModule.ElementRepository.GetElement(original.Id));
        }

        [TestMethod]
        public void AddElement_IdTaken_ElementGetsTheNewId()
        {
            IElement element = DataModule.ElementFactory.CreateSequentialContainer("Element");
            int oldId = element.Id;

            int newId = DataModule.ElementRepository.AddElement(element);

            Assert.AreNotEqual(oldId, newId);
            Assert.AreEqual(newId, element.Id);
            Assert.AreSame(element, DataModule.ElementRepository.GetElement(newId));
        }

        [TestMethod]
        public void ContainerElement_SetsSoundVolume_SetsTheInnerElementsSoundFlag()
        {
            ISequentialContainer container = DataModule.ElementFactory.CreateSequentialContainer("Container");
            ISequentialElement wrapper = container.AddElement(DataModule.ElementFactory.CreateSequentialContainer("Inner"));

            wrapper.SetsSoundVolume = true;

            Assert.IsTrue(wrapper.InnerElement.SetsSoundVolume);
            Assert.IsFalse(wrapper.InnerElement.SetsMusicVolume);
        }
    }
}
