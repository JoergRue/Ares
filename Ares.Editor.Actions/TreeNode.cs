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
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace Ares.Editor.Actions
{
    /// <summary>
    /// A node of the Editor's project tree. Independent of the GUI toolkit: the tree view
    /// shows these nodes (Text, Nodes, IsExpanded, ImageIndex), and the undoable actions
    /// change them. Members are named as in the former WinForms TreeNode.
    /// </summary>
    public class TreeNode : INotifyPropertyChanged
    {
        public TreeNode()
        {
            Nodes = new TreeNodeCollection(this);
        }

        public TreeNode(String text)
            : this()
        {
            m_Text = text;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged(String name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        private String m_Text = String.Empty;
        public String Text
        {
            get { return m_Text; }
            set { if (m_Text != value) { m_Text = value; OnPropertyChanged(nameof(Text)); } }
        }

        /// <summary>The model object of the node (project, mode, mode element, element, ...).</summary>
        public Object Tag { get; set; }

        public TreeNodeCollection Nodes { get; private set; }

        public TreeNode Parent { get; internal set; }

        /// <summary>Position in the parent's nodes, or -1.</summary>
        public int Index
        {
            get { return Parent != null ? Parent.Nodes.IndexOf(this) : -1; }
        }

        private bool m_IsExpanded;
        public bool IsExpanded
        {
            get { return m_IsExpanded; }
            set { if (m_IsExpanded != value) { m_IsExpanded = value; OnPropertyChanged(nameof(IsExpanded)); } }
        }

        public void Expand()
        {
            IsExpanded = true;
        }

        public void Collapse()
        {
            IsExpanded = false;
        }

        public void ExpandAll()
        {
            Expand();
            foreach (TreeNode node in Nodes)
                node.ExpandAll();
        }

        private int m_ImageIndex = -1;
        /// <summary>Which icon the node shows (the GUI maps the index to an image); -1: none.</summary>
        public int ImageIndex
        {
            get { return m_ImageIndex; }
            set { if (m_ImageIndex != value) { m_ImageIndex = value; OnPropertyChanged(nameof(ImageIndex)); } }
        }

        /// <summary>Kept for compatibility: the selected node shows the same icon.</summary>
        public int SelectedImageIndex
        {
            get { return ImageIndex; }
            set { ImageIndex = value; }
        }

        private bool m_IsDisabled;
        /// <summary>Shown greyed out (e.g. elements that are not visible in the player).</summary>
        public bool IsDisabled
        {
            get { return m_IsDisabled; }
            set { if (m_IsDisabled != value) { m_IsDisabled = value; OnPropertyChanged(nameof(IsDisabled)); } }
        }

        /// <summary>A context menu (of the GUI) for this node, if it has its own.</summary>
        public Object ContextMenu
        {
            get { return m_ContextMenu; }
            set { if (m_ContextMenu != value) { m_ContextMenu = value; OnPropertyChanged(nameof(ContextMenu)); } }
        }
        private Object m_ContextMenu;

        /// <summary>The root of the tree this node belongs to.</summary>
        public TreeNode Root
        {
            get { TreeNode node = this; while (node.Parent != null) node = node.Parent; return node; }
        }

        public override String ToString()
        {
            return Text;
        }
    }

    /// <summary>The child nodes of a <see cref="TreeNode"/>; keeps their Parent up to date.</summary>
    public class TreeNodeCollection : ObservableCollection<TreeNode>
    {
        private readonly TreeNode m_Owner;

        /// <summary>A collection of top-level nodes (their Parent is null), such as the nodes of a tree view.</summary>
        public TreeNodeCollection()
            : this(null)
        {
        }

        internal TreeNodeCollection(TreeNode owner)
        {
            m_Owner = owner;
        }

        protected override void InsertItem(int index, TreeNode item)
        {
            item.Parent?.Nodes.Remove(item);
            item.Parent = m_Owner;
            base.InsertItem(index, item);
        }

        protected override void SetItem(int index, TreeNode item)
        {
            this[index].Parent = null;
            item.Parent?.Nodes.Remove(item);
            item.Parent = m_Owner;
            base.SetItem(index, item);
        }

        protected override void RemoveItem(int index)
        {
            this[index].Parent = null;
            base.RemoveItem(index);
        }

        protected override void ClearItems()
        {
            foreach (TreeNode node in this)
                node.Parent = null;
            base.ClearItems();
        }

        public void AddRange(System.Collections.Generic.IEnumerable<TreeNode> nodes)
        {
            foreach (TreeNode node in nodes)
                Add(node);
        }
    }
}
