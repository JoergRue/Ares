/*
 Copyright (c) 2015 [Joerg Ruedenauer]
 Copyright (c) 2016 [Martin Ried]
 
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

using Ares.AudioSource;
using Ares.Data;
using Ares.Editor.Plugins;
using Ares.ModelInfo;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Ares.CommonGUI;

namespace Ares.Editor.AudioSourceSearch
{
    /// <summary>
    /// This window/form allows the user to search for audio (Music, Sounds, complete Mode Elements) in various online sources (IAudioSource).
    /// The search results are displayed in a list an can be dragged into either the file-list containers or the project structure,
    /// depending on the type of the result.
    /// 
    /// A note on downlading the actual audio files:
    /// The target path for each audio file to be downloaded is determined when the drag & drop operation is started.
    /// The actual download only occurs when (and if) the drag & drop operation completes.
    /// 
    /// TODO: Possibly add additional preview functionality so that any ISearchResult can be previewed. How?
    ///       - extend CanPlaySelectedElement() to allow preview for all ISearchResults
    ///       - extend PlaySelectedElement() to temporarily download required files for ISearchResults which don't have
    ///         specific preview implementations (streaming / URLs)
    ///       - possibly extend DeployFile(...) to re-use the temporary copy downloaded for previewing (if one exists)
    /// 
    /// </summary>

    partial class AudioSourceSearchWindow : DockContent
    {
        #region Static ImageList for icons

        private static readonly List<IImage> sImageList = new List<IImage>
        {
            // Image Index 0: ModeElement
            ImageResources.ModeElement,
            // Image Index 1: Sound
            ImageResources.SoundFile,
            // Image Index 2: Music
            ImageResources.MusicFile,
        };

        public static IImage GetImage(int index)
        {
            return sImageList[index];
        }

        // Image indices in the ListView ImageList
        public static int IMAGE_INDEX_MODE_ELEMENT = 0;
        public static int IMAGE_INDEX_SOUND = 1;
        public static int IMAGE_INDEX_MUSIC = 2;

        #endregion

        /// <summary>
        /// Default page size for retrieving IAudioSource search results.
        /// </summary>
        private int m_searchPageSize = 50;
        private int m_searchPageIndex = 0;
        private string m_searchQuery = null;
        private string m_searchId = String.Empty;

        private PluginManager m_PluginManager;
        private ICollection<IAudioSource> m_AudioSources;
        private Ares.Data.IProject m_Project;
        private IAudioSource m_selectedAudioSource = null;
        private IElement m_PlayedElement;

        public AudioSourceSearchWindow()
            : this(null)
        {
        }

        public AudioSourceSearchWindow(PluginManager pluginManager)
        {
            // Find the audio sources
            this.m_PluginManager = pluginManager;
            this.m_AudioSources = m_PluginManager != null ? m_PluginManager.GetPluginInstances<IAudioSource>() : new List<IAudioSource>();

            // Initialize the component
            InitializeComponent();
            HideOnClose = true;
            ShowHint = DockState.DockRight;
            WireEvents();

            // Populate the audio sources combo box
            foreach (IAudioSource audioSource in this.m_AudioSources)
            {
                this.audioSourceComboBox.Items.Add(audioSource.Name);
            }
            // Initially selected the first available audio source
            if (this.m_AudioSources.Count > 0)
            {
                this.m_selectedAudioSource = m_AudioSources.ElementAt(0);
                this.audioSourceComboBox.SelectedIndex = 0;
            }
            else
            {
                // no plugin found
                searchBox.IsEnabled = false;
                searchButton.IsEnabled = false;
                audioSourceComboBox.IsEnabled = false;
            }

            // Setup window title
            this.Text = String.Format(StringResources.AudioSourceSearchTitle);

            // Define the page size
            this.m_searchPageSize = 100;

            // Set up a listener for when project model elements change
            Ares.Editor.Actions.ElementChanges.Instance.AddListener(-1, ElementChanged);

            // Initialize the buttons & info panel state
            this.UpdateButtonsForSelection();
            this.UpdateInformationPanel();
            this.UpdatePagingControls(0, 0, null);
        }

        public override String PersistString
        {
            get { return "AudioSourceSearch"; }
        }

        private void WireEvents()
        {
            prevPageButton.Click += prevPageButton_Click;
            nextPageButton.Click += nextPageButton_Click;
            resultsListView.SelectionChanged += resultsListView_SelectedIndexChanged;
            resultsListView.DoubleTapped += resultsListView_DoubleClick;
            resultsListView.AddHandler(PointerPressedEvent, resultsListView_PointerPressed, Avalonia.Interactivity.RoutingStrategies.Tunnel, true);
            resultsListView.AddHandler(PointerMovedEvent, resultsListView_PointerMoved, Avalonia.Interactivity.RoutingStrategies.Tunnel, true);
            playToolStripMenuItem.Click += playToolStripMenuItem_Click;
            stopToolStripMenuItem.Click += stopToolStripMenuItem_Click;
            downloadMenuItem.Click += downloadMenuItem_Click;
            downloadToMenuItem.Click += downloadToMenuItem_Click;
            searchSimilarItem.Click += searchSimilarItem_Click;
            playButton.Click += playButton_Click;
            stopButton.Click += stopButton_Click;
            audioSourceComboBox.SelectionChanged += audioSourceComboBox_SelectedIndexChanged;
            searchBox.KeyDown += searchBox_KeyPress;
            searchButton.Click += searchButton_Click;
        }

        protected override void OnClosed()
        {
            Ares.Editor.Actions.ElementChanges.Instance.RemoveListener(-1, ElementChanged);
            base.OnClosed();
        }

        #region Search 

        /// <summary>
        /// Execute a search with the query given in the UI (searchBox), retrieving the first result page with the default
        /// (m_searchPageSize) page size.
        /// </summary>
        public void SearchWithUiQueryAsync()
        {
            if (m_selectedAudioSource == null)
                return;
            // Read the search query from the UI
            string query = this.searchBox.Text;

            // Reset to the first page of search results
            m_searchPageIndex = 0;

            // Run a search for the now current parameters
            SearchAsync(query, String.Empty, m_searchPageIndex, m_searchPageSize);
        }

        private void SearchSimilarAsync()
        {
            String id = GetSelectedItems().First().SearchResult.Id;
            SearchAsync(String.Empty, id, m_searchPageIndex, m_searchPageSize);
        }

        /// <summary>
        /// Execute a search with the given parameters (search query, page number, page size)
        /// The results will either be passed to ProcessSearchResults.
        /// </summary>
        /// <param name="query"></param>
        /// <param name="pageIndex"></param>
        /// <param name="pageSize"></param>
        /// <returns></returns>
        public Task<IEnumerable<ISearchResult>> SearchAsync(string query, string id, int pageIndex, int pageSize)
        {
            TaskProgressMonitor baseMonitor = new TaskProgressMonitor(this, StringResources.SearchingForAudio, new CancellationTokenSource());
            IAbsoluteProgressMonitor absoluteMonitor = new AbsoluteProgressMonitor(baseMonitor, 1, StringResources.SearchingForAudio);

            int? totalNumberOfResults = null;

            Task<IEnumerable<ISearchResult>> task = Task.Factory.StartNew(() =>
            {
                absoluteMonitor.SetIndeterminate();

                // Ask the AudioSource for (async) search results
                try {
                    if (!String.IsNullOrEmpty(query))
                    {
                        Task<IEnumerable<ISearchResult>> searchSubtask = this.m_selectedAudioSource.Search(query, pageSize, pageIndex, absoluteMonitor, out totalNumberOfResults);

                        return searchSubtask.Result;
                    }
                    else if (!String.IsNullOrEmpty(id))
                    {
                        var searchSubtask = this.m_selectedAudioSource.SearchSimilar(id, pageSize, pageIndex, absoluteMonitor, out totalNumberOfResults);
                        return searchSubtask.Result;
                    }
                    else
                    {
                        return Enumerable.Empty<ISearchResult>();
                    }
                } catch (OperationCanceledException) {
                    this.m_searchQuery = String.Empty;
                    this.m_searchId = String.Empty;
                    //this.searchBox.Text = this.m_searchQuery;
                    this.m_searchPageIndex = 0;
                    this.m_searchPageSize = pageSize;

                    return Enumerable.Empty<ISearchResult>();
                }
            });            

            // What to do when the search fails
            task.ContinueWith((t) =>
            {
                // Close the progress monitor
                baseMonitor.Close();

                // If an actual exception occurred (which should be the case)...
                if (t.Exception != null)
                {
                    // ... show an error popup
                    TaskHelpers.HandleTaskException(this, t.Exception, StringResources.SearchError);
                }

                this.m_searchQuery = String.Empty;
                this.m_searchId = String.Empty;
                //this.searchBox.Text = this.m_searchQuery;
                this.m_searchPageIndex = 0;
                this.m_searchPageSize = pageSize;
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());

            // What to do when the search completes
            return task.ContinueWith((t) =>
            {
                // Close the progress monitor
                baseMonitor.Close();

                // Retrieve the results
                IEnumerable<ISearchResult> results = task.Result;
                
                // Process the results
                ProcessSearchResults(results, query, pageIndex, pageSize, totalNumberOfResults);

                this.m_searchQuery = query;
                this.m_searchId = id;
                //this.searchBox.Text = this.m_searchQuery;
                this.m_searchPageIndex = pageIndex;
                this.m_searchPageSize = pageSize;

                return results;
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.NotOnFaulted, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
        }

        /// <summary>
        /// Process search results.
        /// </summary>
        /// <param name="results"></param>
        private void ProcessSearchResults(IEnumerable<ISearchResult> results, string query, int pageIndex, int pageSize, int? totalNumberOfResults)
        {
            // Wrap all search results into SearchResultListItems for the UI results list
            this.resultsListView.ItemsSource = results.Select(result => new SearchResultListItem(result)).ToList();

            UpdatePagingControls(pageIndex, pageSize, totalNumberOfResults);
        }

        /// <summary>
        /// Update the paging controls: current page number, total number of pages, previous/next page buttons
        /// </summary>
        /// <param name="pageIndex"></param>
        /// <param name="pageSize"></param>
        /// <param name="totalNumberOfResults"></param>
        private void UpdatePagingControls(int pageIndex, int pageSize, int? totalNumberOfResults)
        {
            // the information panel is shown only when there are results
            infoPanel.IsVisible = totalNumberOfResults.HasValue;
            infoSplitter.IsVisible = totalNumberOfResults.HasValue;

            int? totalNumberOfPages = (int?)null;
            if (totalNumberOfResults.HasValue) {
                totalNumberOfPages = (int)Math.Ceiling((decimal)totalNumberOfResults.Value / (decimal)pageSize);
            }

            nextPageButton.IsEnabled = totalNumberOfPages == null || (pageIndex + 1) < totalNumberOfPages;
            prevPageButton.IsEnabled = pageIndex > 0;
            pageLabel.Text = (pageIndex + 1) + " / " + (totalNumberOfPages.HasValue ? totalNumberOfPages.Value.ToString() : "?");
        }

#endregion

        #region Drag & Drop of search results into the project

        /// <summary>
        /// Start a drag&drop operation for the items currently selected in the results list
        /// </summary>
        private async void StartDragSelectedResults(PointerPressedEventArgs pressedArgs)
        {
            // Make sure there actually is a selection
            if (resultsListView.SelectedItems.Count < 1)
            {
                // No item selecte, don't drag
                return;
            }

            IEnumerable<SearchResultListItem> selectedItems = GetSelectedItems();

            AresTargetDirectoryProvider targetDirectoryProvider = new AresTargetDirectoryProvider(m_selectedAudioSource, String.Empty);
            TargetDirectoryProvider.Current = targetDirectoryProvider;
            AudioSearchResultType overallItemAudioType;
            try
            {
                overallItemAudioType = FindAndVerifySelectedAudioType(selectedItems);
            }
            catch (InvalidOperationException ex)
            {
                TargetDirectoryProvider.Current = null;
                await MessageBoxes.Show(this, ex.Message, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Decide depending on the overall AudioType of the selected items
            DragDropEffects dragDropResult = DragDropEffects.None;
            List<string> stubFiles = null;
            switch (overallItemAudioType)
            {
                // If the dragged items are Music or Sound files
                case AudioSearchResultType.MusicFile:
                case AudioSearchResultType.SoundFile:
                    IEnumerable<IFileSearchResult> selectedFileResults = 
                        selectedItems
                        // Extract the IFileSearchResult from the SearchResultListItem
                        .Select(item => item.SearchResult as IFileSearchResult)
                        // Filter out null/incompatible search results
                        .Where(result => result != null);

                    BeforeStartDrag(selectedFileResults, targetDirectoryProvider, out stubFiles);
                    dragDropResult = await StartDragFileSearchResults(pressedArgs, selectedFileResults, overallItemAudioType, targetDirectoryProvider);

                    if (dragDropResult == DragDropEffects.Copy)
                    {
                        AfterCompleteDrag(selectedFileResults, targetDirectoryProvider);
                    }
                    else
                    {
                        AfterCancelDrag(selectedFileResults, targetDirectoryProvider, stubFiles);
                    }
                    TargetDirectoryProvider.Current = null;
                    return;
                // If the dragged items are ModeElements
                case AudioSearchResultType.ModeElement:
                    IEnumerable<IModeElementSearchResult> selectedModeElementResults =
                        selectedItems
                        // Extract the IModeElementSearchResult from the SearchResultListItem
                        .Select(item => item.SearchResult as IModeElementSearchResult)
                        // Filter out null/incompatible search results
                        .Where(result => result != null);

                    BeforeStartDrag(selectedModeElementResults, targetDirectoryProvider, out stubFiles);
                    dragDropResult = await StartDragModeElementSearchResults(pressedArgs, selectedModeElementResults, targetDirectoryProvider);

                    if (dragDropResult == DragDropEffects.Move)
                    {
                        AfterCompleteDrag(selectedModeElementResults, targetDirectoryProvider);
                    }
                    else
                    {
                        AfterCancelDrag(selectedModeElementResults, targetDirectoryProvider, stubFiles);
                    }
                    TargetDirectoryProvider.Current = null;
                    return;
            }
        }

        /// <summary>
        /// Determine the AudioSearchResultType of the given selected items.
        /// The first item's AudioSearchResultType is assumed to apply to all items, but
        /// this is verified and an InvalidOperationException is thrown if any item in the 
        /// list has a different AudioSearchResultType than the first one.
        /// </summary>
        /// <param name="selectedItems"></param>
        /// <returns></returns>
        private static AudioSearchResultType FindAndVerifySelectedAudioType(IEnumerable<SearchResultListItem> selectedItems)
        {
            // Determine the overall AudioType from the first selected item
            SearchResultListItem firstItem = selectedItems.First();
            AudioSearchResultType overallItemAudioType = firstItem.ItemAudioType;

            // Make sure all other items' AudioTypes are compatible (the same)
            foreach (SearchResultListItem item in selectedItems)
            {
                if (item.ItemAudioType != overallItemAudioType)
                {
                    // Show a message to the user that he should only select items of the same type?
                    throw new InvalidOperationException(StringResources.PleaseSelectOnlyEntriesOfTheSameType);
                }
            }

            return overallItemAudioType;
        }

        /// <summary>
        /// Start a drag&drop operation with the given IModelElementSearchResults
        /// </summary>
        /// <param name="selectedItems"></param>
        /// <returns></returns>
        private Task<DragDropEffects> StartDragModeElementSearchResults(PointerPressedEventArgs pressedArgs, IEnumerable<IModeElementSearchResult> searchResults, AresTargetDirectoryProvider targetDirectoryProvider)
        {
            List<IXmlWritable> draggedItems = new List<IXmlWritable>();

            foreach (IModeElementSearchResult modeElementSearchResult in searchResults)
            {
                // Get the ModeElement definition
                draggedItems.Add(modeElementSearchResult.GetModeElementDefinition(targetDirectoryProvider));
            }

            // Start a drag & drop operation for those project elements
            StringBuilder serializedForm = new StringBuilder();
            Data.DataModule.ProjectManager.ExportElements(draggedItems, serializedForm);
            ProjectExplorer.ClipboardElements cpElements = new ProjectExplorer.ClipboardElements() { SerializedForm = serializedForm.ToString() };
            DataTransfer transfer = new DataTransfer();
            transfer.Add(DataTransferItem.Create(ProjectExplorer.ElementsDragFormat, cpElements));
            return DragDrop.DoDragDropAsync(pressedArgs, transfer, DragDropEffects.Move);
        }

        /// <summary>
        /// Start a drag&drop operation with the given IFileSearchResults 
        /// </summary>
        /// <param name="searchResults"></param>
        /// <param name="overallItemAudioType"></param>
        /// <returns></returns>
        private Task<DragDropEffects> StartDragFileSearchResults(PointerPressedEventArgs pressedArgs, IEnumerable<IFileSearchResult> searchResults, AudioSearchResultType overallItemAudioType, AresTargetDirectoryProvider targetDirectoryProvider)
        {
            List<DraggedItem> draggedFiles = new List<DraggedItem>();

            foreach (IFileSearchResult fileSearchResult in searchResults)
            {
                // Create a new DraggedItem (dragged file/folder)
                DraggedItem draggedFile = new DraggedItem();

                // Set item & node type for the file
                draggedFile.ItemType = overallItemAudioType == AudioSearchResultType.MusicFile ? FileType.Music : FileType.Sound;
                draggedFile.NodeType = DraggedItemType.File;

                // Determine the relative path where the downloaded file will be placed
                string relativeDownloadPath = targetDirectoryProvider.GetFolderWithinLibrary(fileSearchResult);
                draggedFile.RelativePath = System.IO.Path.Combine(relativeDownloadPath, fileSearchResult.Filename);
                draggedFile.Title = fileSearchResult.Title;
                draggedFiles.Add(draggedFile);
            }

            // Start a file/folder drag & drop operation for those files
            FileDragInfo info = new FileDragInfo();
            info.Source = FileSource.Online;
            info.DraggedItems = draggedFiles;
            info.TagsFilter = new TagsFilter();
            DataTransfer transfer = new DataTransfer();
            transfer.Add(DataTransferItem.Create(DragAndDrop.FileDragFormat, info));
            return DragDrop.DoDragDropAsync(pressedArgs, transfer, DragDropEffects.Copy);
        }

        public void BeforeStartDrag(IEnumerable<ISearchResult> selectedResults, ITargetDirectoryProvider targetDirectoryProvider, out List<string> createdStubFiles)
        {
            List<string> files = new List<string>();

            // Define an action to create a stub for an IDeployableAudioFile
            Action<IDeployableAudioFile> createStub = (IDeployableAudioFile file) =>
            {
                string filePath = targetDirectoryProvider.GetFullPath(file);
                // Only create stubs for files which don't exist yet
                if (!System.IO.File.Exists(filePath))
                {
                    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(filePath));
                    FileStream s = System.IO.File.Create(filePath);
                    s.Close();
                    files.Add(filePath);
                }
            };

            // Go through all IDeployableAudioFiles required by the selected ISearchResults and create a stub for each one
            foreach (ISearchResult result in selectedResults)
            {
                if (result is IDeployableAudioFile)
                {
                    createStub(result as IDeployableAudioFile);
                }

                foreach (IDeployableAudioFile file in result.RequiredFiles)
                {
                    createStub(file);
                }
            }

            // Return a list of stub files that have been created
            createdStubFiles = files;
        }

        public void AfterCompleteDrag(IEnumerable<ISearchResult> selectedResults, ITargetDirectoryProvider targetDirectoryProvider)
        {
            // Deploy all required files once a drag operation has been completed
            DeployRequiredFilesForSearchResults(selectedResults,targetDirectoryProvider);
        }

        public void AfterCancelDrag(IEnumerable<ISearchResult> selectedResults, ITargetDirectoryProvider targetDirectoryProvider, List<string> stubFilesToDelete)
        {
            // Delete all stubs when a drag operation has been cancelled
            foreach (string filePath in stubFilesToDelete)
            {
                System.IO.File.Delete(filePath);
            }
        }

        #endregion

        #region File downloading / deployment

        /// <summary>
        /// Download the files for all given ISearchResults to the locations specified by the given ITargetDirectoryProvider.
        /// based on their type (sound/music)
        /// </summary>
        /// <param name="results"></param>
        private void DeployRequiredFilesForSearchResults(IEnumerable<ISearchResult> results, ITargetDirectoryProvider targetDirectoryProvider)
        {
            // Collect the list of files to be deployed
            List<IDeployableAudioFile> filesToBeDeployed = new List<IDeployableAudioFile>();
            foreach (ISearchResult searchResult in results)
            {
                // Queue the ISearchResult itself for deployment if it's an IDeployableAudioFile in it's own right
                if (searchResult is IDeployableAudioFile)
                {
                    filesToBeDeployed.Add(searchResult as IDeployableAudioFile);
                    
                }

                // Queue additional required files for deployment
                foreach (IDeployableAudioFile deployableFile in searchResult.RequiredFiles) {
                    filesToBeDeployed.Add(deployableFile);
                    
                }                
            }

            // Collect the total "cost" of all files to be deployed
            double totalDeploymentCost = 0;
            foreach (IDeployableAudioFile deployableFile in filesToBeDeployed)
            {
                totalDeploymentCost += deployableFile.DeploymentCost.GetValueOrDefault(1);
            }

            // Initialize a task monitor for the download process
            TaskProgressMonitor baseMonitor = new TaskProgressMonitor(this, StringResources.DownloadingAudio, new CancellationTokenSource());
            IAbsoluteProgressMonitor absoluteMonitor = new AbsoluteProgressMonitor(baseMonitor, totalDeploymentCost, StringResources.DownloadingAudio);

            // Start a separate task for downloading the files
            Task<List<AudioDeploymentResult>> task = Task.Factory.StartNew(() =>
            {
                absoluteMonitor.SetIndeterminate();
                List<AudioDeploymentResult> downloadResults = new List<AudioDeploymentResult>();

                // Go through all results
                foreach (IDeployableAudioFile deployableFile in filesToBeDeployed)
                {                    
                    // Download each one
                    downloadResults.Add(DeployFile(deployableFile, absoluteMonitor, targetDirectoryProvider));
                    absoluteMonitor.IncreaseProgress(deployableFile.DeploymentCost.GetValueOrDefault(1));
                }

                return downloadResults;
            });

            // What to do when the downloads complete
            task.ContinueWith((t) =>
            {
                baseMonitor.Close();

                // TODO: Do something with the collected DownloadResults
                List<AudioDeploymentResult> downloadResults = task.Result;
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.NotOnFaulted, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());

            // What to do when the downloads fail
            task.ContinueWith((t) =>
            {
                baseMonitor.Close();
                if (t.Exception != null)
                {
                    TaskHelpers.HandleTaskException(this, t.Exception, StringResources.SearchError);
                }
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
        }

        private AudioDeploymentResult DeployFile(IDeployableAudioFile downloadableFile, IAbsoluteProgressMonitor absoluteMonitor, ITargetDirectoryProvider targetDirectoryProvider)
        {
            return downloadableFile.Deploy(absoluteMonitor, targetDirectoryProvider);
        }

        #endregion

        #region Playback / Preview

        /// <summary>
        /// Retrieve the ISearchResult which will be played when the "play" toolbar button or context menu entry 
        /// is clicked. 
        /// Usually this is the first selected entry in the list.
        /// </summary>
        /// <returns></returns>
        public ISearchResult GetSelectedPlaybackCandidate()
        {
            SearchResultListItem item = GetSelectedItems().FirstOrDefault();
            if (item != null)
            {
                return item.SearchResult;
            } else
            {
                return null;
            }
        }

        public bool CanPlaySelectedElement()
        {
            if (GetSelectedPlaybackCandidate() is IDownloadableAudioFile) return true;
            if (GetSelectedPlaybackCandidate() is IStreamingModeElementSearchResult) return true;

            // Preview is currently only available for the above special cases.
            // Generic preview functionality requires additional work, which is outlined in the class comments.

            return false;
        }

        public void PlaySelectedElement()
        {
            if (GetSelectedPlaybackCandidate() is IDownloadableAudioFile)
            {
                // IDownloadableAudioFiles can be played directly from the source URL

                IDownloadableAudioFile result = GetSelectedPlaybackCandidate() as IDownloadableAudioFile;
                this.m_PlayedElement =
                    Actions.Playing.Instance.PlayURL(result.SourceUrl, result.FileType == SoundFileType.Music, () =>
                {
                    this.m_PlayedElement = null;
                    UpdateButtonsForSelection();
                });
                UpdateButtonsForSelection();
            }
            else if (GetSelectedPlaybackCandidate() is IStreamingModeElementSearchResult)
            {
                // IStreamingModeElementSearchResult support the GetStreamingModeElementDefinition method which returns a "streaming" 
                // version of the IModeElement.

                IStreamingModeElementSearchResult result = GetSelectedPlaybackCandidate() as IStreamingModeElementSearchResult;
                IElement modeElement = result.GetStreamingModeElementDefinition();
                this.m_PlayedElement = modeElement;
                Actions.Playing.Instance.PlayElement(modeElement, () =>
                {
                    this.m_PlayedElement = null;
                    UpdateButtonsForSelection();
                });
                UpdateButtonsForSelection();
                return;
            }
            else
            {
                // Preview is currently only available for the above special cases.
                // Generic preview functionality requires additional work, which is outlined in the class comments.
                throw new ArgumentException("Playback/Preview of the selected entry is not supported. Please download the entry to listen to it.");
            }
        }

        public void StopPlayingElement()
        {
            if (m_PlayedElement != null)
            {
                Actions.Playing.Instance.StopElement(m_PlayedElement);
            }
            UpdateButtonsForSelection();
        }

        #endregion

        #region UI helpers

        /// <summary>
        /// Update the information panel (below the results list) based on the currently selected entries
        /// </summary>
        public void UpdateInformationPanel()
        {
            Action action = new Action(() => {
                IEnumerable<SearchResultListItem> selectedItems = GetSelectedItems();
                int count = resultsListView.SelectedItems.Count;

                if (count > 1)
                {
                    // multiple elements selected
                    // show either an appropriate message ("Multiple entries selected") or common info in the info box
                    informationBox.Text = StringResources.PleaseSelectASingleItemToSeeMoreInfo;
                }
                else if (count == 1 && selectedItems.First().SearchResult != null)
                {
                    // Just a single element has been selected
                    string msg = "";
                    SearchResultListItem item = selectedItems.First();
                    msg += String.Format(StringResources.Length, (DateTime.Today + item.SearchResult.Duration).ToString("HH:mm:ss.fff"));

                    if (item.SearchResult.ResultType == AudioSearchResultType.MusicFile)
                    {
                        if (item.SearchResult.Tags != null && item.SearchResult.Tags.Count > 0)
                        {
                            msg += Environment.NewLine + StringResources.Tags + item.SearchResult.Tags.Aggregate((s1, s2) =>
                            {
                                return s1 + ";" + s2;
                            });
                        }
                        else
                        {
                            msg += Environment.NewLine + StringResources.NoTags;
                        }
                    }
                    informationBox.Text = msg;
                }
                else if (count < 1)
                {
                    // no elements selected
                    informationBox.Text = "";
                }
            });

            Ui.InvokeOrPost(action);
        }

        /// <summary>
        /// Update all relevant buttons in the window depending on whether any items are selected
        /// </summary>
        /// <param name="selectionIsEmpty"></param>
        private void UpdateButtonsForSelection()
        {
            Action action = new Action(() => {
                bool selectionIsNotEmpty = GetSelectedPlaybackCandidate() != null;
                bool isCurrentlyPlaying = this.m_PlayedElement != null;
                bool isPlaybackAllowed = CanPlaySelectedElement();
                

                downloadMenuItem.IsEnabled = selectionIsNotEmpty;
                downloadToMenuItem.IsEnabled = selectionIsNotEmpty;
                searchSimilarItem.IsEnabled = selectionIsNotEmpty;
                
                playButton.IsEnabled = selectionIsNotEmpty && !isCurrentlyPlaying && isPlaybackAllowed;
                playToolStripMenuItem.IsEnabled = selectionIsNotEmpty && !isCurrentlyPlaying && isPlaybackAllowed;
                stopButton.IsEnabled = selectionIsNotEmpty && isCurrentlyPlaying;
                stopToolStripMenuItem.IsEnabled = selectionIsNotEmpty && isCurrentlyPlaying;
            });

            Ui.InvokeOrPost(action);
        }

        public IEnumerable<SearchResultListItem> GetSelectedItems()
        {
            return this.resultsListView.SelectedItems.OfType<SearchResultListItem>().ToList();
        }

        #endregion

        #region Event Handlers

        private PointerPressedEventArgs m_DragStartArgs;
        private Point m_DragStartPoint;

        private void resultsListView_PointerPressed(object sender, PointerPressedEventArgs e)
        {
            m_DragStartArgs = null;
            if (!e.GetCurrentPoint(resultsListView).Properties.IsLeftButtonPressed)
                return;
            Visual source = e.Source as Visual;
            if (source == null || source.FindAncestorOfType<DataGridRow>(true) == null)
                return;
            m_DragStartArgs = e;
            m_DragStartPoint = e.GetPosition(resultsListView);
        }

        private void resultsListView_PointerMoved(object sender, PointerEventArgs e)
        {
            if (m_DragStartArgs == null || !e.GetCurrentPoint(resultsListView).Properties.IsLeftButtonPressed)
                return;
            Point p = e.GetPosition(resultsListView);
            if (Math.Abs(p.X - m_DragStartPoint.X) < 4 && Math.Abs(p.Y - m_DragStartPoint.Y) < 4)
                return;
            PointerPressedEventArgs startArgs = m_DragStartArgs;
            m_DragStartArgs = null;
            StartDragSelectedResults(startArgs);
        }


        private void searchButton_Click(object sender, RoutedEventArgs e)
        {
            SearchWithUiQueryAsync();
        }

        private void playButton_Click(object sender, RoutedEventArgs e)
        {
            PlaySelectedElement();
        }

        private void stopButton_Click(object sender, RoutedEventArgs e)
        {
            StopPlayingElement();
        }

        private void searchBox_KeyPress(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                this.SearchWithUiQueryAsync();
            }
        }

        private void resultsListView_SelectedIndexChanged(object sender, RoutedEventArgs e)
        {
            UpdateInformationPanel();
            UpdateButtonsForSelection();
        }

        private void ElementChanged(int elementId, Ares.Editor.Actions.ElementChanges.ChangeType changeType)
        {
            UpdateInformationPanel();
        }

        public void SetProject(Ares.Data.IProject project)
        {
            m_Project = project;
        }


        private void playToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            PlaySelectedElement();
        }

        private void stopToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            StopPlayingElement();
        }

        private void downloadMenuItem_Click(object sender, RoutedEventArgs e)
        {
            // Download the selected files to their default target path
            DeployRequiredFilesForSearchResults(
                GetSelectedItems()
                // Extract the IFileSearchResult from the SearchResultListItem
                .Select(item => item.SearchResult as IFileSearchResult)
                // Filter out null/incompatible search results
                .Where(result => result != null),
                new AresTargetDirectoryProvider(m_selectedAudioSource, String.Empty)
            );
        }

        private async void downloadToMenuItem_Click(object sender, RoutedEventArgs e)
        {
            String location = Ares.Settings.Settings.Instance.LastDownloadLocation;
            if (String.IsNullOrEmpty(location))
            {
                location = Ares.Settings.Settings.Instance.SoundDirectory;
            }
            if (location == Ares.Settings.Settings.Instance.SoundDirectory)
            {
                String subPath = System.IO.Path.Combine(location, "OnlineAudioSources");
                if (System.IO.Directory.Exists(subPath))
                {
                    location = subPath;
                }
            }
            String selected = await Ui.SelectFolder(this, StringResources.AudioSourceSearchTitle, location);
            if (!String.IsNullOrEmpty(selected))
            {
                location = selected;
                Ares.Settings.Settings.Instance.LastDownloadLocation = location;
                // Download the selected files to the selected target path
                DeployRequiredFilesForSearchResults(
                    GetSelectedItems()
                    // Extract the IFileSearchResult from the SearchResultListItem
                    .Select(item => item.SearchResult as IFileSearchResult)
                    // Filter out null/incompatible search results
                    .Where(result => result != null),
                    new AresTargetDirectoryProvider(m_selectedAudioSource, location)
                );
            }
        }

        private void audioSourceComboBox_SelectedIndexChanged(object sender, RoutedEventArgs e)
        {
            if (this.audioSourceComboBox.SelectedIndex < 0 || this.audioSourceComboBox.SelectedIndex >= this.m_AudioSources.Count)
                return;
            this.m_selectedAudioSource = this.m_AudioSources.ElementAt(this.audioSourceComboBox.SelectedIndex);
            // If there is an active search query, re-run it
            if (!String.IsNullOrWhiteSpace(this.searchBox.Text))
            {
                SearchWithUiQueryAsync();
            }
        }

        private void nextPageButton_Click(object sender, RoutedEventArgs e)
        {
            SearchAsync(m_searchQuery, m_searchId, ++m_searchPageIndex, m_searchPageSize);
        }

        private void prevPageButton_Click(object sender, RoutedEventArgs e)
        {
            SearchAsync(m_searchQuery, m_searchId, --m_searchPageIndex, m_searchPageSize);
        }

        #endregion

        private void resultsListView_DoubleClick(object sender, TappedEventArgs e)
        {
            bool selectionIsNotEmpty = GetSelectedPlaybackCandidate() != null;
            bool isCurrentlyPlaying = this.m_PlayedElement != null;
            bool isPlaybackAllowed = CanPlaySelectedElement();

            if (selectionIsNotEmpty && !isCurrentlyPlaying && isPlaybackAllowed)
            {
                PlaySelectedElement();
            }
        }

        private void searchSimilarItem_Click(object sender, RoutedEventArgs e)
        {
            SearchSimilarAsync();
        }
    }

    public class SearchResultListItem
    {

        private AudioSearchResultType m_ItemAudioType;
        private ISearchResult m_SearchResult;

        public AudioSearchResultType ItemAudioType { get { return m_ItemAudioType; } }
        public ISearchResult SearchResult { get { return m_SearchResult; } }

        public String Title { get; private set; }
        public String Author { get; private set; }
        public String DurationText { get; private set; }
        public IImage Icon { get; private set; }

        public SearchResultListItem()
        {
            Title = String.Empty;
            Author = String.Empty;
            DurationText = String.Empty;
        }

        /// <summary>
        /// Create an AudioSourceSearchResultItem from the given AudioSource SearchResult
        /// </summary>
        /// <param name="result"></param>
        public SearchResultListItem(ISearchResult result)
        {
            this.Title = result.Title;
            this.Author = result.Author;
            this.DurationText = (DateTime.Today + result.Duration).ToString("HH:mm:ss.fff");
            this.m_ItemAudioType = result.ResultType;
            this.m_SearchResult = result;

            switch (result.ResultType)
            {
                case AudioSearchResultType.ModeElement:
                    this.Icon = AudioSourceSearchWindow.GetImage(AudioSourceSearchWindow.IMAGE_INDEX_MODE_ELEMENT);
                    break;
                case AudioSearchResultType.MusicFile:
                    this.Icon = AudioSourceSearchWindow.GetImage(AudioSourceSearchWindow.IMAGE_INDEX_MUSIC);
                    break;
                case AudioSearchResultType.SoundFile:
                    this.Icon = AudioSourceSearchWindow.GetImage(AudioSourceSearchWindow.IMAGE_INDEX_SOUND);
                    break;
            }
        }
    }

    /// <summary>
    /// ITargetDirectoryProvider that places downloaded files in the ARES sound/music libraries.
    /// All downloaded files will be placed in a top-level folder named "OnlineAudioSources" and a subfolder
    /// specific to the IAudioSource.
    /// </summary>
    class AresTargetDirectoryProvider: ITargetDirectoryProvider
    {
        private IAudioSource m_audioSource;
        private String m_location;

        public AresTargetDirectoryProvider(IAudioSource audioSource, String location)
        {
            this.m_audioSource = audioSource;
            m_location = location;
        }

        public string GetFolderWithinLibrary(IDeployableAudioFile audioFile)
        {
            string audioSourceId = audioFile.AudioSource.Id;
            return System.IO.Path.Combine("OnlineAudioSources", audioSourceId);
        }

        public string GetPathWithinLibrary(IDeployableAudioFile audioFile)
        {
            return System.IO.Path.Combine(GetFolderWithinLibrary(audioFile),audioFile.Filename);
        }

        public string GetFullPath(IDeployableAudioFile audioFile)
        {
            if (String.IsNullOrEmpty(m_location))
            {
                string basePath = null;
                switch (audioFile.FileType)
                {
                    case SoundFileType.Music:
                        basePath = Ares.Settings.Settings.Instance.MusicDirectory;
                        break;
                    case SoundFileType.SoundEffect:
                        basePath = Ares.Settings.Settings.Instance.SoundDirectory;
                        break;
                }
                return System.IO.Path.Combine(basePath, GetPathWithinLibrary(audioFile));
            }
            else
            {
                return System.IO.Path.Combine(m_location, audioFile.Filename);
            }
        }

        public void SetBaseTargetDirectory(String directory)
        {
            m_location = directory;
        }
    }

}
