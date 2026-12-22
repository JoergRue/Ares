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
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Ares.Editor.Actions;

namespace Ares.Editor
{
    /// <summary>Arguments of <see cref="AresTreeView.AfterLabelEdit"/>.</summary>
    public class NodeLabelEditEventArgs : EventArgs
    {
        public NodeLabelEditEventArgs(TreeNode node, String label)
        {
            Node = node;
            Label = label;
        }

        public TreeNode Node { get; private set; }

        /// <summary>The new text; null if the user cancelled the edit.</summary>
        public String Label { get; private set; }

        /// <summary>Set to keep the node's old text.</summary>
        public bool CancelEdit { get; set; }
    }

    /// <summary>Arguments of <see cref="AresTreeView.AfterSelect"/>.</summary>
    public class TreeSelectionEventArgs : EventArgs
    {
        public TreeSelectionEventArgs(TreeNode oldNode, TreeNode newNode)
        {
            OldNode = oldNode;
            Node = newNode;
        }

        /// <summary>The node that was the selected node before.</summary>
        public TreeNode OldNode { get; private set; }

        /// <summary>The selected node now.</summary>
        public TreeNode Node { get; private set; }
    }

    /// <summary>Arguments of <see cref="AresTreeView.ItemDrag"/>: start a drag operation with <see cref="PressedArgs"/>.</summary>
    public class TreeItemDragEventArgs : EventArgs
    {
        public TreeItemDragEventArgs(PointerPressedEventArgs pressedArgs)
        {
            PressedArgs = pressedArgs;
        }

        public PointerPressedEventArgs PressedArgs { get; private set; }
    }

    /// <summary>
    /// The tree of the project and file explorers: an Avalonia TreeView over <see cref="TreeNode"/>s
    /// with multiple selection, icons, in-place renaming, drag start detection, and the members the
    /// former WinForms tree offered (Nodes, SelectedNode, SelectedNodes, GetNodeAt, BeginEdit).
    /// A node's ContextMenu (an Avalonia ContextMenu) opens when the node is right-clicked.
    /// </summary>
    public class AresTreeView : TreeView
    {
        protected override Type StyleKeyOverride => typeof(TreeView);

        public AresTreeView()
        {
            Nodes = new TreeNodeCollection();
            ItemsSource = Nodes;
            SelectionMode = SelectionMode.Multiple;
            ItemTemplate = new FuncTreeDataTemplate<TreeNode>(CreateItem, node => node.Nodes);
            Styles.Add(new Style(x => x.OfType<TreeViewItem>())
            {
                Setters =
                {
                    new Setter(TreeViewItem.IsExpandedProperty, new Binding(nameof(TreeNode.IsExpanded)) { Mode = BindingMode.TwoWay }),
                }
            });
            SelectionChanged += OnSelectionChanged;
            AddHandler(PointerPressedEvent, OnPreviewPointerPressed, RoutingStrategies.Tunnel);
            AddHandler(PointerMovedEvent, OnPreviewPointerMoved, RoutingStrategies.Tunnel);
            AddHandler(PointerReleasedEvent, OnPreviewPointerReleased, RoutingStrategies.Tunnel, true);
        }

        /// <summary>The top-level nodes.</summary>
        public TreeNodeCollection Nodes { get; private set; }

        /// <summary>The node icons; a node's ImageIndex selects one.</summary>
        public IList<Bitmap> Images { get; set; }

        /// <summary>Whether <see cref="BeginEdit"/> may rename nodes.</summary>
        public bool LabelEdit { get; set; }

        /// <summary>After the user finished renaming a node. Unless cancelled, the node then gets the new text.</summary>
        public event EventHandler<NodeLabelEditEventArgs> AfterLabelEdit;

        /// <summary>After the selected node changed.</summary>
        public event EventHandler<TreeSelectionEventArgs> AfterSelect;

        /// <summary>The user moved the pressed mouse far enough to start dragging the selected nodes.</summary>
        public event EventHandler<TreeItemDragEventArgs> ItemDrag;

        private TreeNode m_LastSelectedNode;

        /// <summary>The selected node (the one selected last), or null.</summary>
        public TreeNode SelectedNode
        {
            get
            {
                return SelectedItem as TreeNode;
            }
            set
            {
                if (value == null)
                {
                    SelectedItems.Clear();
                    return;
                }
                for (TreeNode parent = value.Parent; parent != null; parent = parent.Parent)
                {
                    parent.IsExpanded = true;
                }
                if (SelectedItems.Count != 1 || SelectedItem != value)
                {
                    SelectedItems.Clear();
                    SelectedItem = value;
                }
                EnsureVisible(value);
            }
        }

        /// <summary>All selected nodes.</summary>
        public List<TreeNode> SelectedNodes
        {
            get
            {
                return SelectedItems.OfType<TreeNode>().ToList();
            }
        }

        private List<TreeNode> m_DetachedSelection;

        private bool IsInTree(TreeNode node)
        {
            return node != null && Nodes.Contains(node.Root);
        }

