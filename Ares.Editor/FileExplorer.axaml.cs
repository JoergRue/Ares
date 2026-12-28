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
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Ares.CommonGUI;
using Ares.Editor.Actions;

namespace Ares.Editor
{
    partial class FileExplorer : DockContent
    {
        private static readonly List<IImage> sImageList = new List<IImage>
        {
            ImageResources.Folder,
            ImageResources.SoundFile,
            ImageResources.MusicFile,
            ImageResources.Error,
        };

        private bool updatePending = false;
        private bool refillPending = false;

        private void ElementChanged(int elementId, Ares.Editor.Actions.ElementChanges.ChangeType changeType)
        {
            // one update for a burst of changes, but any change or removal in it refills the tree
            if (changeType == Actions.ElementChanges.ChangeType.Changed || changeType == Actions.ElementChanges.ChangeType.Removed)
                refillPending = true;
            if (updatePending) return;
            updatePending = true;
            Ui.Post(new System.Action(() =>
            {
                updatePending = false;
                bool refill = refillPending;
                refillPending = false;
                updateInformationPanel();
                if (refill && m_ProjectUseFilter.FilterMode != ProjectUseFilterMode.NoFilter && m_ProjectUseFilter.AutoUpdate)
                {
                    ReFillTree();
                }
            }));
        }

        private IFileExplorerParent m_Parent;
        private Ares.Data.IProject m_Project;

        public FileExplorer()
            : this(FileType.Music, null)
        {
        }

        public FileExplorer(FileType fileType, IFileExplorerParent parent)
        {
            InitializeComponent();
            HideOnClose = true;
            ShowHint = DockState.DockRight;
            m_Parent = parent;
            this.Text = String.Format(StringResources.FileExplorerTitle, fileType == FileType.Music ? StringResources.Music : StringResources.Sounds);
            m_FileType = fileType;
            treeView1.Images = sImageList;
            if (fileType != FileType.Music)
            {
                tagFilterButton.IsEnabled = false;
                tagFilterButton.IsVisible = false;
                tagButton.IsEnabled = false;
                tagButton.IsVisible = false;
            }
            WireEvents();
            ReFillTree();
            if (fileType == FileType.Music)
            {
                Actions.FilesWatcher.Instance.MusicDirChanges += new EventHandler<EventArgs>(DirChanged);
                Actions.TagChanges.Instance.TagsDBChanged += new EventHandler<EventArgs>(Instance_TagsDBChanged);
            }
            else
            {
                Actions.FilesWatcher.Instance.SoundDirChanges += new EventHandler<EventArgs>(DirChanged);
            }
            Ares.Editor.Actions.ElementChanges.Instance.AddListener(-1, ElementChanged);
        }

        private void WireEvents()
        {
            treeView1.AfterSelect += treeView1_AfterSelect;
            treeView1.AddHandler(DragDrop.DropEvent, Ares.CommonGUI.Ui.Guarded<DragEventArgs>(treeView1_DragDrop));
            treeView1.AddHandler(DragDrop.DragEnterEvent, Ares.CommonGUI.Ui.Guarded<DragEventArgs>(treeView1_DragEnter));
            treeView1.AddHandler(DragDrop.DragOverEvent, Ares.CommonGUI.Ui.Guarded<DragEventArgs>(treeView1_DragOver));
            treeView1.AddHandler(DragDrop.DragLeaveEvent, (object sender, DragEventArgs e) => treeView1.DropTargetNode = null);
            treeView1.DoubleTapped += treeView1_DoubleClick;
            treeView1.KeyDown += treeView1_KeyDown;
            treeView1.ItemDrag += treeView1_ItemDrag;
            playButton.Click += playButton_Click;
            stopButton.Click += stopButton_Click;
            refreshButton.Click += refreshButton_Click;
            searchBox.KeyDown += searchBox_KeyPress;
            searchButton.Click += searchButton_Click;
            showInfoButton.Click += showInfoButton_Click;
            tagButton.Click += tagButton_Click;
            tagFilterButton.Click += tagFilterButton_Click;
            projectFilterButton.Click += projectFilterButton_Click;
            fileNodeContextMenu.Opening += fileNodeContextMenu_Opening;
            playToolStripMenuItem.Click += playToolStripMenuItem_Click;
            stopToolStripMenuItem.Click += stopToolStripMenuItem_Click;
            editToolStripMenuItem.Click += editToolStripMenuItem_Click;
            editTagsMenuItem.Click += tagsToolStripMenuItem_Click;
            copyToolStripMenuItem.Click += copyToolStripMenuItem_Click;
            copyToolStripMenuItem1.Click += copyToolStripMenuItem1_Click;
            pasteToolStripMenuItem.Click += pasteToolStripMenuItem_Click;
            deleteToolStripMenuItem.Click += deleteToolStripMenuItem_Click;
        }

        protected override void OnClosed()
        {
            if (m_FileType == FileType.Music)
            {
                Actions.FilesWatcher.Instance.MusicDirChanges -= new EventHandler<EventArgs>(DirChanged);
                Actions.TagChanges.Instance.TagsDBChanged -= new EventHandler<EventArgs>(Instance_TagsDBChanged);
            }
            else
            {
                Actions.FilesWatcher.Instance.SoundDirChanges -= new EventHandler<EventArgs>(DirChanged);
            }
            Ares.Editor.Actions.ElementChanges.Instance.RemoveListener(-1, ElementChanged);
            base.OnClosed();
        }

        void Instance_TagsDBChanged(object sender, EventArgs e)
        {
            if (m_TagsFilter.FilterMode != TagsFilterMode.NoFilter && mUpdateTreeOnTagChange)
            {
                RetrieveFilteredFiles();
                ReFillTree();
            }
            updateInformationPanel();
        }

        public void SetProject(Ares.Data.IProject project)
        {
            if (project == m_Project)
                return;
            m_Project = project;
            // the "used" / "unused" filter and the information panel depend on the project
            if (m_ProjectUseFilter.FilterMode != ProjectUseFilterMode.NoFilter && m_Root != null)
                ReFillTree();
            updateInformationPanel();
        }

        private void  DirChanged(object sender, EventArgs e)
        {
            Ui.InvokeOrPost(ReFillTree);
        } 
        
        FileType m_FileType;

        public override string PersistString
        {
            get { return "FileExplorer_" + (int)m_FileType; }
        }

        private bool m_TreeLocked = false;

        private String m_FilledDirectory;

        private String CurrentDirectory
        {
            get { return m_FileType == FileType.Music ? Ares.Settings.Settings.Instance.MusicDirectory : Ares.Settings.Settings.Instance.SoundDirectory; }
        }

