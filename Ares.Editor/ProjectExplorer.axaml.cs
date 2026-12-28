/*
 Copyright (c) 2015 [Joerg Ruedenauer]
 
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
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Ares.CommonGUI;
using Ares.Editor.Actions;
using Ares.Data;

namespace Ares.Editor
{
    partial class ProjectExplorer : DockContent
    {
        private static readonly List<IImage> sImageList = ImageResources.CreateProjectTreeIcons();

        public ProjectExplorer()
        {
            InitializeComponent();
            Text = UIStrings.ProjectExplorer_Title;
            HideOnClose = true;
            ShowHint = DockState.DockLeft;
            projectTree.Images = sImageList;
            WireEvents();
            RecreateTree();
            ElementChanges.Instance.AddListener(-1, ElementChanged);
        }

        private void WireEvents()
        {
            projectTree.AfterLabelEdit += projectTree_AfterLabelEdit;
            projectTree.AfterSelect += projectTree_AfterSelect;
            projectTree.ItemDrag += projectTree_ItemDrag;
            projectTree.DoubleTapped += projectTree_DoubleClick;
            projectTree.KeyDown += projectTree_KeyDown;
            projectTree.AddHandler(DragDrop.DragEnterEvent, Ares.CommonGUI.Ui.Guarded<DragEventArgs>(projectTree_DragEnter));
            projectTree.AddHandler(DragDrop.DragOverEvent, Ares.CommonGUI.Ui.Guarded<DragEventArgs>(projectTree_DragOver));
            projectTree.AddHandler(DragDrop.DropEvent, Ares.CommonGUI.Ui.Guarded<DragEventArgs>(projectTree_DragDrop));
            projectTree.AddHandler(DragDrop.DragLeaveEvent, (object sender, DragEventArgs e) => projectTree.DropTargetNode = null);
            projectTree.AddHandler(PointerPressedEvent, projectTree_MouseDown, RoutingStrategies.Tunnel, true);
            playButton.Click += playButton_Click;
            stopButton.Click += stopButton_Click;
            setKeyButton.Click += setKeyButton_Click;
            moveDownButton.Click += moveDownButton_Click;
            moveUpButton.Click += moveUpButton_Click;
            projectContextMenu.Opening += projectContextMenu_Opening;
            renameToolStripMenuItem.Click += renameToolStripMenuItem_Click;
            sortModesByNameAscMenuItem.Click += sortModesByNameAsc_Clicked;
            sortModesByNameDescMenuItem.Click += sortModesByNameDescMenuItem_Click;
            sortModesByKeyAscMenuItem.Click += sortModesByKeyAscMenuItem_Click;
            sortModesByKeyDescMenuItem.Click += sortModesByKeyDescMenuItem_Click;
            toolStripMenuItem1.Click += toolStripMenuItem1_Click;
            importToolStripMenuItem1.Click += importToolStripMenuItem1_Click;
            pasteToolStripMenuItem.Click += pasteToolStripMenuItem_Click;
            modeContextMenu.Opening += modeContextMenu_Opening;
            renameToolStripMenuItem1.Click += renameToolStripMenuItem1_Click;
            toolStripMenuItem2.Click += toolStripMenuItem2_Click;
            sortElementsByNameAscMenuItem.Click += sortElementsByNameAscMenuItem_Click;
            sortElementsByNameDescMenuItem.Click += sortElementsByNameDescMenuItem_Click;
            sortElementsByKeyAscMenuItem.Click += sortElementsByKeyAscMenuItem_Click;
            sortElementsByKeyDescMenuItem.Click += sortElementsByKeyDescMenuItem_Click;
            toolStripMenuItem4.Click += toolStripMenuItem4_Click_1;
            toolStripMenuItem5.Click += toolStripMenuItem5_Click_1;
            toolStripMenuItem3.Click += toolStripMenuItem3_Click_1;
            toolStripMenuItem15.Click += toolStripMenuItem15_Click;
            deleteToolStripMenuItem.Click += deleteToolStripMenuItem_Click;
            addScenarioToolStripMenuItem.Click += addScenarioToolStripMenuItem_Click;
            addMusicByTagsToolStripMenuItem.Click += addMusicByTagsToolStripMenuItem_Click;
            addRandomPlaylistToolStripMenuItem.Click += addRandomPlaylistToolStripMenuItem_Click;
            addSequentialPlaylistToolStripMenuItem.Click += addSequentialPlaylistToolStripMenuItem_Click;
            addBackgroundSoundsToolStripMenuItem.Click += addBackgroundSoundsToolStripMenuItem_Click;
            webRadioMenuItem.Click += webRadioMenuItem_Click;
            toolStripMenuItem14.Click += toolStripMenuItem14_Click;
            addParallelElementToolStripMenuItem.Click += addParallelElementToolStripMenuItem_Click;
            addSequentialElementToolStripMenuItem.Click += addSequentialElementToolStripMenuItem_Click;
            addChoiceListToolStripMenuItem.Click += addChoiceListToolStripMenuItem_Click;
            importToolStripMenuItem.Click += importToolStripMenuItem_Click;
            exportToolStripMenuItem.Click += exportToolStripMenuItem_Click;
            containerContextMenu.Opening += containerContextMenu_Opening;
            editToolStripMenuItem.Click += editToolStripMenuItem_Click;
            renameToolStripMenuItem2.Click += renameToolStripMenuItem2_Click;
            selectContainerKeyMenuItem.Click += toolStripMenuItem3_Click;
            modeElementStartingToolStripMenuItem.Click += selectKeyToolStripMenuItem_Click;
            toolStripMenuItem6.Click += toolStripMenuItem6_Click;
            toolStripMenuItem7.Click += toolStripMenuItem7_Click;
            toolStripMenuItem8.Click += toolStripMenuItem8_Click;
            toolStripMenuItem16.Click += toolStripMenuItem16_Click;
            deleteToolStripMenuItem1.Click += deleteToolStripMenuItem1_Click;
            musicByTagsToolStripItem.Click += addMusicByTagsToolStripItem_Click;
            addRandomPlaylistToolStripMenuItem1.Click += addRandomPlaylistToolStripMenuItem1_Click;
            addSequentialPlaylistToolStripMenuItem1.Click += addSequentialPlaylistToolStripMenuItem1_Click;
            addBackgroundSoundsToolStripMenuItem1.Click += addBackgroundSoundsToolStripMenuItem1_Click;
            webRadioItem2.Click += webRadioItem2_Click;
            addParallelElementToolStripMenuItem1.Click += addParallelElementToolStripMenuItem1_Click;
            addSequentialElementToolStripMenuItem1.Click += addSequentialElementToolStripMenuItem1_Click;
            addChoiceListToolStripMenuItem1.Click += addChoiceListToolStripMenuItem1_Click;
            importToolStripMenuItem2.Click += importToolStripMenuItem2_Click;
            exportToolStripMenuItem1.Click += exportToolStripMenuItem1_Click;
            elementContextMenu.Opening += elementContextMenu_Opening;
            editToolStripMenuItem1.Click += editToolStripMenuItem1_Click;
            renameToolStripMenuItem3.Click += renameToolStripMenuItem3_Click;
            selectElementKeyMenuItem.Click += toolStripMenuItem4_Click;
            modeElementStartingToolStripMenuItem1.Click += selectKeyToolStripMenuItem1_Click;
            toolStripMenuItem9.Click += toolStripMenuItem9_Click;
            toolStripMenuItem10.Click += toolStripMenuItem10_Click;
            deleteToolStripMenuItem2.Click += deleteToolStripMenuItem2_Click;
            exportToolStripMenuItem2.Click += exportToolStripMenuItem2_Click;
            tagsToolStripMenuItem.Click += tagsToolStripMenuItem_Click;
            bgSoundsContextMenu.Opening += bgSoundsContextMenu_Opening;
            renameToolStripMenuItem4.Click += renameToolStripMenuItem4_Click;
            selectBGSoundsKeyMenuItem.Click += toolStripMenuItem5_Click;
            modeElementStartingToolStripMenuItem2.Click += selectKeyToolStripMenuItem2_Click;
            addSoundChoiceToolStripMenuItem.Click += addSoundChoiceToolStripMenuItem_Click;
            toolStripMenuItem11.Click += toolStripMenuItem11_Click_1;
            toolStripMenuItem12.Click += toolStripMenuItem12_Click;
            toolStripMenuItem13.Click += toolStripMenuItem13_Click;
            deleteToolStripMenuItem3.Click += deleteToolStripMenuItem3_Click;
            importToolStripMenuItem4.Click += importToolStripMenuItem4_Click;
            exportToolStripMenuItem3.Click += exportToolStripMenuItem3_Click;
        }

        protected override void OnClosed()
        {
            RemoveChangeListener(SelectedNode);
            ElementChanges.Instance.RemoveListener(-1, ElementChanged);
            base.OnClosed();
        }

        private int m_Id;

        private static int s_NextId = 1;

        private System.Action m_AfterEditAction;
        private bool listenForContainerChanges = true;

        public override String PersistString
        {
            get { return "ProjectExplorer"; }
        }

        public void SetProject(IProject project)
        {
            m_Project = project;
            RecreateTree();
        }

        /// <summary>
        /// Menu items for the main window's Edit menu: copies of the selected node's context menu items
        /// (a menu item can be in only one menu), which trigger the context menu's items.
        /// </summary>
        public IList<Control> CreateEditMenuItems()
        {
            ContextMenu menu = SelectedNode != null ? SelectedNode.ContextMenu as ContextMenu : null;
            List<Control> result = new List<Control>();
            if (menu == null)
                return result;
            UpdateContextMenuDueToPlaying(menu);
            UpdateContextMenuDueToSelection(menu);
            UpdateVisiblityDueToModeElement(menu);
            UpdatePasteItems(menu);
            foreach (Object item in menu.Items)
            {
                Control copy = CopyMenuItem(item);
                if (copy != null)
                    result.Add(copy);
            }
            return result;
        }

        private static Control CopyMenuItem(Object item)
        {
            if (item is Separator)
            {
                return new Separator();
            }
            MenuItem original = item as MenuItem;
            if (original == null)
                return null;
            MenuItem copy = new MenuItem
            {
                Header = original.Header,
                InputGesture = original.InputGesture,
                IsEnabled = original.IsEnabled,
                IsVisible = original.IsVisible,
            };
            if (original.ItemCount > 0)
            {
                foreach (Object subItem in original.Items)
                {
                    Control subCopy = CopyMenuItem(subItem);
                    if (subCopy != null)
                        copy.Items.Add(subCopy);
                }
            }
            else
            {
                copy.Click += (sender, e) => original.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            }
            // the original's state may change asynchronously (paste items)
            original.PropertyChanged += (sender, e) =>
            {
                if (e.Property == IsEnabledProperty)
                    copy.IsEnabled = original.IsEnabled;
            };
            return copy;
        }

        public void MoveToElement(Object element)
        {
            TreeNode result = DoMoveToElement(projectTree.Nodes[0], element);
            if (result == null)
            {
                result = DoMoveToContainerElement(projectTree.Nodes[0], element);
            }
            if (result != null)
            {
                SelectedNode = result;
                projectTree.EnsureVisible(result);
            }
        }

        private TreeNode DoMoveToContainerElement(TreeNode node, Object element)
        {
            Object tag = node.Tag;
            if (tag is IModeElement)
            {
                tag = ((IModeElement)tag).StartElement;
            }
            if (tag is IGeneralElementContainer)
            {
                foreach (IContainerElement containerElement in ((tag as IGeneralElementContainer).GetGeneralElements()))
                {
                    if (containerElement == element || containerElement.InnerElement == element)
                    {
                        return node;
                    }
                }
            }
            foreach (TreeNode subNode in node.Nodes)
            {
                TreeNode result = DoMoveToContainerElement(subNode, element);
                if (result != null)
                {
                    node.Expand();
                    return result;
                }
            }
            return null;
        }

        private TreeNode DoMoveToElement(TreeNode node, Object element)
        {
            if (node.Tag == element)
            {
                return node;
            }
            else if (node.Tag is IModeElement && ((node.Tag as IModeElement).StartElement == element))
            {
                return node;
            }
            else
            {
                foreach (TreeNode subNode in node.Nodes)
                {
                    TreeNode result = DoMoveToElement(subNode, element);
                    if (result != null)
                    {
                        node.Expand();
                        return result;
                    }
                }
            }
            return null;
        }

        private void RecreateTree()
        {
            m_AfterEditAction = null;
            m_ExportItems = null;
            m_Id = ++s_NextId;
            projectTree.Nodes.Clear();
            if (m_Project != null)
            {
                TreeNode projectNode = new TreeNode(m_Project.Title);
                projectNode.Tag = m_Project;
                projectNode.SelectedImageIndex = projectNode.ImageIndex = 4;
                AddModeNodes(projectNode, m_Project);
                projectNode.ContextMenu = projectContextMenu;
                projectTree.Nodes.Add(projectNode);
                projectNode.Expand();
            }
            else
            {
                projectTree.Nodes.Add(new TreeNode(StringResources.NoOpenedProject));
            }
        }

        private void AddModeNodes(TreeNode projectNode, IProject project)
        {
            foreach (IMode mode in project.GetModes())
            {
                TreeNode modeNode = new TreeNode(mode.GetNodeTitle());
                modeNode.SelectedImageIndex = modeNode.ImageIndex = 8;
                projectNode.Nodes.Add(modeNode);
                modeNode.Tag = mode;
                modeNode.ContextMenu = modeContextMenu;
                foreach (IModeElement element in mode.GetElements())
                {
                    AddModeElement(modeNode, element);
                }
                modeNode.Expand();
            }
        }

        private void AddModeElement(TreeNode modeNode, IModeElement modeElement)
        {
            TreeNode node = CreateModeElementNode(modeElement);
            modeNode.Nodes.Add(node);
            IElement startElement = modeElement.StartElement;
            AddSubElements(node, startElement);
            node.Collapse();
        }

        private void AddSubElements(TreeNode node, IElement element)
        {
            if (element is IMacro)
            {
                return;
            }
            else if (element is IGeneralElementContainer)
            {
                AddSubElements(node, (element as IGeneralElementContainer).GetGeneralElements());
            }
            else if (element is IBackgroundSounds)
            {
                AddSubElements(node, (element as IBackgroundSounds).GetElements());
            }
            // do not follow references (too confusing)
        }

        private void AddSubElements(TreeNode parent, IList<IContainerElement> subElements)
        {
            foreach (IContainerElement subElement in subElements)
            {
                IElement innerElement = subElement.InnerElement;
                if (innerElement is IFileElement)
                {
                    continue;
                }
                TreeNode node = CreateElementNode(innerElement);
                parent.Nodes.Add(node);
                if (innerElement is IGeneralElementContainer)
                {
                    AddSubElements(node, (innerElement as IGeneralElementContainer).GetGeneralElements());
                }
                node.Collapse();
            }
        }

        private void AddSubElements(TreeNode parent, IList<IBackgroundSoundChoice> subElements)
        {
            foreach (IBackgroundSoundChoice subElement in subElements)
            {
                TreeNode node = CreateElementNode(subElement);
                parent.Nodes.Add(node);
            }
        }

        private TreeNode CreateModeElementNode(IModeElement modeElement)
        {
            TreeNode node = CreateElementNode(modeElement.StartElement);
            node.Text = modeElement.GetNodeTitle();
            node.Tag = modeElement;
            return node;
        }

        private ContextMenu GetNodeContextMenu(IElement element)
        {
            if (element is IBackgroundSounds)
            {
                return bgSoundsContextMenu;
            }
            else if (element is IBackgroundSoundChoice)
            {
                return elementContextMenu;
            }
            else if (element is IRandomBackgroundMusicList)
            {
                return elementContextMenu;
            }
            else if (element is ISequentialBackgroundMusicList)
            {
                return elementContextMenu;
            }
            else if (element is IMacro)
            {
                return elementContextMenu;
            }
            else if (element is IGeneralElementContainer)
            {
                return containerContextMenu;
            }
            else if (element is IReferenceElement)
            {
                return elementContextMenu;
            }
            else if (element is IMusicByTags)
            {
                return elementContextMenu;
            }
            else if (element is IWebRadioElement)
            {
                return elementContextMenu;
            }
            else
                return null;
        }

        private int GetNodeImageIndex(IElement element)
        {
            if (element is IBackgroundSounds)
            {
                return 3;
            }
            else if (element is IBackgroundSoundChoice)
            {
                return 2;
            }
            else if (element is IRandomBackgroundMusicList)
            {
                return 0;
            }
            else if (element is ISequentialBackgroundMusicList)
            {
                return 1;
            }
            else if (element is IMacro)
            {
                return 9;
            }
            else if (element is IGeneralElementContainer)
            {
                if (element is IElementContainer<IChoiceElement>)
                {
                    return 5;
                }
                else if (element is IElementContainer<ISequentialElement>)
                {
                    return 6;
                }
                else
                {
                    return 7;
                }
            }
            else if (element is IMusicByTags)
            {
                return 11;
            }
            else if (element is IWebRadioElement)
            {
                return 12;
            }
            else if (element is IReferenceElement)
            {
                IElement referencedElement = Data.DataModule.ElementRepository.GetElement((element as IReferenceElement).ReferencedId);
                if (referencedElement != null)
                    return GetNodeImageIndex(referencedElement) + 13;
                else
                    return 10;
            }
            else
                return 0;
        }

        private TreeNode CreateElementNode(IElement element)
        {
            TreeNode node = new TreeNode(element.Title);
            node.Tag = element;
            node.ContextMenu = GetNodeContextMenu(element);
            node.ImageIndex = node.SelectedImageIndex = GetNodeImageIndex(element);
            return node;
        }

        private static IElement GetElement(TreeNode node)
        {
            if (node.Tag is IModeElement)
            {
                return (node.Tag as IModeElement).StartElement;
            }
            else
            {
                return node.Tag as IElement;
            }
        }

        private IProject m_Project;

        private TreeNode SelectedNode
        {
            get
            {
                return projectTree.SelectedNode;
            }

            set
            {
                projectTree.SelectedNode = value;
                UpdateSetKeyButton();
            }
        }




        private void UpdateSetKeyButton()
        {
            setKeyButton.IsEnabled = (SelectedNode != null) && ((SelectedNode.Tag is IMode) || (SelectedNode.Tag is IModeElement));
        }

        private void projectTree_MouseDown(object sender, PointerPressedEventArgs e)
        {
            Ui.Post(UpdateSetKeyButton);
        }

        private void renameToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            RenameProject();
        }

        public void InitNewProject()
        {
            SelectedNode = projectTree.Nodes[0];
            AddMode(false);
            TreeNode modeNode = SelectedNode;
            m_AfterEditAction = () =>
                {
                    m_AfterEditAction = null;
                    SelectedNode = modeNode;
                    RenameMode();
                };
            SelectedNode = projectTree.Nodes[0];
            RenameProject();
        }

        public void RenameProject()
        {
            TreeNode projectNode = projectTree.Nodes[0];
            projectTree.SelectedNode = projectNode;
            projectTree.LabelEdit = true;
            projectTree.BeginEdit(projectNode);
        }

        private void projectTree_AfterLabelEdit(object sender, NodeLabelEditEventArgs e)
        {
            String text = e.Label;
            if (e.Node == null)
                return;
            if (e.Node.Tag == m_Project)
            {
                if (!String.IsNullOrWhiteSpace(e.Label))
                {
                    Actions.Actions.Instance.AddNew(new RenameProjectAction(e.Node, text), m_Project);
                }
                else
                {
                    e.CancelEdit = true;
                }
            }
            else if (e.Node.Tag is IMode)
            {
                if (String.IsNullOrWhiteSpace(e.Label))
                {
                    e.Node.Text = (e.Node.Tag as IMode).GetNodeTitle();
                    e.CancelEdit = true;
                }
                else
                {
                    IMode mode = e.Node.Tag as IMode;
                    Actions.Actions.Instance.AddNew(new RenameModeAction(e.Node, text), m_Project);
                    e.CancelEdit = true; // the text is already changed by the action
                }
                // TODO: check for empty or equal titles, output warning
            }
            else if (e.Node.Tag is IModeElement)
            {
                if (String.IsNullOrWhiteSpace(e.Label))
                {
                    e.Node.Text = (e.Node.Tag as IModeElement).GetNodeTitle();
                    e.CancelEdit = true;
                }
                else
                {
                    IModeElement modeElement = e.Node.Tag as IModeElement;
                    Actions.Actions.Instance.AddNew(new RenameModeElementAction(e.Node, text), m_Project);
                    e.CancelEdit = true; // the text is already changed by the action
                }
            }
            else
            {
                if (!String.IsNullOrWhiteSpace(e.Label))
                {
                    IElement element = e.Node.Tag as IElement;
                    Actions.Actions.Instance.AddNew(new RenameElementAction(e.Node, text), m_Project);
                }
                else
                {
                    e.CancelEdit = true;
                }
            }
            projectTree.LabelEdit = false;
            if (m_AfterEditAction != null)
                m_AfterEditAction();
        }

        private void toolStripMenuItem1_Click(object sender, RoutedEventArgs e)
        {
            AddMode(true);
        }

        private void AddMode(bool immediateRename)
        {
            TreeNode modeNode;
            Actions.Actions.Instance.AddNew(new AddModeAction(m_Project, SelectedNode, out modeNode), m_Project);
            modeNode.ContextMenu = modeContextMenu;
            modeNode.ImageIndex = modeNode.SelectedImageIndex = 8;
            SelectedNode = modeNode;
            projectTree.SelectedNode = modeNode;
            if (immediateRename)
            {
                RenameMode();
            }
        }

        private void RenameMode()
        {
            if (!(SelectedNode.Tag is IMode))
                return;
            projectTree.SelectedNode = SelectedNode;
            projectTree.LabelEdit = true;
            SelectedNode.Text = (SelectedNode.Tag as IMode).Title;
            projectTree.BeginEdit(SelectedNode);
        }

        private void AddMusicByTags()
        {
            String name = StringResources.NewPlaylist;
            IMusicByTags element = DataModule.ElementFactory.CreateMusicByTags(name);
            if (SelectedNode.Tag is IMode)
            {
                AddModeElement(element, name);
            }
            else
            {
                AddContainerElement(element);
            }
            m_AfterEditAction = () =>
            {
                m_AfterEditAction = null;
                EditElement(SelectedNode.Tag as IElement);
            };
            RenameElement();            
        }

        private void AddWebRadio()
        {
            String name = StringResources.NewWebRadio;
            IWebRadioElement element = DataModule.ElementFactory.CreateWebRadioElement(name);
            if (SelectedNode.Tag is IMode)
            {
                AddModeElement(element, name);
            }
            else
            {
                AddContainerElement(element);
            }
            m_AfterEditAction = () =>
            {
                m_AfterEditAction = null;
                EditElement(SelectedNode.Tag as IElement);
            };
            RenameElement();
        }

        private void AddRandomPlaylist()
        {
            String name = StringResources.NewPlaylist;
            IRandomBackgroundMusicList element = DataModule.ElementFactory.CreateRandomBackgroundMusicList(name);
            if (SelectedNode.Tag is IMode)
            {
                AddModeElement(element, name);
            }
            else
            {
                AddContainerElement(element);
            }
            m_AfterEditAction = () =>
            {
                m_AfterEditAction = null;
                EditElement(SelectedNode.Tag as IElement);
            };
            RenameElement();
        }

        private void AddSequentialPlaylist()
        {
            String name = StringResources.NewPlaylist;
            ISequentialBackgroundMusicList element = DataModule.ElementFactory.CreateSequentialBackgroundMusicList(name);
            if (SelectedNode.Tag is IMode)
            {
                AddModeElement(element, name);
            }
            else
            {
                AddContainerElement(element);
            }
            m_AfterEditAction = () =>
            {
                m_AfterEditAction = null;
                EditElement(SelectedNode.Tag as IElement);
            };
            RenameElement();
        }

        private void AddBackgroundSounds()
        {
            String name = StringResources.NewBackgroundSounds;
            IBackgroundSounds element = DataModule.ElementFactory.CreateBackgroundSounds(name);
            if (SelectedNode.Tag is IMode)
            {
                AddModeElement(element, name);
            }
            else
            {
                AddContainerElement(element);
            }
            m_AfterEditAction = () =>
                {
                    m_AfterEditAction = null;
                    AddSoundChoice(true);
                };
            RenameElement();
        }

        private void AddMacro()
        {
            String name = StringResources.NewMacro;
            IMacro element = DataModule.ElementFactory.CreateMacro(name);
            AddModeElement(element, name);
            m_AfterEditAction = () =>
                {
                    m_AfterEditAction = null;
                    EditElement(SelectedNode.Tag as IElement);
                };
            RenameElement();
        }

        private void AddSoundChoice(bool renameImmediately)
        {
            bool oldListen = listenForContainerChanges;
            listenForContainerChanges = false;
            String name = StringResources.NewSoundChoice;
            TreeNode node;
            Actions.Actions.Instance.AddNew(new Actions.AddSoundChoiceAction(SelectedNode, 
                GetElement(SelectedNode) as IBackgroundSounds,
                name, CreateElementNode, out node), m_Project);
            SelectedNode.Expand();
            SelectedNode = node;
            if (renameImmediately)
            {
                m_AfterEditAction = () =>
                {
                    m_AfterEditAction = null;
                    EditElement(SelectedNode.Tag as IElement);
                };
                RenameElement();
            }
            listenForContainerChanges = oldListen;
        }

        private void AddParallelList()
        {
            bool oldListen = listenForContainerChanges;
            listenForContainerChanges = false;
            String name = StringResources.NewParallelList;
            IElementContainer<IParallelElement> element = DataModule.ElementFactory.CreateParallelContainer(name);
            if (SelectedNode.Tag is IMode)
            {
                AddModeElement(element, name);
            }
            else
            {
                AddContainerElement(element);
            }
            m_AfterEditAction = () =>
            {
                m_AfterEditAction = null;
                EditElement(SelectedNode.Tag as IElement);
            };
            RenameElement();
            listenForContainerChanges = oldListen;
        }

        private void AddSequentialList()
        {
            bool oldListen = listenForContainerChanges;
            listenForContainerChanges = false;
            String name = StringResources.NewSequentialList;
            ISequentialContainer element = DataModule.ElementFactory.CreateSequentialContainer(name);
            if (SelectedNode.Tag is IMode)
            {
                AddModeElement(element, name);
            }
            else
            {
                AddContainerElement(element);
            }
            m_AfterEditAction = () =>
            {
                m_AfterEditAction = null;
                EditElement(SelectedNode.Tag as IElement);
            };
            RenameElement();
            listenForContainerChanges = oldListen;
        }

        private void AddRandomList()
        {
            bool oldListen = listenForContainerChanges;
            listenForContainerChanges = false;
            String name = StringResources.NewRandomList;
            IElementContainer<IChoiceElement> element = DataModule.ElementFactory.CreateChoiceContainer(name);
            if (SelectedNode.Tag is IMode)
            {
                AddModeElement(element, name);
            }
            else
            {
                AddContainerElement(element);
            }
            m_AfterEditAction = () =>
            {
                m_AfterEditAction = null;
                EditElement(SelectedNode.Tag as IElement);
            };
            RenameElement();
            listenForContainerChanges = oldListen;
        }

        private void AddScenario()
        {
            bool oldListen = listenForContainerChanges;
            listenForContainerChanges = false;
            String name = StringResources.NewScenario;
            IElementContainer<IParallelElement> element = DataModule.ElementFactory.CreateParallelContainer(name);
            AddModeElement(element, name);
            TreeNode scenarioNode = SelectedNode;
            IModeElement modeElement = scenarioNode.Tag as IModeElement;
            modeElement.Trigger = DataModule.ElementFactory.CreateNoTrigger();
            modeElement.Trigger.StopSounds = true;
            String name2 = StringResources.Music;
            IMusicByTags element2 = DataModule.ElementFactory.CreateMusicByTags(name2);
            AddContainerElement(element2);
            SelectedNode = scenarioNode;
            String name3 = StringResources.Sounds;
            IBackgroundSounds element3 = DataModule.ElementFactory.CreateBackgroundSounds(name3);
            AddContainerElement(element3);
            AddSoundChoice(false);
            TreeNode soundChoiceNode = SelectedNode;
            SelectedNode = scenarioNode;
            m_AfterEditAction = () =>
                {
                    m_AfterEditAction = null;
                    SelectedNode = soundChoiceNode;
                    RenameElement();
                };
            RenameElement();
            listenForContainerChanges = oldListen;
        }

        private void AddModeElement(IElement startElement, String title)
        {
            IModeElement modeElement = DataModule.ElementFactory.CreateModeElement(title, startElement);
            TreeNode node = CreateModeElementNode(modeElement);
            Actions.Actions.Instance.AddNew(new AddModeElementAction(SelectedNode, modeElement, node), m_Project);
            SelectedNode.Expand();
            SelectedNode = node;
        }

        private void AddContainerElement(IElement element)
        {
            bool oldListen = listenForContainerChanges;
            listenForContainerChanges = false;
            TreeNode node;
            Actions.Actions.Instance.AddNew(new AddElementAction(SelectedNode,
                GetElement(SelectedNode) as IGeneralElementContainer, element, CreateElementNode, out node), m_Project);
            SelectedNode.Expand();
            SelectedNode = node;
            listenForContainerChanges = oldListen;
        }

        private void RenameElement()
        {
            projectTree.SelectedNode = SelectedNode;
            projectTree.LabelEdit = true;
            SelectedNode.Text = (SelectedNode.Tag as IElement).Title;
            projectTree.BeginEdit(SelectedNode);
        }

        private void addScenarioToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            AddScenario();
        }

        private void renameToolStripMenuItem1_Click(object sender, RoutedEventArgs e)
        {
            RenameMode();
        }

        private void deleteToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            DeleteElements();
        }

        private void WithSelectedRoots(Action<TreeNode> action)
        {
            Dictionary<TreeNode, object> rootElements = new Dictionary<TreeNode, object>();
            // first add all selected to a set for quick search
            Dictionary<TreeNode, object> selectedElements = new Dictionary<TreeNode, object>();
            foreach (TreeNode node in projectTree.SelectedNodes)
                selectedElements.Add(node, null);
            foreach (TreeNode node in projectTree.SelectedNodes)
            {
                // walk to the roots; find the topmost root which is selected
                TreeNode root = node;
                TreeNode selRoot = node;
                while (root != null && root.Parent != null && root.Parent.Parent != null) // do not include the topmost root node
                {
                    if (selectedElements.ContainsKey(root.Parent))
                        selRoot = root.Parent;
                    root = root.Parent;
                }
                // if it wasn't already added from another element, add it
                if (!rootElements.ContainsKey(selRoot) && root.Parent != null)
                    rootElements.Add(selRoot, null);
            }
            // now take the action on all selected roots
            foreach (TreeNode rootElement in rootElements.Keys)
            {
                action(rootElement);
            }
        }

        private void DeleteElements()
        {
            Ares.ModelInfo.ModelChecks.Instance.CancelChecks();
            // find for each node the topmost root which is also selected
            // only those nodes will be deleted
            WithSelectedRoots((TreeNode rootElement) =>
            {
                if (rootElement.Tag is IMode)
                    DeleteMode(rootElement);
                else
                    DeleteElement(rootElement);
            });
            m_ExportItems = null;
        }

        private void DeleteMode(TreeNode node)
        {
            if (node != null)
            {
                Actions.Actions.Instance.AddNew(new DeleteModeAction(node), m_Project);
            }
        }

        private void toolStripMenuItem2_Click(object sender, RoutedEventArgs e)
        {
            SelectModeKey();
        }

        private async void SelectModeKey()
        {
            var (result, keyCode) = await Dialogs.KeyDialog.Show(this);
            if (result != DialogResult.Cancel)
            {
                if (keyCode == (int)Ares.Data.Keys.Delete)
                    keyCode = 0;
                Actions.Actions.Instance.AddNew(new Actions.SetModeKeyAction(SelectedNode, keyCode), m_Project);
            }
        }

        private async void SelectModeElementKey()
        {
            var (result, keyCode) = await Dialogs.KeyDialog.Show(this);
            if (result != DialogResult.Cancel)
            {
                IModeElement modeElement = SelectedNode.Tag as IModeElement;
                ITrigger trigger = Actions.ModeElementTriggers.CreateForKey(modeElement, keyCode);
                Actions.Actions.Instance.AddNew(new Actions.SetModeElementTriggerAction(modeElement, trigger), m_Project);
            }
        }

        private void ElementChanged(int elementId, ElementChanges.ChangeType changeType)
        {
            if (changeType == ElementChanges.ChangeType.TriggerChanged)
            {
                foreach (TreeNode node in projectTree.Nodes[0].Nodes)
                {
                    if (node.Tag is IMode)
                    {
                        foreach (TreeNode node2 in node.Nodes)
                        {
                            IModeElement modeElement = node2.Tag as IModeElement;
                            if (modeElement != null && modeElement.Id == elementId)
                            {
                                node2.Text = modeElement.GetNodeTitle();
                                return;
                            }
                        }
                    }
                }
            }
            else if (changeType == ElementChanges.ChangeType.Changed && listenForContainerChanges)
            {
                TreeNode node = FindNodeForElement(elementId, projectTree.Nodes[0]);
                if (node != null && GetElement(node) is IGeneralElementContainer && !(GetElement(node) is IMacro))
                {
                    node.Nodes.Clear();
                    AddSubElements(node, (GetElement(node) as IGeneralElementContainer).GetGeneralElements());
                }
                else if (node != null && GetElement(node) is IBackgroundSounds)
                {
                    node.Nodes.Clear();
                    AddSubElements(node, (GetElement(node) as IBackgroundSounds).GetElements());
                }
            }
            else if (changeType == ElementChanges.ChangeType.Renamed)
            {
                TreeNode node = FindNodeForElement(elementId, projectTree.Nodes[0]);
                if (node != null)
                {
                    node.Text = node.Tag is IModeElement ? (node.Tag as IModeElement).GetNodeTitle() : (node.Tag as IElement).Title;
                }
            }
        }

        private TreeNode FindNodeForElement(int elementId, TreeNode node)
        {
            if (node.Tag is IElement && (node.Tag as IElement).Id == elementId)
                return node;
            if (GetElement(node) != null && GetElement(node).Id == elementId)
                return node;
            foreach (TreeNode subNode in node.Nodes)
            {
                TreeNode foundNode = FindNodeForElement(elementId, subNode);
                if (foundNode != null)
                {
                    return foundNode;
                }
            }
            return null;
        }

        private void EditModeElementTrigger()
        {
            IModeElement element = SelectedNode.Tag as IModeElement;
            ElementEditors.Editors.ShowTriggerEditor(element, m_Project, DockPanel);
        }

        private void containerContextMenu_Opening(object sender, CancelEventArgs e)
        {
            UpdatePasteItems(sender as ContextMenu);
            UpdateContextMenuDueToPlaying(sender as ContextMenu);
            UpdateVisiblityDueToModeElement(sender as ContextMenu);
        }

        private void elementContextMenu_Opening(object sender, CancelEventArgs e)
        {
            UpdateContextMenuDueToPlaying(sender as ContextMenu);
            UpdateContextMenuDueToSelection(sender as ContextMenu);
            UpdateVisiblityDueToModeElement(sender as ContextMenu);
        }

        private void addRandomPlaylistToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            AddRandomPlaylist();
        }

        private void deleteToolStripMenuItem1_Click(object sender, RoutedEventArgs e)
        {
            DeleteElements();
        }

        private void DeleteElement(TreeNode node)
        {
            bool oldListen = listenForContainerChanges;
            listenForContainerChanges = false;
            if (node.Parent.Tag is IMode)
            {
                Actions.Actions.Instance.AddNew(new DeleteModeElementAction(node), m_Project);
            }
            else if (node.Parent.Tag is IBackgroundSounds)
            {
                Actions.Actions.Instance.AddNew(new DeleteBackgroundSoundChoiceAction(node), m_Project);
            }
            else
            {
                Actions.Actions.Instance.AddNew(new DeleteElementAction(node), m_Project);
            }
            listenForContainerChanges = oldListen;
        }

        private void EditElement(IElement element)
        {
            if (element is IModeElement)
            {
                IElement inner = (element as IModeElement).StartElement;
                IModeElement modeElement = (inner is IWebRadioElement) ? element as IModeElement : null;
                ElementEditors.Editors.ShowEditor(inner, modeElement, m_Project, DockPanel);
            }
            else
            {
                ElementEditors.Editors.ShowEditor(element, (IModeElement)null, m_Project, DockPanel);
            }
        }

        private void deleteToolStripMenuItem2_Click(object sender, RoutedEventArgs e)
        {
            DeleteElements();
        }

        private void renameToolStripMenuItem3_Click(object sender, RoutedEventArgs e)
        {
            RenameElement();
        }

        private void renameToolStripMenuItem2_Click(object sender, RoutedEventArgs e)
        {
            RenameElement();
        }

        private void selectKeyToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            EditModeElementTrigger();
        }

        private void selectKeyToolStripMenuItem1_Click(object sender, RoutedEventArgs e)
        {
            EditModeElementTrigger();
        }

        private void addSequentialPlaylistToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            AddSequentialPlaylist();
        }

        private void addBackgroundSoundsToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            AddBackgroundSounds();
        }


        private void addParallelElementToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            AddParallelList();
        }

        private void addSequentialElementToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            AddSequentialList();
        }

        private void addChoiceListToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            AddRandomList();
        }

        private void addChoiceListToolStripMenuItem1_Click(object sender, RoutedEventArgs e)
        {
            AddRandomList();
        }

        private void addSequentialElementToolStripMenuItem1_Click(object sender, RoutedEventArgs e)
        {
            AddSequentialList();
        }

        private void addParallelElementToolStripMenuItem1_Click(object sender, RoutedEventArgs e)
        {
            AddParallelList();
        }

        private void addBackgroundSoundsToolStripMenuItem1_Click(object sender, RoutedEventArgs e)
        {
            AddBackgroundSounds();
        }

        private void addSequentialPlaylistToolStripMenuItem1_Click(object sender, RoutedEventArgs e)
        {
            AddSequentialPlaylist();
        }

        private void addRandomPlaylistToolStripMenuItem1_Click(object sender, RoutedEventArgs e)
        {
            AddRandomPlaylist();
        }

        private void projectTree_DoubleClick(object sender, TappedEventArgs e)
        {
            DefaultNodeAction();
        }

        private void DefaultNodeAction()
        {
            if (SelectedNode != null)
            {
                if (SelectedNode.Tag is IMode)
                {
                    SelectModeKey();
                }
                else if (SelectedNode.Tag is IModeElement && GetElement(SelectedNode) is IBackgroundSounds)
                {
                    SelectModeElementKey();
                }
                else if (SelectedNode.Tag is IElement)
                {
                    EditElement(SelectedNode.Tag as IElement);
                }
            }
        }

        private void editToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            EditElement(SelectedNode.Tag as IElement);
        }

        private void editToolStripMenuItem1_Click(object sender, RoutedEventArgs e)
        {
            EditElement(SelectedNode.Tag as IElement);
        }

        private void renameToolStripMenuItem4_Click(object sender, RoutedEventArgs e)
        {
            RenameElement();
        }

        private void deleteToolStripMenuItem3_Click(object sender, RoutedEventArgs e)
        {
            DeleteElements();
        }

        private void addSoundChoiceToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            AddSoundChoice(true);
        }

        private void bgSoundsContextMenu_Opening(object sender, CancelEventArgs e)
        {
            UpdateContextMenuDueToPlaying(sender as ContextMenu);
            UpdateContextMenuDueToSelection(sender as ContextMenu);
            UpdateVisiblityDueToModeElement(sender as ContextMenu);
        }

        private void selectKeyToolStripMenuItem2_Click(object sender, RoutedEventArgs e)
        {
            EditModeElementTrigger();
        }

        private IElement m_PlayedElement;

        private void playButton_Click(object sender, RoutedEventArgs e)
        {
            IElement element = GetElement(SelectedNode);
            if (element != null)
            {
                m_PlayedElement = element;
                Actions.Playing.Instance.PlayElement(element, () =>
                     {
                         m_PlayedElement = null;
                         stopButton.IsEnabled = false;
                         playButton.IsEnabled = PlayingPossible;
                     });
                stopButton.IsEnabled = true;
                playButton.IsEnabled = false;
            }
        }

        private bool PlayingPossible
        {
            get
            {
                if (m_PlayedElement != null)
                    return false;
                if (projectTree.SelectedNodes.Count != 1)
                    return false;
                if (SelectedNode == null)
                    return false;
                IElement element = GetElement(SelectedNode);
                if (element == null)
                    return false;
                if (Actions.Playing.Instance.IsElementOrSubElementPlaying(element))
                    return false;
                if (element is IMacro || ((element is IModeElement) && (element as IModeElement).StartElement is IMacro))
                    return false;
                return true;
            }
        }

        private void stopButton_Click(object sender, RoutedEventArgs e)
        {
            if (m_PlayedElement != null)
            {
                Actions.Playing.Instance.StopElement(m_PlayedElement);
            }
        }

        private void projectTree_AfterSelect(object sender, TreeSelectionEventArgs e)
        {
            RemoveChangeListener(e.OldNode);
            playButton.IsEnabled = PlayingPossible;
            UpdateSetKeyButton();
            AdaptMoveButtons();
            AddChangeListener();
        }

        private void AddChangeListener()
        {
            if (SelectedNode != null)
            {
                IElement element = GetElement(SelectedNode);
                if (element != null)
                {
                    Actions.ElementChanges.Instance.AddListener(element.Id, UpdateAfterElementChange);
                }
            }
        }

        
        private void RemoveChangeListener(TreeNode node)
        {
            if (node != null)
            {
                IElement element = GetElement(node);
                if (element != null)
                {
                    Actions.ElementChanges.Instance.RemoveListener(element.Id, UpdateAfterElementChange);
                }
            }
        }

        private void UpdateAfterElementChange(int id, Actions.ElementChanges.ChangeType changeType)
        {
            if (SelectedNode != null)
            {
                IElement element = GetElement(SelectedNode);
                if (element != null)
                {
                    if (changeType == ElementChanges.ChangeType.Stopped || changeType == ElementChanges.ChangeType.Played)
                    {
                        playButton.IsEnabled = PlayingPossible;
                    }
                }
            }
        }

        private void modeContextMenu_Opening(object sender, CancelEventArgs e)
        {
            UpdateContextMenuDueToPlaying(sender as ContextMenu);
            UpdateContextMenuDueToSelection(sender as ContextMenu);
        }

        private static bool IsNodePlaying(TreeNode node)
        {
            IElement element = GetElement(node);
            if (element != null && Actions.Playing.Instance.IsElementOrSubElementPlaying(element))
            {
                return true;
            }
            else if (node.Tag is IMode)
            {
                foreach (TreeNode subNode in node.Nodes)
                {
                    if (IsNodePlaying(subNode))
                        return true;
                }
            }
            return false;
        }

        private static IEnumerable<MenuItem> MenuItems(ContextMenu contextMenu)
        {
            return contextMenu.Items.OfType<MenuItem>();
        }

        private void UpdateContextMenuDueToPlaying(ContextMenu contextMenu)
        {
            bool disable = (SelectedNode != null && IsNodePlaying(SelectedNode));
            foreach (MenuItem item in MenuItems(contextMenu))
            {
                item.IsEnabled = !disable ||
                    ((item.Tag != null) && item.Tag.ToString().Contains("DuringPlay"));
            }
        }

        private void UpdateContextMenuDueToSelection(ContextMenu contextMenu)
        {
            bool disable = projectTree.SelectedNodes.Count > 1;
            bool disableAll = false;
            if (disable) foreach (TreeNode node in projectTree.SelectedNodes)
            {
                if (node.Parent == null) // project node
                {
                    disableAll = true;
                    break;
                }
            }
            foreach (MenuItem item in MenuItems(contextMenu))
            {
                item.IsEnabled = !disableAll && (!disable ||
                    ((item.Tag != null) && item.Tag.ToString().Contains("MultipleNodes")));
                if (item.Tag != null && item.Tag.ToString().Contains("Paste"))
                {
                    item.IsEnabled = item.IsEnabled && s_ClipboardMayHaveElements;
                }
                if (item.Tag != null && item.Tag.ToString().Contains("PasteLink"))
                {
                    item.IsEnabled = item.IsEnabled && m_ExportItems != null;
                }
                if (item.Tag != null && item.Tag.ToString().Contains("OnlyMusicLists"))
                {
                    if (!(projectTree.SelectedNode.Tag is IMusicList) && (!(projectTree.SelectedNode.Tag is IModeElement) || !((projectTree.SelectedNode.Tag as IModeElement).StartElement is IMusicList)))
                    {
                        item.IsEnabled = false;
                        item.IsVisible = false;
                    }
                    else if (disable)
                    {
                        item.IsEnabled = false;
                        item.IsVisible = true;
                    }
                    else
                    {
                        item.IsEnabled = true;
                        item.IsVisible = true;
                    }
                }
            }
        }

        private void UpdateVisiblityDueToModeElement(ContextMenu contextMenu)
        {
            bool visible = SelectedNode != null && SelectedNode.Tag is IModeElement;
            foreach (MenuItem item in MenuItems(contextMenu))
            {
                if (item.Tag != null && item.Tag.ToString().Contains("OnlyMode"))
                {
                    item.IsVisible = visible;
                }
            }
        }

        private void projectTree_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Source is TextBox)
            {
                // renaming a node
                return;
            }
            bool control = (e.KeyModifiers & KeyModifiers.Control) != 0;
            // as in the context menu: a playing element can't be renamed, deleted, cut or pasted into
            bool playing = projectTree.SelectedNodes.Any(IsNodePlaying);
            if (e.Key == Key.F2)
            {
                e.Handled = true;
                if (SelectedNode != null && !playing)
                {
                    if (SelectedNode == projectTree.Nodes[0])
                        RenameProject();
                    else if (SelectedNode.Tag is IMode)
                        RenameMode();
                    else
                        RenameElement();
                }
            }
            else if (e.Key == Key.F3)
            {
                e.Handled = true;
                if (SelectedNode != null)
                {
                    if (SelectedNode.Tag is IMode)
                    {
                        SelectModeKey();
                    }
                    else if (SelectedNode.Tag is IModeElement)
                    {
                        SelectModeElementKey();
                    }
                }
            }
            else if (e.Key == Key.Enter)
            {
                e.Handled = true;
                DefaultNodeAction();
            }
            else if (e.Key == Key.Delete && SelectedNode != null)
            {
                e.Handled = true;
                if (playing)
                    return;
                TreeNode parent = SelectedNode.Parent;
                DeleteElements();
                if (parent != null)
                {
                    SelectedNode = parent;
                }
            }
            else if (control && e.Key == Key.C)
            {
                e.Handled = true;
                CopyElements();
            }
            else if (control && e.Key == Key.X)
            {
                e.Handled = true;
                if (!playing)
                    CutElements();
            }
            else if (control && e.Key == Key.V)
            {
                e.Handled = true;
                if (projectTree.SelectedNodes.Count == 1 && !playing && !(projectTree.SelectedNode.Tag is IBackgroundSoundChoice))
                {
                    PasteElements();
                }
            }
        }

        private void toolStripMenuItem3_Click(object sender, RoutedEventArgs e)
        {
            SelectModeElementKey();
        }

        private void toolStripMenuItem4_Click(object sender, RoutedEventArgs e)
        {
            SelectModeElementKey();
        }

        private void toolStripMenuItem5_Click(object sender, RoutedEventArgs e)
        {
            SelectModeElementKey();
        }

        private void setKeyButton_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedNode == null)
                return;
            if (SelectedNode.Tag is IMode)
            {
                SelectModeKey();
            }
            else
            {
                SelectModeElementKey();
            }
        }

        private async void ExportElements()
        {
            List<IXmlWritable> exportItems = new List<IXmlWritable>();
            // export only root nodes
            WithSelectedRoots((TreeNode rootElement) =>
            {
                if (rootElement.Tag is IXmlWritable)
                    exportItems.Add(rootElement.Tag as IXmlWritable);
            });
            if (exportItems.Count == 0)
                return;
            String exportFileName = await Ui.SaveFile(this, null, UIStrings.ProjectExplorer_exportDialog_Filter, "ares", null);
            if (!String.IsNullOrEmpty(exportFileName))
            {
                try
                {
                    if (exportFileName.EndsWith(".apkg", StringComparison.InvariantCultureIgnoreCase))
                    {
                        String tempFileName = CreateTempProjectFileName();
                        Data.DataModule.ProjectManager.ExportElements(exportItems, tempFileName);
                        Ares.CommonGUI.ProgressMonitor monitor = new Ares.CommonGUI.ProgressMonitor(Ui.GetWindow(this), StringResources.Exporting);
                        Ares.ModelInfo.Exporter.Export(monitor, exportItems, tempFileName, exportFileName, error =>
                        {
                            Ui.InvokeOrPost(() =>
                            {
                                DeleteTempFile(tempFileName);
                                monitor.Close();
                                if (error != null)
                                {
                                    MessageBoxes.Show(this, String.Format(StringResources.ExportError, error.Message), StringResources.Ares,
                                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                                }
                            });
                        });
                    }
                    else
                    {
                        Data.DataModule.ProjectManager.ExportElements(exportItems, exportFileName);
                    }
                }
                catch (Exception ex)
                {
                    _ = MessageBoxes.Show(this, String.Format(StringResources.SaveError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private async void CutElements()
        {
            await CopyElementsAsync();
            DeleteElements();
        }

        /// <summary>Exported project elements, on the clipboard or dragged.</summary>
        public class ClipboardElements
        {
            public String SerializedForm { get; set; }
            public int SourceId { get; set; }
        }

        /// <summary>Drag &amp; drop format of project elements (dragged in this application only).</summary>
        public static readonly DataFormat<ClipboardElements> ElementsDragFormat = DataFormat.CreateInProcessFormat<ClipboardElements>("Ares.ProjectElements");

        /// <summary>Clipboard format of project elements: the source id, a line break, then the exported elements (XML).</summary>
        private static readonly DataFormat<String> ElementsClipboardFormat = DataFormat.CreateStringApplicationFormat("Ares.ProjectElements");

        private async Task SetElementsToClipboard(ClipboardElements elements)
        {
            IClipboard clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard == null)
                return;
            DataTransfer data = new DataTransfer();
            data.Add(DataTransferItem.Create(ElementsClipboardFormat, elements.SourceId + "\n" + elements.SerializedForm));
            await clipboard.SetDataAsync(data);
            s_ClipboardMayHaveElements = true;
        }

        private async Task<ClipboardElements> GetElementsFromClipboard()
        {
            IClipboard clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard == null)
                return null;
            try
            {
                using (var data = await clipboard.TryGetDataAsync())
                {
                    if (data == null)
                        return null;
                    String content = await data.TryGetValueAsync(ElementsClipboardFormat);
                    if (String.IsNullOrEmpty(content))
                        return null;
                    int pos = content.IndexOf('\n');
                    int sourceId;
                    if (pos < 0 || !Int32.TryParse(content.Substring(0, pos), out sourceId))
                        return null;
                    return new ClipboardElements() { SourceId = sourceId, SerializedForm = content.Substring(pos + 1) };
                }
            }
            catch (Exception)
            {
                // clipboard content not readable
                return null;
            }
        }

        private void CopyElements()
        {
            _ = CopyElementsAsync();
        }

        private async Task CopyElementsAsync()
        {
            List<IXmlWritable> exportItems = new List<IXmlWritable>();
            // export only root nodes
            WithSelectedRoots((TreeNode rootElement) =>
            {
                if (rootElement.Tag is IXmlWritable)
                    exportItems.Add(rootElement.Tag as IXmlWritable);
            });
            if (exportItems.Count == 0)
                return;
            StringBuilder serializedForm = new StringBuilder();
            Data.DataModule.ProjectManager.ExportElements(exportItems, serializedForm);
            ClipboardElements cpElements = new ClipboardElements() { SerializedForm = serializedForm.ToString(), SourceId = m_Id };
            m_ExportItems = exportItems;
            await SetElementsToClipboard(cpElements);
        }

        public async void PasteElements()
        {
            if (SelectedNode == null)
                return;
            ClipboardElements cpElements = await GetElementsFromClipboard();
            if (cpElements == null)
                return;
            String serializedForm = cpElements.SerializedForm;

            Ares.ModelInfo.ModelChecks.Instance.CancelChecks();
            IList<IXmlWritable> elements = Data.DataModule.ProjectManager.ImportElementsFromString(serializedForm);
            TreeNode parentNode = SelectedNode;
            bool hasEnabledElements = false;
            bool linkCycleRefused = false;
            foreach (IXmlWritable element in elements)
            {
                bool enabled = !CreatesLinkCycle(parentNode.Tag, element, false, ref linkCycleRefused) && IsImportPossible(parentNode.Tag, element);
                if (enabled)
                {
                    hasEnabledElements = true;
                    AddImportedElement(parentNode, parentNode.Tag, element);
                }
            }
            if (linkCycleRefused)
            {
                ShowLinkCycleMessage();
            }
            if (!hasEnabledElements)
            {
                if (!linkCycleRefused)
                    _ = MessageBoxes.Show(this, StringResources.NoPasteableElements, StringResources.Ares, MessageBoxButtons.OK);
                return;
            }
            else
            {
                Ares.ModelInfo.ModelChecks.Instance.CheckAll(m_Project);
            }
        }

        private async void PasteElementsAsLink()
        {
            if (SelectedNode == null)
                return;
            ClipboardElements cpElements = await GetElementsFromClipboard();
            if (cpElements == null)
                return;
            if (m_ExportItems == null)
                return;
            if (cpElements.SourceId != this.m_Id)
            {
                return;
            }
            Ares.ModelInfo.ModelChecks.Instance.CancelChecks();
            TreeNode parentNode = SelectedNode;
            List<IXmlWritable> roots = m_ExportItems;
            bool linkCycleRefused = false;
            foreach (IXmlWritable element in roots)
            {
                bool enabled = !CreatesLinkCycle(parentNode.Tag, element, true, ref linkCycleRefused) && IsImportPossible(parentNode.Tag, element);
                if (enabled)
                {
                    if (element is IReferenceElement)
                    {
                        IElement referencedElement = DataModule.ElementRepository.GetElement((element as IReferenceElement).ReferencedId);
                        if (referencedElement != null)
                        {
                            AddLink(parentNode, parentNode.Tag, referencedElement);
                        }
                    }
                    else
                    {
                        AddLink(parentNode, parentNode.Tag, element);
                    }
                }
            }
            if (linkCycleRefused)
            {
                ShowLinkCycleMessage();
            }
        }

        /// <summary>
        /// True if adding the element (as a link or a copy) to the parent would make a link 
        /// start the element it is in again (T7); sets refused then.
        /// </summary>
        private static bool CreatesLinkCycle(object parentElement, IXmlWritable element, bool asLink, ref bool refused)
        {
            if (parentElement is IElement parent && ReferenceCycles.WouldCreateCycle(parent, element, asLink))
            {
                refused = true;
                return true;
            }
            return false;
        }

        private void ShowLinkCycleMessage()
        {
            Ui.Post(() => MessageBoxes.Show(this, StringResources.LinkStartsItself, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Warning));
        }

        private async void SelectTagsForElement()
        {
            IMusicList musicList = SelectedNode.Tag as IMusicList;
            if (musicList == null)
            {
                IModeElement modeElement = SelectedNode.Tag as IModeElement;
                if (modeElement != null)
                {
                    musicList = modeElement.StartElement as IMusicList;
                }
            }
            if (musicList != null)
            {
                var fileLists = new Ares.ModelInfo.FileLists(Ares.ModelInfo.DuplicateRemoval.PathBased);
                var tempList = new List<IXmlWritable>();
                tempList.Add(musicList as IXmlWritable);
                var files = fileLists.GetAllFiles(tempList);
                var pathList = new List<String>();
                var directories = new HashSet<String>();
                foreach (IFileElement element in files)
                {
                    pathList.Add(element.FilePath);
                    directories.Add(System.IO.Path.GetDirectoryName(element.FilePath));
                }

                if (pathList.Count > 10 && directories.Count > 1)
                {
                    if (await MessageBoxes.Show(this, String.Format(StringResources.MultiFileTagQuestion, pathList.Count, directories.Count), StringResources.Ares,
                        MessageBoxButtons.OKCancel, MessageBoxIcon.None) == DialogResult.Cancel)
                        return;
                }

                int languageId = m_Project.TagLanguageId;
                if (languageId == -1)
                {
                    try
                    {
                        languageId = Ares.Tags.TagsModule.GetTagsDB().TranslationsInterface.GetIdOfCurrentUILanguage();
                    }
                    catch (Ares.Tags.TagsDbException ex)
                    {
                        _ = MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }
                Dialogs.FileTagsDialog dialog = new Dialogs.FileTagsDialog();
                dialog.LanguageId = languageId;
                dialog.SetFiles(pathList);
                if (await dialog.ShowModal(this) == DialogResult.OK)
                {
                    ChangeTagsForFiles(pathList, dialog.AddedTags, dialog.RemovedTags, languageId);
                    Actions.ProjectTagLanguage.Set(m_Project, dialog.LanguageId);
                }
            }
        }

        private void ChangeTagsForFiles(List<String> files, HashSet<int> addedTags, HashSet<int> removedTags, int languageId)
        {
            try
            {
                Actions.Actions.Instance.AddNew(new Actions.ChangeFileTagsAction(files, addedTags, removedTags, languageId), m_Project);
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool IsImportPossible(object parentElement, IXmlWritable element)
        {
            if (element is IReferenceElement)
            {
                IElement referencedElement = Data.DataModule.ElementRepository.GetElement((element as IReferenceElement).ReferencedId);
                if (referencedElement != null)
                    return IsImportPossible(parentElement, referencedElement);
                else
                    return false;
            }
            if (parentElement is IProject)
            {
                return element is IMode;
            }
            else if (parentElement is IMode)
            {
                if (element is IModeElement || element is IGeneralElementContainer)
                {
                    // not individual sound choices
                    return !(element is IBackgroundSoundChoice);
                }
                else
                {
                    return false;
                }
            }
            else if (parentElement is IModeElement)
            {
                return IsImportPossible((parentElement as IModeElement).StartElement, element);
            }
            else if (parentElement is IBackgroundSounds)
            {
                return element is IBackgroundSoundChoice;
            }
            else if (parentElement is IGeneralElementContainer)
            {
                return !(element is IMode) && !(element is IBackgroundSoundChoice);
            }
            else
            {
                return false;
            }
        }

        private void AddLink(TreeNode parent, object parentElement, IXmlWritable element)
        {
            if (element == null)
                return;

            if (parentElement is IProject)
            {
                // should not happen
                return;
            }
            else if (parentElement is IMode)
            {
                if (element is IModeElement)
                {
                    AddLink(parent, parentElement, (element as IModeElement).StartElement);
                }
                else
                {
                    IElement newLink = null;
                    if (element is IReferenceElement)
                    {
                        newLink = DataModule.ElementFactory.CreateReferenceElement((element as IReferenceElement).ReferencedId);
                    }
                    else
                    {
                        newLink = DataModule.ElementFactory.CreateReferenceElement((element as IElement).Id);
                    }
                    IModeElement modeElement = DataModule.ElementFactory.CreateModeElement(newLink.Title, newLink);
                    TreeNode node = CreateModeElementNode(modeElement);
                    Actions.Actions.Instance.AddNew(new AddModeElementAction(parent, modeElement, node), m_Project);
                    AddSubElements(node, modeElement.StartElement); // though there shouldn't be any sub-elements in current design
                }
            }
            else if (parentElement is IModeElement)
            {
                AddLink(parent, (parentElement as IModeElement).StartElement, element);
            }
            else if (parentElement is IBackgroundSounds)
            {
                // not supported yet
                return;
            }
            else if (parentElement is IGeneralElementContainer)
            {
                IElement elem = element is IModeElement ? (element as IModeElement).StartElement : element as IElement;
                IElement newLink = null;
                if (elem is IReferenceElement)
                {
                    newLink = DataModule.ElementFactory.CreateReferenceElement((elem as IReferenceElement).ReferencedId);
                }
                else
                {
                    newLink = DataModule.ElementFactory.CreateReferenceElement((elem as IElement).Id);
                }
                bool oldListen = listenForContainerChanges;
                listenForContainerChanges = false;
                TreeNode newNode;
                Actions.Actions.Instance.AddNew(new AddElementAction(parent, parentElement as IGeneralElementContainer, newLink,
                    CreateElementNode, out newNode), m_Project);
                AddSubElements(newNode, newLink); // though there shouldn't be any sub-elements in current design
                listenForContainerChanges = oldListen;
            }
        }

        private void AddImportedElement(TreeNode parent, object parentElement, IXmlWritable element)
        {
            if (parentElement is IProject)
            {
                TreeNode modeNode;
                IMode mode = element as IMode;
                Actions.Actions.Instance.AddNew(new AddModeAction(parent, mode, out modeNode), m_Project);
                modeNode.ContextMenu = modeContextMenu;
                modeNode.ImageIndex = modeNode.SelectedImageIndex = 8;
                foreach (IModeElement modeElement in mode.GetElements())
                {
                    AddModeElement(modeNode, modeElement);
                }
            }
            else if (parentElement is IMode)
            {
                if (element is IModeElement)
                {
                    IModeElement modeElement = element as IModeElement;
                    TreeNode newNode = CreateModeElementNode(modeElement);
                    Actions.Actions.Instance.AddNew(new AddModeElementAction(parent, modeElement, newNode), m_Project);
                    AddSubElements(newNode, modeElement.StartElement);
                }
                else
                {
                    IModeElement modeElement = DataModule.ElementFactory.CreateModeElement(element.Title, element as IElement);
                    TreeNode node = CreateModeElementNode(modeElement);
                    Actions.Actions.Instance.AddNew(new AddModeElementAction(parent, modeElement, node), m_Project);
                    AddSubElements(node, modeElement.StartElement);
                }
            }
            else if (parentElement is IModeElement)
            {
                AddImportedElement(parent, (parentElement as IModeElement).StartElement, element);
            }
            else if (parentElement is IBackgroundSounds)
            {
                bool oldListen = listenForContainerChanges;
                listenForContainerChanges = false;
                TreeNode newNode;
                Actions.Actions.Instance.AddNew(new AddSoundChoiceAction(parent, parentElement as IBackgroundSounds, element,
                    CreateElementNode, out newNode), m_Project);
                listenForContainerChanges = oldListen;
            }
            else if (parentElement is IGeneralElementContainer)
            {
                IElement elem = element is IModeElement ? (element as IModeElement).StartElement : element as IElement;
                bool oldListen = listenForContainerChanges;
                listenForContainerChanges = false;
                TreeNode newNode;
                Actions.Actions.Instance.AddNew(new AddElementAction(parent, parentElement as IGeneralElementContainer, elem,
                    CreateElementNode, out newNode), m_Project);
                AddSubElements(newNode, elem);
                listenForContainerChanges = oldListen;
            }
        }

        private class MessageBoxProvider : Ares.ModelInfo.IMessageBoxProvider
        {
            private readonly Visual m_Owner;

            public MessageBoxProvider(Visual owner)
            {
                m_Owner = owner;
            }

            public async Task<Ares.ModelInfo.MessageBoxResult> ShowYesNoCancelBox(string prompt)
            {
                switch (await MessageBoxes.Show(m_Owner, prompt, StringResources.Ares, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question))
                {
                    case DialogResult.Yes:
                        return Ares.ModelInfo.MessageBoxResult.Yes;
                    case DialogResult.No:
                        return Ares.ModelInfo.MessageBoxResult.No;
                    default:
                        return Ares.ModelInfo.MessageBoxResult.Cancel;
                }
            }
        }

        // a unique name for a project file in the temp folder (GetTempFileName creates a file without the extension)
        private static String CreateTempProjectFileName()
        {
            String tempFileName = System.IO.Path.GetTempFileName();
            DeleteTempFile(tempFileName);
            return tempFileName + ".ares";
        }

        private static void DeleteTempFile(String fileName)
        {
            try
            {
                System.IO.File.Delete(fileName);
            }
            catch (System.IO.IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private async void Import()
        {
            String importFileName = await Ui.OpenFile(this, null, UIStrings.ProjectExplorer_importDialog_Filter, null);
            if (!String.IsNullOrEmpty(importFileName))
            {
                try
                {
                    String fileName = importFileName;
                    if (fileName.EndsWith(".apkg", StringComparison.InvariantCultureIgnoreCase))
                    {
                        String tempFileName = CreateTempProjectFileName();
                        Ares.CommonGUI.ProgressMonitor monitor = new Ares.CommonGUI.ProgressMonitor(Ui.GetWindow(this), StringResources.Importing);
                        Ares.ModelInfo.Importer.Import(monitor, fileName, tempFileName, false, new MessageBoxProvider(this), (error, cancelled) =>
                        {
                            Ui.InvokeOrPost(() =>
                            {
                                monitor.Close();
                                if (error != null)
                                {
                                    MessageBoxes.Show(this, String.Format(StringResources.ImportError, error.Message), StringResources.Ares,
                                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                                }
                                else if (!cancelled)
                                {
                                    DoImport(tempFileName); // reads the file before it awaits anything
                                }
                                DeleteTempFile(tempFileName);
                            });
                        });
                    }
                    else
                    {
                        DoImport(fileName);
                    }
                }
                catch (Exception e)
                {
                    _ = MessageBoxes.Show(this, String.Format(StringResources.LoadError, e.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private async void DoImport(String fileName)
        {
            try 
            {
                Ares.ModelInfo.ModelChecks.Instance.CancelChecks();
                IList<IXmlWritable> elements = Data.DataModule.ProjectManager.ImportElements(fileName);
                TreeNode parentNode = SelectedNode;
                List<Dialogs.ImportElement> importElements = new List<Dialogs.ImportElement>();
                bool hasEnabledElements = false;
                foreach (IXmlWritable element in elements)
                {
                    bool enabled = IsImportPossible(parentNode.Tag, element);
                    importElements.Add(new Dialogs.ImportElement(element, enabled));
                    if (enabled)
                    {
                        hasEnabledElements = true;
                    }
                }
                if (!hasEnabledElements)
                {
                    _ = MessageBoxes.Show(this, StringResources.NoImportableElements, StringResources.Ares, MessageBoxButtons.OK);
                    return;
                }
                Dialogs.ImportDialog dialog = new Dialogs.ImportDialog();
                dialog.SetElements(importElements);
                if (await dialog.ShowModal(this) == DialogResult.OK)
                {
                    foreach (Dialogs.ImportElement importElement in importElements)
                    {
                        if (importElement.Selected)
                        {
                            AddImportedElement(parentNode, parentNode.Tag, importElement.Element);
                        }
                    }
                }
                Ares.ModelInfo.ModelChecks.Instance.CheckAll(m_Project);
            }
            catch (Exception e)
            {
                _ = MessageBoxes.Show(this, String.Format(StringResources.LoadError, e.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void exportToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            ExportElements();
        }

        private void importToolStripMenuItem1_Click(object sender, RoutedEventArgs e)
        {
            Import();
        }

        private void exportToolStripMenuItem1_Click(object sender, RoutedEventArgs e)
        {
            ExportElements();
        }

        private void importToolStripMenuItem2_Click(object sender, RoutedEventArgs e)
        {
            Import();
        }

        private void exportToolStripMenuItem2_Click(object sender, RoutedEventArgs e)
        {
            ExportElements();
        }

        private void importToolStripMenuItem3_Click(object sender, RoutedEventArgs e)
        {
            Import();
        }

        private void exportToolStripMenuItem3_Click(object sender, RoutedEventArgs e)
        {
            ExportElements();
        }

        private void importToolStripMenuItem4_Click(object sender, RoutedEventArgs e)
        {
            Import();
        }

        private void importToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            Import();
        }

        private void toolStripMenuItem4_Click_1(object sender, RoutedEventArgs e)
        {
            CutElements();
        }

        private void toolStripMenuItem5_Click_1(object sender, RoutedEventArgs e)
        {
            CopyElements();
        }

        private void toolStripMenuItem3_Click_1(object sender, RoutedEventArgs e)
        {
            PasteElements();
        }

        private void toolStripMenuItem8_Click(object sender, RoutedEventArgs e)
        {
            PasteElements();
        }

        private void toolStripMenuItem7_Click(object sender, RoutedEventArgs e)
        {
            CopyElements();
        }

        private void toolStripMenuItem6_Click(object sender, RoutedEventArgs e)
        {
            CutElements();
        }

        private void toolStripMenuItem11_Click(object sender, RoutedEventArgs e)
        {
            PasteElements();
        }

        private void toolStripMenuItem10_Click(object sender, RoutedEventArgs e)
        {
            CopyElements();
        }

        private void toolStripMenuItem9_Click(object sender, RoutedEventArgs e)
        {
            CutElements();
        }

        private void toolStripMenuItem13_Click(object sender, RoutedEventArgs e)
        {
            PasteElements();
        }

        private void toolStripMenuItem12_Click(object sender, RoutedEventArgs e)
        {
            CopyElements();
        }

        private void toolStripMenuItem11_Click_1(object sender, RoutedEventArgs e)
        {
            CutElements();
        }

        private void projectContextMenu_Opening(object sender, CancelEventArgs e)
        {
            ContextMenu menu = sender as ContextMenu;
            if (menu == null)
                return;
            foreach (MenuItem item in MenuItems(menu))
            {
                if (item.Tag != null && item.Tag.ToString().Contains("Paste"))
                {
                    item.IsEnabled = s_ClipboardMayHaveElements;
                }
                if (item.Tag != null && item.Tag.ToString().Contains("PasteLink"))
                {
                    item.IsEnabled = item.IsEnabled && m_ExportItems != null;
                }
            }
            UpdatePasteItems(menu);
        }

        /// <summary>
        /// Whether the clipboard may contain project elements; the context menus use this when they open
        /// and then check the clipboard (asynchronously).
        /// </summary>
        private static bool s_ClipboardMayHaveElements = false;

        private async void UpdatePasteItems(ContextMenu menu)
        {
            if (menu == null)
                return;
            bool hasElements = (await GetElementsFromClipboard()) != null;
            s_ClipboardMayHaveElements = hasElements;
            if (!hasElements)
            {
                foreach (MenuItem item in MenuItems(menu))
                {
                    if (item.Tag != null && item.Tag.ToString().Contains("Paste"))
                        item.IsEnabled = false;
                }
            }
        }

        private void pasteToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            PasteElements();
        }

        private bool m_DragStartedHere = false;
        // the nodes of a drag that started in this tree
        private List<TreeNode> m_DragNodes = null;
        // set by projectTree_DragDrop: per dragged node, whether its copy was added at the target
        private List<bool> m_AddedAtDropTarget = null;
        private List<IXmlWritable> m_ExportItems = null;

        private async void projectTree_ItemDrag(object sender, TreeItemDragEventArgs e)
        {
            m_ExportItems = new List<IXmlWritable>();
            List<TreeNode> exportNodes = new List<TreeNode>();
            // export only root nodes
            WithSelectedRoots((TreeNode rootElement) =>
            {
                if (rootElement.Tag is IXmlWritable)
                {
                    m_ExportItems.Add(rootElement.Tag as IXmlWritable);
                    exportNodes.Add(rootElement);
                }
            });
            if (m_ExportItems.Count == 0)
                return;
            StringBuilder serializedForm = new StringBuilder();
            Data.DataModule.ProjectManager.ExportElements(m_ExportItems, serializedForm);
            ClipboardElements cpElements = new ClipboardElements() { SerializedForm = serializedForm.ToString() };
            DataTransfer data = new DataTransfer();
            data.Add(DataTransferItem.Create(ElementsDragFormat, cpElements));
            m_DragStartedHere = true;
            m_DragNodes = exportNodes;
            m_AddedAtDropTarget = null;
            DragDropEffects effects = DragDropEffects.None;
            try
            {
                effects = await DragDrop.DoDragDropAsync(e.PressedArgs, data, DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link);
            }
            finally
            {
                m_DragNodes = null;
                m_DragStartedHere = false;
            }
            List<bool> addedAtDropTarget = m_AddedAtDropTarget;
            m_AddedAtDropTarget = null;
            if (effects == DragDropEffects.Move)
            {
                foreach (TreeNode rootNode in Ares.Editor.Controls.TreeDropRules.NodesToRemoveAfterMove(exportNodes, addedAtDropTarget))
                {
                    if (rootNode.Tag is IMode)
                        DeleteMode(rootNode);
                    else
                        DeleteElement(rootNode);
                }
            }
            m_ExportItems = null;
        }

        private void projectTree_DragEnter(object sender, DragEventArgs e)
        {
            CheckAllowedDrop(e);
        }

        private void CheckAllowedDrop(DragEventArgs e)
        {
            DragDropEffects allowed = e.DragEffects;
            bool control = (e.KeyModifiers & KeyModifiers.Control) != 0;
            bool shift = (e.KeyModifiers & KeyModifiers.Shift) != 0;
            if (e.DataTransfer.Contains(ElementsDragFormat))
            {
                TreeNode node = projectTree.GetNodeAt(e);
                if (node == null || node.Tag is IBackgroundSoundChoice)
                {
                    e.DragEffects = DragDropEffects.None;
                }
                else if (control && shift && ((allowed & DragDropEffects.Link) == DragDropEffects.Link) 
                    && !(node.Tag is IProject) && !(node.Tag is IBackgroundSounds) && !((node.Tag is IModeElement) && ((IModeElement)node.Tag).StartElement is IBackgroundSounds))
                {
                    e.DragEffects = DragDropEffects.Link;
                }
                else if (control && ((allowed & DragDropEffects.Copy) == DragDropEffects.Copy))
                {
                    e.DragEffects = DragDropEffects.Copy;
                }
                else if ((allowed & DragDropEffects.Move) == DragDropEffects.Move)
                {
                    e.DragEffects = DragDropEffects.Move;
                }
                else
                {
                    e.DragEffects = DragDropEffects.None;
                }
            }
            else
            {
                e.DragEffects = DragDropEffects.None;
            }
            if (e.DragEffects != DragDropEffects.None)
                e.DragEffects = Ares.Editor.Controls.TreeDropRules.AllowedEffect(e.DragEffects, projectTree.GetNodeAt(e), m_DragNodes);
            e.Handled = true;
            // highlight the node the elements would be added to
            TreeNode target = e.DragEffects != DragDropEffects.None ? projectTree.GetNodeAt(e) : null;
            if (target != null && m_ExportItems != null && !m_ExportItems.Any(element => IsImportPossible(target.Tag, element)))
                target = null;
            projectTree.DropTargetNode = target;
        }

        private void projectTree_DragOver(object sender, DragEventArgs e)
        {
            CheckAllowedDrop(e);
        }

        private void projectTree_DragDrop(object sender, DragEventArgs e)
        {
                // the effect as decided by DragOver
                CheckAllowedDrop(e);
                projectTree.DropTargetNode = null;
                e.Handled = true;
                if (e.DragEffects == DragDropEffects.None)
                    return; // e.g. a move into the dragged nodes themselves
                TreeNode node = projectTree.GetNodeAt(e);
                if (node == null || node.Tag is IBackgroundSoundChoice)
                {
                    e.DragEffects = DragDropEffects.None;
                    return;
                }
                ClipboardElements cpElements = e.DataTransfer.TryGetValue(ElementsDragFormat);
                if (cpElements == null)
                {
                    e.DragEffects = DragDropEffects.None;
                    return;
                }
                String serializedForm = cpElements.SerializedForm;

                Ares.ModelInfo.ModelChecks.Instance.CancelChecks();
                IList<IXmlWritable> elements = Data.DataModule.ProjectManager.ImportElementsFromString(serializedForm);
                TreeNode parentNode = node;
                bool hasEnabledElements = false;
                bool linkCycleRefused = false;
                if (m_DragStartedHere && e.DragEffects == DragDropEffects.Link)
                {
                    foreach (IXmlWritable element in m_ExportItems)
                    {
                        bool enabled = !CreatesLinkCycle(parentNode.Tag, element, true, ref linkCycleRefused) && IsImportPossible(parentNode.Tag, element);
                        if (enabled)
                        {
                            hasEnabledElements = true;
                            if (element is IReferenceElement)
                            {
                                IElement referencedElement = DataModule.ElementRepository.GetElement((element as IReferenceElement).ReferencedId);
                                if (referencedElement != null)
                                {
                                    AddLink(parentNode, parentNode.Tag, referencedElement);
                                }
                            }
                            else
                            {
                                AddLink(parentNode, parentNode.Tag, element);
                            }
                        }
                    }
                }
                else
                {
                    List<bool> addedAtDropTarget = new List<bool>();
                    foreach (IXmlWritable element in elements)
                    {
                        bool enabled = !CreatesLinkCycle(parentNode.Tag, element, false, ref linkCycleRefused) && IsImportPossible(parentNode.Tag, element);
                        addedAtDropTarget.Add(enabled);
                        if (enabled)
                        {
                            hasEnabledElements = true;
                            AddImportedElement(parentNode, parentNode.Tag, element);
                        }
                    }
                    if (m_DragStartedHere)
                        m_AddedAtDropTarget = addedAtDropTarget;
                }
                if (linkCycleRefused)
                {
                    ShowLinkCycleMessage();
                }
                if (!hasEnabledElements)
                {
                    e.DragEffects = DragDropEffects.None;
                    if (!linkCycleRefused)
                        Ui.Post(() => MessageBoxes.Show(this, StringResources.NoDroppableElements, StringResources.Ares, MessageBoxButtons.OK));
                    return;
                }
        }

        private void toolStripMenuItem14_Click(object sender, RoutedEventArgs e)
        {
            AddMacro();
        }

        private void toolStripMenuItem15_Click(object sender, RoutedEventArgs e)
        {
            PasteElementsAsLink();
        }

        private void toolStripMenuItem16_Click(object sender, RoutedEventArgs e)
        {
            PasteElementsAsLink();
        }

        private void tagsToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            SelectTagsForElement();
        }

        private void addMusicByTagsToolStripItem_Click(object sender, RoutedEventArgs e)
        {
            AddMusicByTags();
        }

        private void addMusicByTagsToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            AddMusicByTags();
        }

        private void moveUpButton_Click(object sender, RoutedEventArgs e)
        {
            MoveUp();
        }

        private void MoveUp()
        {
            if (SelectedNode != null && SelectedNode.Tag != null)
            {
                IMode mode = SelectedNode.Tag as IMode;
                if (mode != null)
                {
                    int index = 0;
                    for (; index < m_Project.GetModes().Count; ++index)
                    {
                        if (m_Project.GetModes()[index] == mode)
                            break;
                    }
                    if (index < m_Project.GetModes().Count && index > 0)
                    {
                        Actions.Actions.Instance.AddNew(new Actions.ModeMoveAction(mode, index, index - 1, SelectedNode.Parent, () => AdaptMoveButtons()), m_Project);
                    }
                    return;
                }
                IModeElement modeElement = SelectedNode.Tag as IModeElement;
                if (modeElement == null)
                    return;
                mode = SelectedNode.Parent != null ? SelectedNode.Parent.Tag as IMode : null; // null: node removed by an undo (X2)
                if (mode != null)
                {
                    int index = 0;
                    for (; index < mode.GetElements().Count; ++index)
                    {
                        if (mode.GetElements()[index] == modeElement)
                            break;
                    }
                    if (index < mode.GetElements().Count && index > 0)
                    {
                        Actions.Actions.Instance.AddNew(new Actions.ModeElementMoveAction(mode, index, index - 1, SelectedNode.Parent, () => AdaptMoveButtons()), m_Project);
                    }
                }
            }
        }

        private void MoveDown()
        {
            if (SelectedNode != null && SelectedNode.Tag != null)
            {
                IMode mode = SelectedNode.Tag as IMode;
                if (mode != null)
                {
                    int index = 0;
                    for (; index < m_Project.GetModes().Count; ++index)
                    {
                        if (m_Project.GetModes()[index] == mode)
                            break;
                    }
                    if (index < m_Project.GetModes().Count - 1)
                    {
                        Actions.Actions.Instance.AddNew(new Actions.ModeMoveAction(mode, index, index + 1, SelectedNode.Parent, () => AdaptMoveButtons()), m_Project);
                    }
                    return;
                }
                IModeElement modeElement = SelectedNode.Tag as IModeElement;
                if (modeElement == null)
                    return;
                mode = SelectedNode.Parent != null ? SelectedNode.Parent.Tag as IMode : null; // null: node removed by an undo (X2)
                if (mode != null)
                {
                    int index = 0;
                    for (; index < mode.GetElements().Count; ++index)
                    {
                        if (mode.GetElements()[index] == modeElement)
                            break;
                    }
                    if (index < mode.GetElements().Count - 1)
                    {
                        Actions.Actions.Instance.AddNew(new Actions.ModeElementMoveAction(mode, index, index + 1, SelectedNode.Parent, () => AdaptMoveButtons()), m_Project);
                    }
                }
            }
        }

        private void AdaptMoveButtons()
        {
            // Actions call this while they move the node; the tree selects it again afterwards
            Ui.Post(() =>
            {
                moveUpButton.IsEnabled = CanMoveUp();
                moveDownButton.IsEnabled = CanMoveDown();
            });
        }

        private void moveDownButton_Click(object sender, RoutedEventArgs e)
        {
            MoveDown();
        }

        private bool CanMoveDown()
        {
            if (SelectedNode != null && SelectedNode.Tag != null)
            {
                IMode mode = SelectedNode.Tag as IMode;
                if (mode != null)
                {
                    int index = 0;
                    for (; index < m_Project.GetModes().Count; ++index)
                    {
                        if (m_Project.GetModes()[index] == mode)
                            break;
                    }
                    return index < m_Project.GetModes().Count - 1;
                }
                IModeElement modeElement = SelectedNode.Tag as IModeElement;
                if (modeElement == null)
                    return false;
                mode = SelectedNode.Parent != null ? SelectedNode.Parent.Tag as IMode : null; // null: node removed by an undo (X2)
                if (mode != null)
                {
                    int index = 0;
                    for (; index < mode.GetElements().Count; ++index)
                    {
                        if (mode.GetElements()[index] == modeElement)
                            break;
                    }
                    return index < mode.GetElements().Count - 1;
                }
            }
            return false;
        }

        private bool CanMoveUp()
        {
            if (SelectedNode != null && SelectedNode.Tag != null)
            {
                IMode mode = SelectedNode.Tag as IMode;
                if (mode != null)
                {
                    int index = 0;
                    for (; index < m_Project.GetModes().Count; ++index)
                    {
                        if (m_Project.GetModes()[index] == mode)
                            break;
                    }
                    return index > 0 && index < m_Project.GetModes().Count;
                }
                IModeElement modeElement = SelectedNode.Tag as IModeElement;
                if (modeElement == null)
                    return false;
                mode = SelectedNode.Parent != null ? SelectedNode.Parent.Tag as IMode : null; // null: node removed by an undo (X2)
                if (mode != null)
                {
                    int index = 0;
                    for (; index < mode.GetElements().Count; ++index)
                    {
                        if (mode.GetElements()[index] == modeElement)
                            break;
                    }
                    return index > 0 && index < mode.GetElements().Count;
                }
            }
            return false;
        }

        private void webRadioItem2_Click(object sender, RoutedEventArgs e)
        {
            AddWebRadio();
        }

        private void webRadioMenuItem_Click(object sender, RoutedEventArgs e)
        {
            AddWebRadio();
        }

        private void SortModes(Ares.Editor.Actions.SortType sortType)
        {
            Actions.Actions.Instance.AddNew(new Actions.ModesSortAction(sortType, SelectedNode, () => AdaptMoveButtons()), m_Project);
        }

        private void sortModesByNameAsc_Clicked(object sender, RoutedEventArgs e)
        {
            SortModes(Ares.Editor.Actions.SortType.NameAsc);
        }

        private void sortModesByNameDescMenuItem_Click(object sender, RoutedEventArgs e)
        {
            SortModes(Ares.Editor.Actions.SortType.NameDesc);
        }

        private void sortModesByKeyAscMenuItem_Click(object sender, RoutedEventArgs e)
        {
            SortModes(Actions.SortType.KeyAsc);
        }

        private void sortModesByKeyDescMenuItem_Click(object sender, RoutedEventArgs e)
        {
            SortModes(Actions.SortType.KeyDesc);
        }

        private void SortElements(Actions.SortType sortType)
        {
            Actions.Actions.Instance.AddNew(new Actions.ModeElementsSortAction(sortType, SelectedNode, () => AdaptMoveButtons()), m_Project);
        }

        private void sortElementsByNameAscMenuItem_Click(object sender, RoutedEventArgs e)
        {
            SortElements(SortType.NameAsc);
        }

        private void sortElementsByNameDescMenuItem_Click(object sender, RoutedEventArgs e)
        {
            SortElements(SortType.NameDesc);
        }

        private void sortElementsByKeyAscMenuItem_Click(object sender, RoutedEventArgs e)
        {
            SortElements(SortType.KeyAsc);
        }

        private void sortElementsByKeyDescMenuItem_Click(object sender, RoutedEventArgs e)
        {
            SortElements(SortType.KeyDesc);
        }
    }
}
