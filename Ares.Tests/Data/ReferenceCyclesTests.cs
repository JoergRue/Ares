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
using Ares.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Data
{
    /// <summary>
    /// Links that start the element they are in again (T7).
    /// </summary>
    [TestClass]
    public class ReferenceCyclesTests
    {
        private static IReferenceElement AddLink(IGeneralElementContainer container, IElement target)
        {
            IReferenceElement link = DataModule.ElementFactory.CreateReferenceElement(target.Id);
            container.AddGeneralElement(link);
            return link;
        }

        private static IFileElement File(string name)
        {
            return DataModule.ElementFactory.CreateFileElement(name, SoundFileType.SoundEffect);
        }

        [TestMethod]
        public void LinkToTheOwnContainer_IsInACycle()
        {
            ISequentialContainer list = DataModule.ElementFactory.CreateSequentialContainer("A");
            IReferenceElement link = AddLink(list, list);

            Assert.IsTrue(ReferenceCycles.IsInCycle(link));
        }

        [TestMethod]
        public void LinkToTheOwnParallelContainer_IsInACycle()
        {
            IElementContainer<IParallelElement> parallel = DataModule.ElementFactory.CreateParallelContainer("P");
            parallel.AddElement(File("a.wav"));
            IReferenceElement link = AddLink(parallel, parallel);

            Assert.IsTrue(ReferenceCycles.IsInCycle(link));
        }

        [TestMethod]
        public void LinkToAnOuterContainer_IsInACycle()
        {
            ISequentialContainer outer = DataModule.ElementFactory.CreateSequentialContainer("Outer");
            IElementContainer<IChoiceElement> inner = DataModule.ElementFactory.CreateChoiceContainer("Inner");
            outer.AddElement(inner);
            IReferenceElement link = AddLink(inner, outer);

            Assert.IsTrue(ReferenceCycles.IsInCycle(link));
        }

        [TestMethod]
        public void TwoContainersLinkingEachOther_BothLinksAreInACycle()
        {
            ISequentialContainer a = DataModule.ElementFactory.CreateSequentialContainer("A");
            ISequentialContainer b = DataModule.ElementFactory.CreateSequentialContainer("B");
            IReferenceElement linkToB = AddLink(a, b);
            IReferenceElement linkToA = AddLink(b, a);

            Assert.IsTrue(ReferenceCycles.IsInCycle(linkToB));
            Assert.IsTrue(ReferenceCycles.IsInCycle(linkToA));
        }

        [TestMethod]
        public void LinkToAnotherContainer_IsNotInACycle()
        {
            ISequentialContainer a = DataModule.ElementFactory.CreateSequentialContainer("A");
            ISequentialContainer b = DataModule.ElementFactory.CreateSequentialContainer("B");
            b.AddElement(File("b.wav"));
            IReferenceElement linkToB = AddLink(a, b);
            AddLink(a, b); // a second link to the same element is no cycle either

            Assert.IsFalse(ReferenceCycles.IsInCycle(linkToB));
        }

        [TestMethod]
        public void LinkToTheContainerItself_WouldCreateACycle()
        {
            ISequentialContainer a = DataModule.ElementFactory.CreateSequentialContainer("A");

            Assert.IsTrue(ReferenceCycles.WouldCreateCycle(a, a, true));
        }

        [TestMethod]
        public void CopyOfTheContainerIntoItself_WouldNotCreateACycle()
        {
            ISequentialContainer a = DataModule.ElementFactory.CreateSequentialContainer("A");
            a.AddElement(File("a.wav"));

            Assert.IsFalse(ReferenceCycles.WouldCreateCycle(a, a, false));
        }

        [TestMethod]
        public void CopyOfALinkToTheContainer_WouldCreateACycle()
        {
            ISequentialContainer a = DataModule.ElementFactory.CreateSequentialContainer("A");
            ISequentialContainer other = DataModule.ElementFactory.CreateSequentialContainer("Other");
            IReferenceElement link = AddLink(other, a);

            Assert.IsTrue(ReferenceCycles.WouldCreateCycle(a, link, false));
        }

        [TestMethod]
        public void CopyOfAContainerWithALinkToTheTarget_WouldCreateACycle()
        {
            ISequentialContainer a = DataModule.ElementFactory.CreateSequentialContainer("A");
            ISequentialContainer copied = DataModule.ElementFactory.CreateSequentialContainer("C");
            AddLink(copied, a);

            Assert.IsTrue(ReferenceCycles.WouldCreateCycle(a, copied, false));
        }

        [TestMethod]
        public void LinkToAContainerThatHoldsTheTarget_WouldCreateACycle()
        {
            ISequentialContainer outer = DataModule.ElementFactory.CreateSequentialContainer("Outer");
            ISequentialContainer inner = DataModule.ElementFactory.CreateSequentialContainer("Inner");
            outer.AddElement(inner);

            Assert.IsTrue(ReferenceCycles.WouldCreateCycle(inner, outer, true));
            Assert.IsFalse(ReferenceCycles.WouldCreateCycle(outer, inner, false), "a copy of the inner container is fine");
        }

        [TestMethod]
        public void LinkIntoAModeElementsContainer_UsesTheStartElement()
        {
            ISequentialContainer a = DataModule.ElementFactory.CreateSequentialContainer("A");
            IModeElement modeElement = DataModule.ElementFactory.CreateModeElement("A", a);

            Assert.IsTrue(ReferenceCycles.WouldCreateCycle(modeElement, a, true));
        }

        [TestMethod]
        public void LinkToAnUnrelatedElement_WouldNotCreateACycle()
        {
            ISequentialContainer a = DataModule.ElementFactory.CreateSequentialContainer("A");
            ISequentialContainer b = DataModule.ElementFactory.CreateSequentialContainer("B");
            AddLink(b, DataModule.ElementFactory.CreateSequentialContainer("C"));

            Assert.IsFalse(ReferenceCycles.WouldCreateCycle(a, b, true));
        }
    }
}