        private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Actions move nodes by removing and inserting them again; the selection model drops
            // a removed item at once. Wait until the action is done and select such nodes again.
            List<TreeNode> detached = e.RemovedItems.OfType<TreeNode>().Where(node => !IsInTree(node)).ToList();
            if (detached.Count > 0)
            {
                bool restorePosted = m_DetachedSelection != null;
                m_DetachedSelection = (m_DetachedSelection ?? new List<TreeNode>()).Union(detached).ToList();
                if (!restorePosted)
                    Dispatcher.UIThread.Post(RestoreDetachedSelection);
                if (SelectedNode == null)
                    return; // AfterSelect follows when the nodes don't come back
            }
            RaiseAfterSelect();
        }

        private void RestoreDetachedSelection()
        {
            List<TreeNode> nodes = m_DetachedSelection.Where(IsInTree).ToList();
            m_DetachedSelection = null;
            foreach (TreeNode node in nodes)
            {
                if (!SelectedItems.Contains(node))
                    SelectedItems.Add(node);
            }
            RaiseAfterSelect();
        }

        private void RaiseAfterSelect()
        {
            TreeNode newNode = SelectedNode;
            if (newNode == m_LastSelectedNode)
                return;
            TreeNode oldNode = m_LastSelectedNode;
            m_LastSelectedNode = newNode;
            AfterSelect?.Invoke(this, new TreeSelectionEventArgs(oldNode, newNode));
        }

        /// <summary>Expands the node's parents and scrolls the node into view.</summary>
        public void EnsureVisible(TreeNode node)
        {
            if (node == null)
                return;
            for (TreeNode parent = node.Parent; parent != null; parent = parent.Parent)
            {
                parent.IsExpanded = true;
            }
            Dispatcher.UIThread.Post(() => TreeContainerFromItem(node)?.BringIntoView(), DispatcherPriority.Loaded);
        }

        /// <summary>The node at a position relative to this tree, or null.</summary>
        public TreeNode GetNodeAt(Point position)
        {
            return GetNodeOf(this.InputHitTest(position) as Visual);
        }

        /// <summary>The node under the pointer of a drag event, or null.</summary>
        public TreeNode GetNodeAt(DragEventArgs e)
        {
            return GetNodeAt(e.GetPosition(this));
        }

        /// <summary>The node under the pointer, or null.</summary>
        public TreeNode GetNodeAt(PointerEventArgs e)
        {
            return GetNodeAt(e.GetPosition(this));
        }

        private static TreeNode GetNodeOf(Visual visual)
        {
            TreeViewItem item = visual as TreeViewItem ?? visual?.FindAncestorOfType<TreeViewItem>();
            return item?.DataContext as TreeNode;
        }

