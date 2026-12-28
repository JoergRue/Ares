/*
 Copyright (c) 2026  [Norbert Langermann]
 Ares is (c) Joerg Ruedenauer, fix added by Norbert Langermann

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
using Avalonia.Input;
using Ares.Editor.Actions;

namespace Ares.Editor.Controls
{
    /// <summary>
    /// Decides which drag &amp; drop effects are allowed inside a tree.
    /// </summary>
    public static class TreeDropRules
    {
        /// <summary>
        /// Returns the effect to use when the dragged nodes are dropped onto the target.
        /// draggedNodes is null if the drag didn't start in this tree.
        /// </summary>
        public static DragDropEffects AllowedEffect(DragDropEffects effect, TreeNode target, IEnumerable<TreeNode> draggedNodes)
        {
            // A move imports a copy at the target, then deletes the dragged nodes.
            // Inside a dragged node, that deletion would take the copy with it.
            if (effect == DragDropEffects.Move && IsInsideAny(target, draggedNodes))
                return DragDropEffects.None;
            return effect;
        }

        private static bool IsInsideAny(TreeNode target, IEnumerable<TreeNode> draggedNodes)
        {
            if (draggedNodes == null)
                return false;
            for (TreeNode node = target; node != null; node = node.Parent)
            {
                foreach (TreeNode draggedNode in draggedNodes)
                {
                    if (node == draggedNode)
                        return true;
                }
            }
            return false;
        }
    }
}
