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
using Ares.Data;
using Ares.Editor.Actions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Actions
{
    /// <summary>
    /// Deleting rows that are not next to each other from an element editor list.
    /// </summary>
    [TestClass]
    public class RemoveContainerElementsActionTests
    {
        [TestInitialize]
        public void ResetActions()
        {
            Ares.Editor.Actions.Actions.Instance.Clear();
        }

        [TestMethod]
        public void Undo_NonContiguousRemovalFromSequentialContainer_RestoresTheOriginalOrder()
        {
            ISequentialContainer container = DataModule.ElementFactory.CreateSequentialContainer("L");
            IElement[] files = AddFiles(container);

            RemoveSecondAndFourth(container);
            Ares.Editor.Actions.Actions.Instance.Undo(null);

            CollectionAssert.AreEqual(files, InnerElements(container));
        }

        [TestMethod]
        public void Undo_NonContiguousRemovalFromParallelContainer_RestoresTheOriginalOrder()
        {
            IGeneralElementContainer container = DataModule.ElementFactory.CreateParallelContainer("P");
            IElement[] files = AddFiles(container);

            RemoveSecondAndFourth(container);
            Ares.Editor.Actions.Actions.Instance.Undo(null);

            CollectionAssert.AreEqual(files, InnerElements(container));
        }

        [TestMethod]
        public void Redo_NonContiguousRemoval_RemovesTheSameElementsAgainAndUndoesCleanly()
        {
            ISequentialContainer container = DataModule.ElementFactory.CreateSequentialContainer("L");
            IElement[] files = AddFiles(container);
            RemoveSecondAndFourth(container);
            Ares.Editor.Actions.Actions.Instance.Undo(null);

            Ares.Editor.Actions.Actions.Instance.Redo(null);
            CollectionAssert.AreEqual(new[] { files[0], files[2], files[4] }, InnerElements(container));

            Ares.Editor.Actions.Actions.Instance.Undo(null);
            CollectionAssert.AreEqual(files, InnerElements(container));
        }

        /// <returns>A, B, C, D, E</returns>
        private static IElement[] AddFiles(IGeneralElementContainer container)
        {
            return new[] { "A", "B", "C", "D", "E" }
                .Select(name => container.AddGeneralElement(DataModule.ElementFactory.CreateFileElement(name + ".wav", SoundFileType.SoundEffect)))
                .Select(containerElement => ((IContainerElement)containerElement).InnerElement)
                .ToArray();
        }

        /// <summary>
        /// Removes B and D the way the element editor list does: the selected
        /// container elements in ascending order.
        /// </summary>
        private static void RemoveSecondAndFourth(IGeneralElementContainer container)
        {
            IList<IContainerElement> elements = container.GetGeneralElements();
            List<IElement> removed = new List<IElement> { elements[1], elements[3] };
            Ares.Editor.Actions.Actions.Instance.AddNew(new RemoveContainerElementsAction(null, container, removed), null);
        }

        private static IElement[] InnerElements(IGeneralElementContainer container)
        {
            return container.GetGeneralElements().Select(e => e.InnerElement).ToArray();
        }
    }
}