        private Control CreateItem(TreeNode node, INameScope scope)
        {
            var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Background = Avalonia.Media.Brushes.Transparent };
            var image = new Image { Width = 16, Height = 16, VerticalAlignment = VerticalAlignment.Center };
            image.Bind(Image.SourceProperty, new Binding(nameof(TreeNode.ImageIndex)) { Converter = new FuncValueConverter<int, Bitmap>(GetImage) });
            panel.Children.Add(image);
            var text = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
            text.Bind(TextBlock.TextProperty, new Binding(nameof(TreeNode.Text)));
            text.Bind(Visual.OpacityProperty, new Binding(nameof(TreeNode.IsDisabled)) { Converter = new FuncValueConverter<bool, double>(disabled => disabled ? 0.5 : 1.0) });
            panel.Children.Add(text);
            var editBox = new TextBox { IsVisible = false, MinWidth = 120, Padding = new Thickness(2, 0), VerticalAlignment = VerticalAlignment.Center, Tag = EditBoxTag };
            panel.Children.Add(editBox);
            // the border shows where a drop goes (DropTargetNode)
            var border = new Border { Child = panel, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(2), Tag = DropHighlightTag };
            border.Bind(Control.ContextMenuProperty, new Binding(nameof(TreeNode.ContextMenu)));
            if (node == m_DropTargetNode)
                SetDropHighlight(border, true);
            return border;
        }

        private static readonly Object EditBoxTag = new Object();
        private static readonly Object DropHighlightTag = new Object();

        private TreeNode m_DropTargetNode;

        /// <summary>
        /// The node that is highlighted because dropping now would add to it; null for none.
        /// Set it in the DragOver handler and reset it in DragLeave and Drop.
        /// </summary>
        public TreeNode DropTargetNode
        {
            get { return m_DropTargetNode; }
            set
            {
                if (m_DropTargetNode == value)
                    return;
                SetDropHighlight(m_DropTargetNode, false);
                m_DropTargetNode = value;
                SetDropHighlight(m_DropTargetNode, true);
            }
        }

        private void SetDropHighlight(TreeNode node, bool on)
        {
            Control container = node != null ? TreeContainerFromItem(node) : null;
            Border border = container?.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Tag == DropHighlightTag && b.DataContext == node);
            if (border != null)
                SetDropHighlight(border, on);
        }

        private void SetDropHighlight(Border border, bool on)
        {
            Avalonia.Media.Color accent = Avalonia.Media.Colors.SteelBlue;
            if (this.TryFindResource("SemiColorPrimary", ActualThemeVariant, out object resource))
            {
                if (resource is Avalonia.Media.Color color)
                    accent = color;
                else if (resource is Avalonia.Media.ISolidColorBrush brush)
                    accent = brush.Color;
            }
            border.BorderBrush = on ? new Avalonia.Media.SolidColorBrush(accent) : null;
            border.Background = on ? new Avalonia.Media.SolidColorBrush(accent, 0.25) : null;
        }

        private Bitmap GetImage(int index)
        {
            return Images != null && index >= 0 && index < Images.Count ? Images[index] : null;
        }

        #region Label editing

        /// <summary>Starts renaming the node in place (if <see cref="LabelEdit"/> is set).</summary>
        public void BeginEdit(TreeNode node)
        {
            if (!LabelEdit || node == null)
                return;
            SelectedNode = node;
            // the node's container may not exist yet if the node was just added
            Dispatcher.UIThread.Post(() => DoBeginEdit(node, 3), DispatcherPriority.Loaded);
        }

        private void DoBeginEdit(TreeNode node, int retries)
        {
            Control container = TreeContainerFromItem(node);
            TextBox editBox = container?.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(box => box.Tag == EditBoxTag && box.DataContext == node);
            if (editBox == null)
            {
                if (retries > 0)
                    Dispatcher.UIThread.Post(() => DoBeginEdit(node, retries - 1), DispatcherPriority.Background);
                return;
            }
            TextBlock textBlock = ((Panel)editBox.Parent).Children.OfType<TextBlock>().First();
            textBlock.IsVisible = false;
            editBox.Text = node.Text;
            editBox.IsVisible = true;
            bool finished = false;
            void Finish(bool commit)
            {
                if (finished)
                    return;
                finished = true;
                editBox.KeyDown -= OnKeyDown;
                editBox.LostFocus -= OnLostFocus;
                editBox.IsVisible = false;
                textBlock.IsVisible = true;
                var args = new NodeLabelEditEventArgs(node, commit ? editBox.Text : null);
                AfterLabelEdit?.Invoke(this, args);
                if (commit && !args.CancelEdit && args.Label != null)
                {
                    node.Text = args.Label;
                }
                Focus();
            }
            void OnKeyDown(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    Finish(true);
                }
                else if (e.Key == Key.Escape)
                {
                    e.Handled = true;
                    Finish(false);
                }
            }
            void OnLostFocus(object sender, RoutedEventArgs e)
            {
                Finish(true);
            }
            editBox.KeyDown += OnKeyDown;
            editBox.LostFocus += OnLostFocus;
            editBox.Focus();
            editBox.SelectAll();
        }

        #endregion

        #region Pointer handling (drag start, keeping a multiple selection when dragging it)

        private PointerPressedEventArgs m_PressedArgs;
        private Point m_PressedPoint;
        private TreeNode m_DeferredSelection;

        private void OnPreviewPointerPressed(object sender, PointerPressedEventArgs e)
        {
            m_PressedArgs = null;
            m_DeferredSelection = null;
            var point = e.GetCurrentPoint(this);
            if (!point.Properties.IsLeftButtonPressed || e.ClickCount > 1)
                return;
            if (e.Source is Visual source && (source is TextBox || source.FindAncestorOfType<TextBox>() != null))
                return;
            TreeNode node = GetNodeAt(e);
            if (node == null)
                return;
            m_PressedArgs = e;
            m_PressedPoint = point.Position;
            if (e.KeyModifiers == KeyModifiers.None && SelectedItems.Count > 1 && SelectedItems.Contains(node))
            {
                // keep the selection, so that all selected nodes can be dragged; select the node on release
                m_DeferredSelection = node;
                e.Handled = true;
                Focus();
            }
        }

        private void OnPreviewPointerMoved(object sender, PointerEventArgs e)
        {
            if (m_PressedArgs == null)
                return;
            var point = e.GetCurrentPoint(this);
            if (!point.Properties.IsLeftButtonPressed)
            {
                m_PressedArgs = null;
                return;
            }
            if (Math.Abs(point.Position.X - m_PressedPoint.X) < 4 && Math.Abs(point.Position.Y - m_PressedPoint.Y) < 4)
                return;
            PointerPressedEventArgs pressedArgs = m_PressedArgs;
            m_PressedArgs = null;
            m_DeferredSelection = null;
            if (SelectedItems.Count > 0)
            {
                ItemDrag?.Invoke(this, new TreeItemDragEventArgs(pressedArgs));
            }
        }

        private void OnPreviewPointerReleased(object sender, PointerReleasedEventArgs e)
        {
            m_PressedArgs = null;
            if (m_DeferredSelection != null)
            {
                TreeNode node = m_DeferredSelection;
                m_DeferredSelection = null;
                SelectedNode = node;
            }
        }

        #endregion
    }
}