        /// <summary>Fills the tree again if the settings name another directory than the one shown.</summary>
        public void ReFillTreeIfDirectoryChanged()
        {
            if (m_FilledDirectory != CurrentDirectory)
                ReFillTree();
        }

        public void ReFillTree()
        {
            if (m_TreeLocked)
                return;

            Cursor = new Cursor(StandardCursorType.Wait);
            try
            {
                Dictionary<String, bool> states = new Dictionary<string, bool>();
                GetTreeStates(m_Root, states);
                DraggedItem selectedItem = treeView1.SelectedNode != null ? treeView1.SelectedNode.Tag as DraggedItem : null;

                treeView1.Nodes.Clear();
                m_Root = new TreeNode(m_FileType == FileType.Music ? StringResources.Music : StringResources.Sounds);
                m_Root.SelectedImageIndex = m_Root.ImageIndex = 0;
                m_Root.Tag = new DraggedItem { NodeType = DraggedItemType.Directory, ItemType = m_FileType, RelativePath = String.Empty };
                String directory = CurrentDirectory;
                m_FilledDirectory = directory;
                FillTreeNode(m_Root, directory, directory, m_FileType, states, new ModelInfo.FileSearch());
                treeView1.Nodes.Add(m_Root);
                m_Root.Expand();
                treeView1.SelectedNode = (selectedItem != null ? FindNode(m_Root, selectedItem.RelativePath) : null) ?? m_Root;
                if (m_FileType == FileType.Music && m_Parent != null)
                {
                    m_Parent.SetSelectedFiles(GetSelectedFiles());
                }
            }
            finally
            {
                Cursor = Cursor.Default;
            }
        }

        private static TreeNode FindNode(TreeNode node, String relativePath)
        {
            if (node.Tag is DraggedItem item && item.RelativePath == relativePath)
                return node;
            foreach (TreeNode child in node.Nodes)
            {
                TreeNode found = FindNode(child, relativePath);
                if (found != null)
                    return found;
            }
            return null;
        }

        private void GetTreeStates(TreeNode rootNode, Dictionary<String, bool> states)
        {
            if (rootNode == null)
                return;
            if (rootNode.Tag is DraggedItem)
                states[((DraggedItem)rootNode.Tag).RelativePath] = rootNode.IsExpanded;
            foreach (TreeNode child in rootNode.Nodes)
                GetTreeStates(child, states);
        }

        private void FillTreeNode(TreeNode node, String directory, String root, FileType dirType, Dictionary<String, bool> states, Ares.ModelInfo.FileSearch fileSearch)
        {
            try
            {
                String[] subDirs = System.IO.Directory.GetDirectories(directory);
                Array.Sort(subDirs);
                int subLength = directory.EndsWith(new String(System.IO.Path.DirectorySeparatorChar, 1)) ? directory.Length : directory.Length + 1;
                int rootLength = root.EndsWith(new String(System.IO.Path.DirectorySeparatorChar, 1)) ? root.Length : root.Length + 1;
                foreach (String subDir in subDirs)
                {
                    TreeNode subNode = new TreeNode(subDir.Substring(subLength));
                    subNode.ImageIndex = subNode.SelectedImageIndex = 0;
                    String relativeDir = subDir.Substring(rootLength);
                    subNode.Tag = new DraggedItem { NodeType = DraggedItemType.Directory, ItemType = dirType, RelativePath = relativeDir };
                    FillTreeNode(subNode, subDir, root, dirType, states, fileSearch);
                    if (m_TagsFilter.FilterMode == TagsFilterMode.NoFilter || subNode.Nodes.Count > 0)
                    {
                        node.Nodes.Add(subNode);
                        if (states.ContainsKey(relativeDir) && states[relativeDir])
                        {
                            subNode.Expand();
                        }
                    }
                }
                List<string> files = new List<string>();
                files.AddRange(FileSearch.GetFilesInDirectory(dirType, directory, false));
                files.Sort(StringComparer.CurrentCulture);
                foreach (String file in files)
                {
                    String relativeDir = file.Substring(rootLength);
                    if (m_TagsFilter.FilterMode == TagsFilterMode.NormalFilter && !m_FilteredFiles.Contains(relativeDir))
                        continue;
                    else if (m_TagsFilter.FilterMode == TagsFilterMode.UntaggedFiles && m_FilteredFiles.Contains(relativeDir))
                        continue;

                    switch (m_ProjectUseFilter.FilterMode)
                    {
                        case ProjectUseFilterMode.UnusedFilter:
                        case ProjectUseFilterMode.UsedFilter:
                            List<KeyValuePair<Ares.Data.IMode, List<Ares.Data.IModeElement>>> modeElements = fileSearch.GetRootElements(m_Project, relativeDir, 
                                dirType == FileType.Music ? Data.SoundFileType.Music : Data.SoundFileType.SoundEffect);
                            if (m_ProjectUseFilter.FilterMode == ProjectUseFilterMode.UnusedFilter && modeElements.Count > 0) continue;
                            else if (m_ProjectUseFilter.FilterMode == ProjectUseFilterMode.UsedFilter && modeElements.Count == 0) continue;
                            break;
                        case ProjectUseFilterMode.NoFilter:
                        default:
                            break;
                    }

                    TreeNode subNode = new TreeNode(file.Substring(subLength));
                    subNode.ImageIndex = subNode.SelectedImageIndex = (dirType == FileType.Sound ? 1 : 2);
                    subNode.Tag = new DraggedItem { NodeType = DraggedItemType.File, ItemType = dirType, RelativePath = relativeDir };
                    node.Nodes.Add(subNode);
                    if (states.ContainsKey(relativeDir) && states[relativeDir])
                    {
                        subNode.Expand();
                    }
                }
            }
            catch (Exception e)
            {
                TreeNode subNode = new TreeNode(e.Message);
                subNode.SelectedImageIndex = subNode.ImageIndex = 3;
                node.Nodes.Add(subNode);
            }
        }

        TreeNode m_Root;

        private async void treeView1_ItemDrag(object sender, TreeItemDragEventArgs e)
        {
            List<DraggedItem> items = new List<DraggedItem>();
            treeView1.SelectedNodes.ForEach(node => items.Add((DraggedItem)node.Tag));
            FileDragInfo info = new FileDragInfo();
            info.Source = FileSource.LocalFileSystem;
            info.DraggedItems = items;
            info.TagsFilter = m_TagsFilter;
            DataTransfer transfer = new DataTransfer();
            transfer.Add(DataTransferItem.Create(DragAndDrop.FileDragFormat, info));
            // moving can be turned off in the settings, so files aren't moved on disk by accident
            DragDropEffects allowedEffects = DragDropEffects.Copy;
            if (Settings.Settings.Instance.AllowFileMove)
                allowedEffects |= DragDropEffects.Move;
            await DragDrop.DoDragDropAsync(e.PressedArgs, transfer, allowedEffects);
        }

