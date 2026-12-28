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
using System;
using System.Collections.Generic;

namespace Ares.Data
{
    /// <summary>
    /// Links (reference elements) that start the element they are in again, directly or through
    /// other links: a sequential list [link to itself] recurses until the stack overflows, a
    /// parallel container [file, link to itself] starts players without end. Repeating is done
    /// with the repeat settings instead.
    /// </summary>
    public static class ReferenceCycles
    {
        /// <summary>
        /// True if playing the element plays the target: it is the target, contains it, 
        /// or links to an element that does.
        /// </summary>
        public static bool Reaches(IElement element, IElement target)
        {
            return Reaches(element, target, new HashSet<IElement>());
        }

        private static bool Reaches(IElement element, IElement target, HashSet<IElement> visited)
        {
            if (element == null || target == null)
                return false;
            if (element is IContainerElement wrapper)
                element = wrapper.InnerElement;
            if (target is IContainerElement targetWrapper)
                target = targetWrapper.InnerElement;
            if (ReferenceEquals(element, target) || element.Id == target.Id)
                return true;
            if (!visited.Add(element))
                return false;
            if (element is IGeneralElementContainer container)
            {
                foreach (IContainerElement child in container.GetGeneralElements())
                {
                    if (Reaches(child.InnerElement, target, visited))
                        return true;
                }
            }
            else if (element is IReferenceElement reference)
            {
                return Reaches(DataModule.ElementRepository.GetElement(reference.ReferencedId), target, visited);
            }
            else if (element is IModeElement modeElement)
            {
                return Reaches(modeElement.StartElement, target, visited);
            }
            return false;
        }

        /// <summary>
        /// True if the link starts itself again: the element it links to contains it.
        /// </summary>
        public static bool IsInCycle(IReferenceElement reference)
        {
            IElement referencedElement = DataModule.ElementRepository.GetElement(reference.ReferencedId);
            return referencedElement != null && Reaches(referencedElement, reference);
        }

        /// <summary>
        /// True if adding the element to the container would create such a cycle.
        /// asLink: a link to the element is added; otherwise a copy of it (a copied link 
        /// still links to the same element).
        /// </summary>
        public static bool WouldCreateCycle(IElement container, IXmlWritable element, bool asLink)
        {
            if (container is IModeElement modeElement)
                container = modeElement.StartElement;
            if (!(container is IGeneralElementContainer) || element == null)
                return false;
            if (element is IContainerElement wrapper)
                element = wrapper.InnerElement;
            if (element is IReferenceElement reference)
                return Reaches(DataModule.ElementRepository.GetElement(reference.ReferencedId), container);
            if (asLink)
                return element is IElement linked && Reaches(linked, container);
            // a copy is a new element: only the links inside it can lead back to the container
            if (element is IModeElement copiedModeElement)
                return WouldCreateCycle(container, copiedModeElement.StartElement, false);
            if (element is IGeneralElementContainer copiedContainer)
            {
                foreach (IContainerElement child in copiedContainer.GetGeneralElements())
                {
                    if (WouldCreateCycle(container, child.InnerElement, false))
                        return true;
                }
            }
            return false;
        }
    }
}