        private void playButton_Click(object sender, RoutedEventArgs e)
        {
            PlaySelectedFile();
        }

        private void PlaySelectedFile()
        {
            TreeNode node = treeView1.SelectedNode;
            DraggedItem item = node.Tag as DraggedItem;
            if (item.ItemType == FileType.Music)
            {
                String player = Ares.Settings.Settings.Instance.ExternalMusicPlayer;
                if (!String.IsNullOrEmpty(player))
                {
                    String basePath = Settings.Settings.Instance.MusicDirectory;
                    String filePath = System.IO.Path.Combine(basePath, item.RelativePath);
                    try
                    {
                        StartProgram(player, filePath);
                    }
                    catch (Exception ex)
                    {
                        MessageBoxes.Show(this, String.Format(StringResources.ExternalPlayerStartFail, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    return;
                }
            }
            m_PlayedElement = Actions.Playing.Instance.PlayFile(item.RelativePath, item.ItemType == FileType.Music, () =>
                {
                    m_PlayedElement = null;
                    stopButton.IsEnabled = false;
                    playButton.IsEnabled = PlayingPossible;
                });
            stopButton.IsEnabled = true;
            playButton.IsEnabled = false;
        }

        private bool PlayingPossible
        {
            get
            {
                if (m_PlayedElement != null) 
                    return false;
                TreeNode node = treeView1.SelectedNode;
                if (node == null)
                    return false;
                DraggedItem item = node.Tag as DraggedItem;
                if (item == null)
                    return false;
                return item.NodeType == DraggedItemType.File;
            }
        }

        private Ares.Data.IElement m_PlayedElement;

        private void stopButton_Click(object sender, RoutedEventArgs e)
        {
            if (m_PlayedElement != null)
            {
                Actions.Playing.Instance.StopElement(m_PlayedElement);
            }
        }

        private void treeView1_AfterSelect(object sender, TreeSelectionEventArgs e)
        {
            playButton.IsEnabled = PlayingPossible;
            updateInformationPanel();
            if (m_FileType == FileType.Music && m_Parent != null)
            {
                m_Parent.SetSelectedFiles(GetSelectedFiles());
            }
        }

        private void treeView1_DoubleClick(object sender, TappedEventArgs e)
        {
            if (treeView1.GetNodeAt(e.GetPosition(treeView1)) == null)
                return;
            DefaultNodeAction();
        }

        private void updateInformationPanel()
        {
            String msg = String.Empty;
            TreeNode node = treeView1.SelectedNode;

            if (node != null)
            {
                DraggedItem item = node.Tag as DraggedItem;
                if (item != null && !String.IsNullOrEmpty(item.RelativePath) && item.NodeType != DraggedItemType.Directory)
                {
                    Ares.Data.SoundFileType soundFileType = (item.ItemType == FileType.Music) ? Ares.Data.SoundFileType.Music : Ares.Data.SoundFileType.SoundEffect;

                    String path = soundFileType == Data.SoundFileType.Music ? Settings.Settings.Instance.MusicDirectory : Settings.Settings.Instance.SoundDirectory;
                    path = System.IO.Path.Combine(path, item.RelativePath);
                    Ares.ModelInfo.AudioFileTags tag = Ares.ModelInfo.AudioFileTags.Read(path, true, true);
                    if (tag != null)
                    {
                        TimeSpan duration = TimeSpan.FromSeconds(tag.Duration);
                        msg = String.Format(StringResources.Length, (DateTime.Today + duration).ToString("HH:mm:ss.fff"));
                    }
                    else
                    {
                        msg = String.Format(StringResources.Length, StringResources.Unknown);
                    }

                    Ares.ModelInfo.FileSearch fileSearch = new ModelInfo.FileSearch();
                    List<KeyValuePair<Ares.Data.IMode, List<Ares.Data.IModeElement>>> modeElements = fileSearch.GetRootElements(m_Project, item.RelativePath, soundFileType);
                    if (modeElements.Count > 0)
                    {
                        StringBuilder builder = new StringBuilder();
                        builder.Append(String.Format(StringResources.SearchElementsTitle, node.Text) + Environment.NewLine);
                        foreach (KeyValuePair<Ares.Data.IMode, List<Ares.Data.IModeElement>> modesData in modeElements)
                        {
                            builder.Append(String.Format(StringResources.ModeIntro, modesData.Key.Title));
                            for (int i = 0; i < modesData.Value.Count; ++i)
                            {
                                builder.Append(modesData.Value[i].Title);
                                builder.Append(i + 1 == modesData.Value.Count ? Environment.NewLine : ", ");
                            }
                        }
                        msg += Environment.NewLine + " " + Environment.NewLine + builder.ToString();
                    }
                    else
                    {
                        msg += Environment.NewLine + " " + Environment.NewLine + String.Format(StringResources.NoElementsFound, node.Text);
                    }

                    if (soundFileType == Data.SoundFileType.Music)
                    {
                        try
                        {
                            int languageId = m_Project != null ? m_Project.TagLanguageId : -1;
                            if (languageId == -1)
                                languageId = Ares.Tags.TagsModule.GetTagsDB().TranslationsInterface.GetIdOfCurrentUILanguage();
                            var tags = Ares.Tags.TagsModule.GetTagsDB().GetReadInterfaceByLanguage(languageId).GetTagsForFile(item.RelativePath);
                            StringBuilder builder = new StringBuilder();
                            int lastCatId = -1;
                            foreach (var tagInfo in tags)
                            {
                                if (tagInfo.CategoryId != lastCatId)
                                {
                                    if (builder.Length > 0)
                                        builder.Append(";");
                                    builder.Append(tagInfo.Category);
                                    builder.Append(": ");
                                    lastCatId = tagInfo.CategoryId;
                                }
                                else
                                {
                                    builder.Append(", ");
                                }
                                builder.Append(tagInfo.Name);
                            }
                            if (tags.Count > 0)
                            {
                                msg += Environment.NewLine + StringResources.Tags + builder.ToString();
                            }
                            else
                            {
                                msg += Environment.NewLine + StringResources.NoTags;
                            }
                        }
                        catch (Ares.Tags.TagsDbException /*ex*/)
                        {
                            // ignore here
                        }
                    }
                }
            }
            informationBox.Text = msg;
        }


        private void DefaultNodeAction()
        {
            if (m_PlayedElement != null)
            {
                Actions.Playing.Instance.StopElement(m_PlayedElement);
            }
            if (PlayingPossible)
            {
                PlaySelectedFile();
            }
        }

        private void refreshButton_Click(object sender, RoutedEventArgs e)
        {
            RetrieveFilteredFiles();
            ReFillTree();
        }

        private void treeView1_KeyDown(object sender, KeyEventArgs e)
        {
            bool control = (e.KeyModifiers & KeyModifiers.Control) != 0;
            if (e.Key == Key.Enter)
            {
                DefaultNodeAction();
                e.Handled = true;
            }
            else if (control && e.Key == Key.C)
            {
                CopyFiles();
                e.Handled = true;
            }
            else if (control && e.Key == Key.X)
            {
                CutFiles();
                e.Handled = true;
            }
            else if (control && e.Key == Key.V)
            {
                PasteFiles();
                e.Handled = true;
            }
        }

        private void playToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            PlaySelectedFile();
        }

        private void stopToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (m_PlayedElement != null)
            {
                Actions.Playing.Instance.StopElement(m_PlayedElement);
            }
        }

        private async void editToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            TreeNode node = treeView1.SelectedNode;
            if (node == null || node.Tag == null)
                return;
            DraggedItem item = (DraggedItem)node.Tag;
            if (item.NodeType != DraggedItemType.File)
                return;
            String editor = Ares.Settings.Settings.Instance.SoundFileEditor;
            if (String.IsNullOrEmpty(editor))
            {
                if (await MessageBoxes.Show(this, StringResources.NoSoundFileEditor, StringResources.Ares, MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    await m_Parent.SetEditor();
                }
                editor = Ares.Settings.Settings.Instance.SoundFileEditor;
            }
            if (!String.IsNullOrEmpty(editor))
            {
                String basePath = item.ItemType == FileType.Music ? Settings.Settings.Instance.MusicDirectory : Settings.Settings.Instance.SoundDirectory;
                String filePath = System.IO.Path.Combine(basePath, item.RelativePath);
                try
                {
                    StartProgram(editor, filePath);
                }
                catch (Exception ex)
                {
                    _ = MessageBoxes.Show(this, String.Format(StringResources.SoundFileEditorStartFail, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private static void StartProgram(String program, String filePath)
        {
            var startInfo = new System.Diagnostics.ProcessStartInfo(program);
            startInfo.ArgumentList.Add(filePath);
            System.Diagnostics.Process.Start(startInfo);
        }

        private async void fileNodeContextMenu_Opening(object sender, CancelEventArgs e)
        {
            stopToolStripMenuItem.IsEnabled = m_PlayedElement != null;
            playToolStripMenuItem.IsEnabled = PlayingPossible;
            editToolStripMenuItem.IsEnabled = m_Parent != null && treeView1.SelectedNode != null && treeView1.SelectedNode.Tag != null &&
                treeView1.SelectedNode.Tag is DraggedItem && ((DraggedItem)treeView1.SelectedNode.Tag).NodeType == DraggedItemType.File;
            bool rootSelected = SelectionContainsLibraryRoot();
            deleteToolStripMenuItem.IsEnabled = !rootSelected;
            copyToolStripMenuItem.IsEnabled = !rootSelected; // "Cut"
            editTagsMenuItem.IsVisible = m_FileType == FileType.Music;
            editTagsMenuItem.IsEnabled = m_FileType == FileType.Music && treeView1.SelectedNodes.Count > 0;
            if (editTagsMenuItem.IsEnabled)
            {
                // Disable if called only on empty directories
                if (GetSelectedFiles().Count == 0)
                    editTagsMenuItem.IsEnabled = false;
            }
            pasteToolStripMenuItem.IsEnabled = false;
            var clipboardFiles = await GetFilesFromClipboard();
            pasteToolStripMenuItem.IsEnabled = clipboardFiles.Files.Count > 0;
        }

        private void searchButton_Click(object sender, RoutedEventArgs e)
        {
            doSearch();
        }

        [Flags]
        private enum SearchTypes
        {
            Children = 0x1,
            Siblings = 0x2
        }

        private void doSearch()
        {
            String text = searchBox.Text;
            TreeNode node = treeView1.SelectedNode;
            if (node == null)
            {
                node = m_Root;
            }
            if (node == null || String.IsNullOrEmpty(text))
                return;
            bool found = Search(node, text, SearchTypes.Children | SearchTypes.Siblings);
            if (!found)
            {
                // end of tree: start again at the beginning
                found = SearchSingleNode(m_Root, text);
            }
            if (!found && node != m_Root)
            {
                found = Search(m_Root, text, SearchTypes.Children);
            }
            if (!found)
            {
                MessageBoxes.Show(this, StringResources.NoFileOrFolderFound, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else if (treeView1.SelectedNode == node)
            {
                MessageBoxes.Show(this, StringResources.NoFurtherFileOrFolderFound, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private bool SearchSingleNode(TreeNode node, String text)
        {
            if (node.Text.IndexOf(text, StringComparison.CurrentCultureIgnoreCase) != -1)
            {
                treeView1.SelectedNode = node;
                return true;
            }
            else
            {
                return false;
            }
        }

        private bool Search(TreeNode node, String text, SearchTypes searchTypes)
        {
            // do not consider the starting node

            // first search children
            if ((searchTypes & SearchTypes.Children) != 0)
            {
                foreach (TreeNode child in node.Nodes)
                {
                    if (SearchSingleNode(child, text))
                    {
                        return true;
                    }
                    else if (Search(child, text, SearchTypes.Children))
                    {
                        return true;
                    }
                }
            }

            if (searchTypes == SearchTypes.Children)
                return false;

            // then search siblings
            TreeNode sibling = GetNextNode(node);
            if (sibling != null)
            {
                if (SearchSingleNode(sibling, text))
                {
                    return true;
                }
                return Search(sibling, text, SearchTypes.Children | SearchTypes.Siblings);
            }

            // last sibling: search parent's siblings
            TreeNode parent = node.Parent;
            if (parent != null)
            {
                // do not check parent node: it's earlier in the order
                return Search(parent, text, SearchTypes.Siblings);
            }
            else
            {
                // end of tree
                return false;
            }
        }

        private static TreeNode GetNextNode(TreeNode node)
        {
            if (node.Parent == null)
                return null;
            int index = node.Index;
            return index + 1 < node.Parent.Nodes.Count ? node.Parent.Nodes[index + 1] : null;
        }

        private void searchBox_KeyPress(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                doSearch();
            }
        }

        private void treeView1_DragEnter(object sender, DragEventArgs e)
        {
            CheckAllowedDrop(e);
        }

        private void CheckAllowedDrop(DragEventArgs e)
        {
            e.DragEffects = GetDropEffect(e);
            if (e.DragEffects == DragDropEffects.Move && IsRefusedMove(e))
                e.DragEffects = DragDropEffects.None;
            e.Handled = true;
            // highlight the folder the files would go to (a drop onto a file goes to its folder)
            TreeNode target = null;
            if (e.DragEffects != DragDropEffects.None)
            {
                target = treeView1.GetNodeAt(e) ?? m_Root;
                if (target != null && target.Tag is DraggedItem item && item.NodeType == DraggedItemType.File && target.Parent != null)
                    target = target.Parent;
            }
            treeView1.DropTargetNode = target;
        }

        /// <summary>
        /// A move that DropFiles would refuse (a library root, or across the music and the sounds directory).
        /// </summary>
        private bool IsRefusedMove(DragEventArgs e)
        {
            List<String> files = GetDroppedLocalFiles(e);
            if (files == null || files.Count == 0)
                return false;
            String targetPath = GetDropTargetPath(treeView1.GetNodeAt(e) ?? m_Root);
            return targetPath == null || ContainsLibraryRoot(files) || IsMoveAcrossLibraries(files, targetPath);
        }

        /// <summary>
        /// The local files of a drop (from the system's file manager or from a File Explorer); null for other drops.
        /// </summary>
        private static List<String> GetDroppedLocalFiles(DragEventArgs e)
        {
            List<String> files = new List<String>();
            IStorageItem[] droppedFiles = e.DataTransfer.TryGetFiles();
            if (droppedFiles != null && droppedFiles.Length > 0)
            {
                foreach (IStorageItem item in droppedFiles)
                {
                    String path = item.TryGetLocalPath();
                    if (!String.IsNullOrEmpty(path))
                        files.Add(path);
                }
                return files;
            }
            FileDragInfo fileDragInfo = e.DataTransfer.TryGetValue(DragAndDrop.FileDragFormat);
            if (fileDragInfo == null || fileDragInfo.Source != FileSource.LocalFileSystem)
                return null;
            if (fileDragInfo.DraggedItems != null)
            {
                foreach (DraggedItem item in fileDragInfo.DraggedItems)
                {
                    String dir = item.ItemType == FileType.Music ? Settings.Settings.Instance.MusicDirectory : Settings.Settings.Instance.SoundDirectory;
                    files.Add(System.IO.Path.Combine(dir, item.RelativePath));
                }
            }
            return files;
        }

        /// <summary>
        /// The existing directory that files dropped on the node go to, or null.
        /// </summary>
        private String GetDropTargetPath(TreeNode targetNode)
        {
            if (targetNode == null || !(targetNode.Tag is DraggedItem))
                return null;
            String targetDir = m_FileType == FileType.Music ? Settings.Settings.Instance.MusicDirectory : Settings.Settings.Instance.SoundDirectory;
            String targetPath = System.IO.Path.Combine(targetDir, ((DraggedItem)targetNode.Tag).RelativePath);
            if (!System.IO.Directory.Exists(targetPath))
            {
                targetPath = System.IO.Directory.GetParent(targetPath).FullName;
            }
            if (!System.IO.Directory.Exists(targetPath))
            {
                return null;
            }
            return targetPath;
        }

        private static DragDropEffects GetDropEffect(DragEventArgs e)
        {
            FileDragInfo dragInfo = e.DataTransfer.TryGetValue(DragAndDrop.FileDragFormat);
            if (e.DataTransfer.Contains(DataFormat.File) || dragInfo != null)
            {
                bool control = (e.KeyModifiers & KeyModifiers.Control) != 0;
                if (control && (e.DragEffects & DragDropEffects.Copy) == DragDropEffects.Copy)
                {
                    return DragDropEffects.Copy;
                }
                else if ((e.DragEffects & DragDropEffects.Move) == DragDropEffects.Move)
                {
                    return DragDropEffects.Move;
                }
                else if (dragInfo != null && dragInfo.Source == FileSource.Online && ((e.DragEffects & DragDropEffects.Copy) == DragDropEffects.Copy))
                {
                    return DragDropEffects.Copy;
                }
            }
            return DragDropEffects.None;
        }

        private void treeView1_DragOver(object sender, DragEventArgs e)
        {
            CheckAllowedDrop(e);
        }

        private void treeView1_DragDrop(object sender, DragEventArgs e)
        {
            DragDropEffects effect = GetDropEffect(e);
            treeView1.DropTargetNode = null;
            e.Handled = true;
            if (effect == DragDropEffects.None)
                return;
            bool move = effect == DragDropEffects.Move;

            bool onlineSource = false;

            List<String> files = GetDroppedLocalFiles(e);
            if (files == null)
            {
                FileDragInfo fileDragInfo = e.DataTransfer.TryGetValue(DragAndDrop.FileDragFormat);
                if (fileDragInfo == null)
                    return;
                onlineSource = true;
            }
            if (move)
            {
                // Ares moves the files itself, later (DropFiles), and may refuse or skip some:
                // the source (e.g. Windows Explorer) must not delete anything.
                e.DragEffects = DragDropEffects.None;
            }

            TreeNode node = treeView1.GetNodeAt(e);
            if (node == null)
                node = m_Root;
            if (onlineSource)
            {
                if (Ares.AudioSource.TargetDirectoryProvider.Current == null)
                {
                    return;
                }
                String targetDir = m_FileType == FileType.Music ? Settings.Settings.Instance.MusicDirectory : Settings.Settings.Instance.SoundDirectory;
                String targetPath = System.IO.Path.Combine(targetDir, ((DraggedItem)node.Tag).RelativePath);
                if (!System.IO.Directory.Exists(targetPath))
                {
                    targetPath = System.IO.Directory.GetParent(targetPath).FullName;
                }
                if (!System.IO.Directory.Exists(targetPath))
                {
                    return;
                }
                Ares.AudioSource.TargetDirectoryProvider.Current.SetBaseTargetDirectory(targetPath);
            }
            else
            {
                // let the drag operation finish first
                Ui.Post(() => DropFiles(files, move, node));
                this.Activate();
            }
        }

        /// <returns>false if nothing is copied or moved</returns>
        private bool DropFiles(List<String> files, bool move, TreeNode targetNode)
        {
            String targetPath = GetDropTargetPath(targetNode);
            if (targetPath == null)
            {
                return false;
            }

            if (move && ContainsLibraryRoot(files))
                return false;

            if (move && IsMoveAcrossLibraries(files, targetPath))
            {
                MessageBoxes.Show(this, StringResources.MoveAcrossLibraries, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            Dictionary<String, object> uniqueElements = GetUniqueParents(files);

            // check whether move is possible (no move of parent into child)
            foreach (String file in uniqueElements.Keys)
            {
                if (targetPath.Equals(file, StringComparison.InvariantCultureIgnoreCase))
                {
                    // special case didn't really move (source == target)
                    return false;
                }
                if (Ares.TagsImport.FileOperations.GetRelativePath(targetPath, file) != null)
                {
                    MessageBoxes.Show(this, StringResources.CopyOrMoveParentIntoChild, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }

            m_TreeLocked = true;
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
            System.Threading.CancellationTokenSource tokenSource = new System.Threading.CancellationTokenSource();
            Ares.CommonGUI.ProgressMonitorBase monitor = new TaskProgressMonitor(this, move ? StringResources.Moving : StringResources.Copying, tokenSource);
            List<Ares.Data.IFileElement> adaptedElements = new List<Ares.Data.IFileElement>();
            var task = Ares.TagsImport.FileOperations.CopyOrMoveAsync(monitor, m_Project, settings.MusicDirectory, settings.SoundDirectory, uniqueElements, move, targetPath, tokenSource.Token, adaptedElements);
            task.ContinueWith( (task2) =>
            {
                monitor.Close();
                try
                {
                    NotifyAdaptedElements(adaptedElements);
                    if (task.Exception != null)
                    {
                        TaskHelpers.HandleTaskException(this, task.Exception, StringResources.FileOpError);
                    }
                }
                finally
                {
                    m_TreeLocked = false;
                    ReFillTree();
                }
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.None, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
            return true;
        }

        /// <summary>
        /// A move changed element paths outside the undo history: the project must be saved.
        /// </summary>
        private void NotifyAdaptedElements(List<Ares.Data.IFileElement> adaptedElements)
        {
            if (adaptedElements.Count == 0)
                return;
            Actions.Actions.Instance.SetChangedNotUndoable();
            foreach (Ares.Data.IFileElement element in adaptedElements)
            {
                Actions.ElementChanges.Instance.ElementChanged(element.Id);
            }
        }

        private Dictionary<String, object> GetUniqueParents(List<String> files)
        {
            // make files unique
            Dictionary<String, object> uniqueElements = new Dictionary<string, object>();
            foreach (String file in files)
            {
                uniqueElements.Add(file, null);
            }
            // remove all files / directories of which a parent directory is already included
            List<String> copy = new List<String>(uniqueElements.Keys);
            foreach (String file in copy)
            {
                System.IO.DirectoryInfo parent = System.IO.Directory.GetParent(file);
                while (parent != null)
                {
                    if (copy.Contains(parent.FullName))
                    {
                        uniqueElements.Remove(file);
                        break;
                    }
                    parent = System.IO.Directory.GetParent(parent.FullName);
                }
            }
            return uniqueElements;
        }

        private class ClipboardFilesList
        {
            public List<String> Files { get; set; }
            public bool FilesAreCut { get; set; }
        }

        /// <summary>Clipboard format for files copied or cut in a file explorer: "cut" or "copy", then one path per line.</summary>
        private static readonly DataFormat<String> FilesListFormat = DataFormat.CreateStringApplicationFormat("Ares.FilesList");

        private async Task SetFilesToClipboard(ClipboardFilesList filesList)
        {
            IClipboard clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard == null)
                return;
            StringBuilder builder = new StringBuilder();
            builder.Append(filesList.FilesAreCut ? "cut" : "copy");
            foreach (String file in filesList.Files)
            {
                builder.Append('\n');
                builder.Append(file);
            }
            DataTransfer data = new DataTransfer();
            data.Add(DataTransferItem.Create(FilesListFormat, builder.ToString()));
            data.Add(DataTransferItem.Create(DataFormat.Text, String.Join(Environment.NewLine, filesList.Files)));
            await clipboard.SetDataAsync(data);
        }

        /// <summary>Files from a file explorer, or files copied in the system's file manager.</summary>
        private async Task<ClipboardFilesList> GetFilesFromClipboard()
        {
            ClipboardFilesList result = new ClipboardFilesList { Files = new List<String>(), FilesAreCut = false };
            IClipboard clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard == null)
                return result;
            try
            {
                using (var data = await clipboard.TryGetDataAsync())
                {
                    if (data == null)
                        return result;
                    String filesList = await data.TryGetValueAsync(FilesListFormat);
                    if (!String.IsNullOrEmpty(filesList))
                    {
                        String[] lines = filesList.Split('\n');
                        result.FilesAreCut = lines[0] == "cut";
                        result.Files.AddRange(lines.Skip(1).Where(line => line.Length > 0));
                        return result;
                    }
                    IStorageItem[] files = await data.TryGetFilesAsync();
                    if (files != null)
                    {
                        foreach (IStorageItem file in files)
                        {
                            String path = file.TryGetLocalPath();
                            if (!String.IsNullOrEmpty(path))
                                result.Files.Add(path);
                        }
                    }
                }
            }
            catch (Exception)
            {
                // clipboard content not readable
            }
            return result;
        }

        private void deleteToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            DeleteFiles();
        }

        private void AddFilesToList(List<String> files, String directory)
        {
            System.IO.DirectoryInfo info = new System.IO.DirectoryInfo(directory);
            foreach (System.IO.DirectoryInfo subDir in info.GetDirectories())
            {
                AddFilesToList(files, subDir.FullName);
            }
            foreach (System.IO.FileInfo file in info.GetFiles())
            {
                files.Add(file.FullName);
            }
        }

        private async void DeleteFiles()
        {
            List<String> files = GetFilesForClipboard();
            if (ContainsLibraryRoot(files))
                return;
            if (await MessageBoxes.Show(this, StringResources.ReallyDelete, StringResources.Ares, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                Dictionary<String, object> uniqueParents = GetUniqueParents(files);
                List<String> deletedFiles = new List<string>();
                Exception deleteError = null;
                try
                {
                    foreach (String file in uniqueParents.Keys)
                    {
                        if (System.IO.Directory.Exists(file))
                        {
                            AddFilesToList(deletedFiles, file);
                            System.IO.Directory.Delete(file, true);
                        }
                        else if (System.IO.File.Exists(file))
                        {
                            deletedFiles.Add(file);
                            System.IO.File.Delete(file);
                        }
                    }
                }
                catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException)
                {
                    deleteError = ex;
                }
                try
                {
                    // also if a deletion failed: the files that are gone lose their tags
                    String basePath = Ares.Settings.Settings.Instance.MusicDirectory;
                    List<string> adaptedFiles = new List<string>();
                    foreach (string file in deletedFiles)
                    {
                        String relativePath = Ares.TagsImport.FileOperations.GetRelativePath(file, basePath);
                        if (relativePath != null && !System.IO.File.Exists(file))
                            adaptedFiles.Add(relativePath);
                    }
                    if (adaptedFiles.Count > 0)
                    {
                        Ares.Tags.TagsModule.GetTagsDB().WriteInterface.RemoveFiles(adaptedFiles);
                    }
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    _ = MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                if (deleteError != null)
                {
                    _ = MessageBoxes.Show(this, String.Format(StringResources.DeleteError, deleteError.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                treeView1.SelectedNode = m_Root;
            }
        }

        private void copyToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            CutFiles();
        }

        private async void CutFiles()
        {
            ClipboardFilesList filesList = new ClipboardFilesList();
            filesList.Files = GetFilesForClipboard();
            if (ContainsLibraryRoot(filesList.Files))
                return;
            filesList.FilesAreCut = true;
            await SetFilesToClipboard(filesList);
        }

        private void copyToolStripMenuItem1_Click(object sender, RoutedEventArgs e)
        {
            CopyFiles();
        }

        private async void CopyFiles()
        {
            ClipboardFilesList filesList = new ClipboardFilesList();
            filesList.Files = GetFilesForClipboard();
            filesList.FilesAreCut = false;
            await SetFilesToClipboard(filesList);
        }

        private bool SelectionContainsLibraryRoot()
        {
            return ContainsLibraryRoot(GetFilesForClipboard());
        }

        private static bool IsMoveAcrossLibraries(List<String> files, String targetPath)
        {
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
            return Ares.TagsImport.FileOperations.IsMoveAcrossLibraries(files, targetPath, settings.MusicDirectory, settings.SoundDirectory);
        }

        private static bool ContainsLibraryRoot(List<String> files)
        {
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
            return Ares.TagsImport.FileOperations.ContainsLibraryRoot(files, settings.MusicDirectory, settings.SoundDirectory);
        }

        private List<String> GetFilesForClipboard()
        {
            List<String> items = new List<String>();
            String basePath = m_FileType == FileType.Sound ? Ares.Settings.Settings.Instance.SoundDirectory : Ares.Settings.Settings.Instance.MusicDirectory;
            treeView1.SelectedNodes.ForEach(node =>
            {
                if (node.Tag is DraggedItem) // error nodes have no tag
                    items.Add(System.IO.Path.Combine(basePath, ((DraggedItem)node.Tag).RelativePath));
            });
            return items;
        }

        private List<String> GetSelectedFiles()
        {
            List<String> files = new List<string>();
            HashSet<string> foundFiles = new HashSet<string>();
            foreach (TreeNode node in treeView1.SelectedNodes)
            {
                AddFilesOfNode(node, foundFiles);
            }
            files.AddRange(foundFiles);
            return files;
        }

        private void AddFilesOfNode(TreeNode node, HashSet<String> foundFiles)
        {
            if (node.Tag is DraggedItem)
            {
                DraggedItem item = (DraggedItem)node.Tag;
                switch (item.NodeType)
                {
                    case DraggedItemType.Directory:
                        {
                            foreach (TreeNode subNode in node.Nodes)
                            {
                                AddFilesOfNode(subNode, foundFiles);
                            }
                        }
                        break;
                    case DraggedItemType.File:
                        foundFiles.Add(item.RelativePath);
                        break;
                    default:
                        break;
                }
            }
        }

        private void pasteToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            PasteFiles();
        }

        private async void PasteFiles()
        {
            ClipboardFilesList filesList = await GetFilesFromClipboard();
            TreeNode target = treeView1.SelectedNode ?? m_Root;
            if (filesList.Files.Count > 0 && target != null)
            {
                if (DropFiles(filesList.Files, filesList.FilesAreCut, target) && filesList.FilesAreCut)
                {
                    // the files are moved: a second paste would try to move them again
                    IClipboard clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
                    if (clipboard != null)
                        await clipboard.ClearAsync();
                }
            }
        }

        private void showInfoButton_Click(object sender, RoutedEventArgs e)
        {
            bool show = showInfoButton.IsChecked == true;
            infoPanel.IsVisible = show;
            infoSplitter.IsVisible = show;
            splitContainer1.RowDefinitions[2].Height = show ? new Avalonia.Controls.GridLength(180) : new Avalonia.Controls.GridLength(0);
        }

        private void tagsToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            SetTags();
        }

        private void SetTags()
        {
            List<String> files = GetSelectedFiles();
            m_Parent?.ShowFileTagsEditor(files);
        }

        private HashSet<String> m_FilteredFiles = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
        private TagsFilter m_TagsFilter = new TagsFilter();
        private ProjectUseFilter m_ProjectUseFilter = new ProjectUseFilter();

        private void RetrieveFilteredFiles()
        {
            try
            {
                int languageId = m_Project != null ? m_Project.TagLanguageId : -1;
                if (languageId == -1)
                    languageId = Ares.Tags.TagsModule.GetTagsDB().TranslationsInterface.GetIdOfCurrentUILanguage();
                var dbRead = Ares.Tags.TagsModule.GetTagsDB().ReadInterface;
                IList<String> files;
                switch (m_TagsFilter.FilterMode)
                {
                    case TagsFilterMode.NormalFilter:
                        {
                            switch (m_TagsFilter.TagCategoryCombination)
                            {
                                case Data.TagCategoryCombination.UseOneTagOfEachCategory:
                                    files = dbRead.GetAllFilesWithAnyTagInEachCategory(m_TagsFilter.TagsByCategories);
                                    break;
                                case Data.TagCategoryCombination.UseAnyTag:
                                    {
                                        HashSet<int> allTags = new HashSet<int>();
                                        foreach (var entry in m_TagsFilter.TagsByCategories)
                                        {
                                            allTags.UnionWith(entry.Value);
                                        }
                                        files = dbRead.GetAllFilesWithAnyTag(allTags);
                                    }
                                    break;
                                case Data.TagCategoryCombination.UseAllTags:
                                default:
                                    {
                                        HashSet<int> allTags = new HashSet<int>();
                                        foreach (var entry in m_TagsFilter.TagsByCategories)
                                        {
                                            allTags.UnionWith(entry.Value);
                                        }
                                        files = dbRead.GetAllFilesWithAllTags(allTags);
                                    }
                                    break;
                            }
                        }
                        break;
                    case TagsFilterMode.UntaggedFiles:
                        files = dbRead.GetAllFilesWithAnyTag();
                        break;
                    case TagsFilterMode.NoFilter:
                    default:
                        files = null;
                        break;
                }
                m_FilteredFiles.Clear();
                if (files != null)
                {
                    m_FilteredFiles.UnionWith(files);
                }
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool mUpdateTreeOnTagChange = true;

        private async void tagFilterButton_Click(object sender, RoutedEventArgs e)
        {
            Dialogs.TagFilterDialog dialog = new Dialogs.TagFilterDialog();
            int languageId = m_Project != null ? m_Project.TagLanguageId : -1;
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
            dialog.LanguageId = languageId;
            dialog.TagCategoryCombination = m_TagsFilter.TagCategoryCombination;
            dialog.TagsByCategory = m_TagsFilter.TagsByCategories;
            dialog.FilterMode = m_TagsFilter.FilterMode != TagsFilterMode.NoFilter ? m_TagsFilter.FilterMode : TagsFilterMode.NormalFilter;
            dialog.AutoUpdateTree = mUpdateTreeOnTagChange;
            bool accepted = await dialog.ShowModal(this) == DialogResult.OK;
            tagFilterButton.IsChecked = m_TagsFilter.FilterMode != TagsFilterMode.NoFilter;
            if (accepted)
            {
                Actions.ProjectTagLanguage.Set(m_Project, dialog.LanguageId);
                m_TagsFilter.TagCategoryCombination = dialog.TagCategoryCombination;
                m_TagsFilter.TagsByCategories = dialog.TagsByCategory;
                m_TagsFilter.FilterMode = dialog.FilterMode;
                if (m_TagsFilter.FilterMode == TagsFilterMode.NormalFilter && m_TagsFilter.TagsByCategories.Count == 0)
                    m_TagsFilter.FilterMode = TagsFilterMode.NoFilter;
                tagFilterButton.IsChecked = m_TagsFilter.FilterMode != TagsFilterMode.NoFilter;
                mUpdateTreeOnTagChange = dialog.AutoUpdateTree;
                if (m_TagsFilter.FilterMode != TagsFilterMode.NoFilter)
                {
                    RetrieveFilteredFiles();
                }
                ReFillTree();
            }
        }

        private void tagButton_Click(object sender, RoutedEventArgs e)
        {
            SetTags();
        }

        private async void projectFilterButton_Click(object sender, RoutedEventArgs e)
        {
            Dialogs.ProjectFilterDialog dialog = new Dialogs.ProjectFilterDialog();
            dialog.AutoUpdateTree = m_ProjectUseFilter.AutoUpdate;
            dialog.FilterMode = m_ProjectUseFilter.FilterMode;
            bool accepted = await dialog.ShowModal(this) == DialogResult.OK;
            projectFilterButton.IsChecked = m_ProjectUseFilter.FilterMode != ProjectUseFilterMode.NoFilter;
            if (accepted)
            {
                m_ProjectUseFilter.FilterMode = dialog.FilterMode;
                m_ProjectUseFilter.AutoUpdate = dialog.AutoUpdateTree;
                projectFilterButton.IsChecked = m_ProjectUseFilter.FilterMode != ProjectUseFilterMode.NoFilter;
                ReFillTree();
            }
        }
    }

    public enum DraggedItemType
    {
        Directory, File
    }

    public enum FileType
    {
        Music, Sound
    }

    public class DraggedItem
    {
        public DraggedItemType NodeType { get; set; }
        public FileType ItemType { get; set; }
        public String RelativePath { get; set; }
        public String Title { get; set; }
    }

    public enum TagsFilterMode
    {
        NormalFilter,
        UntaggedFiles,
        NoFilter
    }

    public class TagsFilter
    {
        public TagsFilterMode FilterMode { get; set; }
        public Ares.Data.TagCategoryCombination TagCategoryCombination { get; set; }
        public Dictionary<int, HashSet<int>> TagsByCategories { get { return mTagsByCategories; } set { mTagsByCategories = value; } }

        private Dictionary<int, HashSet<int>> mTagsByCategories = new Dictionary<int, HashSet<int>>();

        public TagsFilter()
        {
            FilterMode = TagsFilterMode.NoFilter;
            TagCategoryCombination = Data.TagCategoryCombination.UseAnyTag;
        }
    }

    public enum ProjectUseFilterMode
    {
        NoFilter,
        UsedFilter,
        UnusedFilter
    }

    public class ProjectUseFilter
    {
        public ProjectUseFilterMode FilterMode { get; set; }
        public bool AutoUpdate { get; set; }

        public ProjectUseFilter()
        {
            FilterMode = ProjectUseFilterMode.NoFilter;
            AutoUpdate = false;
        }
    }

    public enum FileSource
    {
        Online,
        LocalFileSystem
    }

    public class FileDragInfo
    {
        public FileSource Source;
        public List<DraggedItem> DraggedItems { get; set; }
        public TagsFilter TagsFilter { get; set; }
    }

    public static class FileSearch
    {
        private static String[] GetPatterns(FileType dirType)
        {
            if (dirType == FileType.Music)
                return new String[] { "*.wav", "*.mp3", "*.m4a", "*.ogg", "*.opus", "*.pls", "*.m3u", "*.m3u8", "*.flac" };
            else
                return new String[] { "*.wav", "*.mp3", "*.m4a", "*.ogg", "*.opus", "*.flac" };
        }

        private static readonly System.IO.EnumerationOptions sCaseInsensitive = new System.IO.EnumerationOptions { MatchCasing = System.IO.MatchCasing.CaseInsensitive };

        /// <summary>Whether the file has one of the types the library shows.</summary>
        public static bool HasSupportedExtension(FileType dirType, String file)
        {
            foreach (String pattern in GetPatterns(dirType))
            {
                if (file.EndsWith(pattern.Substring(1), StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public static IEnumerable<string> GetFilesInDirectory(FileType dirType, String directory, bool descendToSubDirs)
        {
            String[] patterns = GetPatterns(dirType);
            foreach (String pattern in patterns)
            {
                String ending = pattern.Substring(2); // necessary because searching for *.wav also returns xy.wav_old etc.
                foreach (String file in System.IO.Directory.GetFiles(directory, pattern, sCaseInsensitive))
                {
                    if (file.EndsWith(ending, StringComparison.CurrentCultureIgnoreCase))
                    {
                        yield return file;
                    }
                }
            }
            if (descendToSubDirs)
            {
                foreach (String subDir in System.IO.Directory.GetDirectories(directory))
                {
                    foreach (String file in GetFilesInDirectory(dirType, subDir, true))
                    {
                        yield return file;
                    }
                }
            }
        }
    }

    public interface IFileExplorerParent
    {
        Task SetEditor();
        void ShowFileTagsEditor(IList<String> selectedFiles);
        void SetSelectedFiles(IList<String> selectedFiles);
    }
}
