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
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;

using Ares.Data;
using Ares.Players;
using Ares.Settings;
using Ares.CommonGUI;

namespace Ares.Player
{
    public partial class Player : Window, INetworkClient
    {
        private Ares.Ipc.ApplicationInstance m_Instance;

        private INetworks m_Network;

        private Ares.Playing.BassInit m_BassInit;

        private PlayerArguments m_Arguments;

        private bool m_HideToTray = false;
        private bool m_FirstShow = true;
        private bool m_Closed = false;
        private bool m_ShutdownDone = false;

        /// <summary>System-wide key capture (optional, see the Extras menu).</summary>
        private GlobalKeyHook m_GlobalKeyHook;
        /// <summary>False while a dialog is open: keys are not passed to the player then.</summary>
        private bool m_KeysEnabled = true;

        private System.IO.FileSystemWatcher m_FileSystemWatcher;
        private DispatcherTimer m_BroadCastTimer;
        private DispatcherTimer m_UpdateTimer;

        public Player()
        {
            // For the XAML previewer only.
            InitializeComponent();
        }

        internal Player(Ares.Playing.BassInit init, Ares.Ipc.ApplicationInstance instance, PlayerArguments arguments)
        {
            m_BassInit = init;
            m_Instance = instance;
            m_Arguments = arguments;
            m_HideToTray = arguments.Minimized;
            InitializeComponent();
            if (m_HideToTray)
            {
                ShowActivated = false;
                WindowState = WindowState.Minimized;
            }
            m_Instance.ProjectOpenAction = (projectName2, projectPath) => OpenProjectFromRequest(projectName2, projectPath);
            m_Instance.ActivateAction = () => Ui.Post(() => RestoreFromTray());
            m_GlobalKeyHook = new GlobalKeyHook(GlobalKeyReceived);
            PrepareModelChecks();
            m_PlayingControl = new PlayingControl();

            m_FileSystemWatcher = new System.IO.FileSystemWatcher();
            m_FileSystemWatcher.Filter = "*.ares";
            m_FileSystemWatcher.NotifyFilter = System.IO.NotifyFilters.LastWrite;
            m_BroadCastTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };

            overallVolumeBar.ValueChanged += OverallVolumeBar_ValueChanged;
            musicVolumeBar.ValueChanged += MusicVolumeBar_ValueChanged;
            soundVolumeBar.ValueChanged += SoundVolumeBar_ValueChanged;

            AddHandler(KeyDownEvent, Window_KeyDown, RoutingStrategies.Tunnel, true);
            Opened += Player_Opened;
            Closing += Player_Closing;
            PropertyChanged += (s, e) =>
            {
                if (e.Property == WindowStateProperty && m_HideToTray && WindowState == WindowState.Minimized)
                {
                    Hide();
                }
            };
        }

        /// <summary>Shows the window again (tray icon clicked, or another start of the player).</summary>
        public void RestoreFromTray()
        {
            Show();
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;
            Activate();
        }

        /// <summary>
        /// Keys pressed in the player's windows. The player is controlled by the keyboard,
        /// so the keys go to the player instead of to the focused control (except in
        /// the fade time box, and except Tab and keys with modifiers).
        /// </summary>
        internal void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (!m_KeysEnabled || m_PlayingControl == null)
                return;
            if ((e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta | KeyModifiers.Shift)) != 0)
                return;
            if (tagFadeUpDown.IsKeyboardFocusWithin)
                return;
            int keyCode = KeyCodes.FromKeyEvent(e);
            if (keyCode == 0)
                return;
            m_PlayingControl.KeyReceived(keyCode);
            if (keyCode != KeyCodes.Tab)
                e.Handled = true;
        }

        private void GlobalKeyReceived(int keyCode)
        {
            Ui.Post(() =>
            {
                // While a player window is active, its own key handling gets the key.
                if (!m_KeysEnabled || m_Closed || IsActive || (m_MessagesWindow != null && m_MessagesWindow.IsActive))
                    return;
                m_PlayingControl.KeyReceived(keyCode);
            });
        }

        private void MessageReceived(Ares.Players.Message m)
        {
            if (m.Type >= MessageType.Warning && (int)m.Type >= Ares.Settings.Settings.Instance.MessageFilterLevel)
            {
                Ui.InvokeOrPost(() => ShowMessagesWindow());
            }
        }

        private bool listen = true;

        private void ShowMessagesWindow()
        {
            if (!listen || m_Closed)
                return;
            if (!IsVisible && m_HideToTray)
                return;
            if (m_MessagesWindow == null)
            {
                m_MessagesWindow = new MessagesWindow();
                m_MessagesWindow.AddHandler(KeyDownEvent, Window_KeyDown, RoutingStrategies.Tunnel, true);
                m_MessagesWindow.WindowStartupLocation = WindowStartupLocation.Manual;
                m_MessagesWindow.Position = new PixelPoint(Position.X + (int)(Bounds.Width * RenderScaling), Position.Y);
                m_MessagesWindow.Closed += MessagesWindow_Closed;
                m_MessagesWindow.Show(this);
            }
            messagesButton.IsChecked = true;
        }

        void MessagesWindow_Closed(object sender, EventArgs e)
        {
            listen = false;
            messagesButton.IsChecked = false;
            m_MessagesWindow = null;
            listen = true;
        }

        bool m_InFileSystemWatcherHandler = false;

        private void StopAllPlaying()
        {
            Ares.Playing.PlayingModule.ProjectPlayer.StopAll();
            if (Ares.Playing.PlayingModule.Streamer.IsStreaming)
            {
                Ares.Playing.PlayingModule.Streamer.EndStreaming();
            }
        }

        private void FileSystemWatcher_Changed(object sender, System.IO.FileSystemEventArgs e)
        {
            Ui.Post(() => ProjectFileChanged(e.FullPath));
        }

        private async void ProjectFileChanged(String fullPath)
        {
            if (m_Project == null || m_InFileSystemWatcherHandler)
                return;
            m_InFileSystemWatcherHandler = true;
            String path = m_Project.FileName;
            if (fullPath == path)
            {
                if (await ShowMessage(StringResources.ReloadProject, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    StopAllPlaying();
                    OpenProject(path, false);
                }
            }
            m_InFileSystemWatcherHandler = false;
        }

        private Task<DialogResult> ShowMessage(String text, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            return MessageBoxes.Show(IsVisible ? this : null, text, StringResources.Ares, buttons, icon);
        }

        private Task<DialogResult> ShowError(String text)
        {
            return ShowMessage(text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        void UpdateTimer_Tick(object sender, EventArgs e)
        {
            UpdateStatus();
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            _ = ShowSettingsDialog(-1);
        }

        private async Task ShowSettingsDialog(int pageIndex)
        {
            StopAllPlaying();
            m_KeysEnabled = false;
            try
            {
                Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
                Ares.CommonGUI.SettingsDialog dialog = new Ares.CommonGUI.SettingsDialog(Ares.Settings.Settings.Instance, m_BasicSettings);
                dialog.AddPage(new NetworkPageHost());
                dialog.AddPage(new StreamingPageHost());
                dialog.AddPage(new MusicPageHost());
                dialog.SetVisiblePage(pageIndex);
                if (await dialog.ShowModal(this) == DialogResult.OK)
                {
                    // Apply these before the first await: the status timer copies the playing
                    // control's values back into the settings and would undo the change.
                    m_PlayingControl.SetPlayMusicOnAllSpeakers(settings.PlayMusicOnAllSpeakers);
                    m_PlayingControl.SetFadingOnPreviousNext(settings.ButtonMusicFadeMode != 0, settings.ButtonMusicFadeMode == 2, settings.ButtonMusicFadeTime);
                    m_PlayingControl.UpdateDirectories();
                    await LoadTagsDB();
                    await SetOutputDevice();
                    if (m_Network != null)
                    {
                        RestartNetwork();
                    }
                }
            }
            finally
            {
                m_KeysEnabled = true;
            }
        }

        private void RestartNetwork()
        {
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
            if (m_Network.ClientConnected)
            {
                m_Network.DisconnectClient(false);
            }
            m_Network.Shutdown();
            m_Network = new Networks(this, settings.UseLegacyNetwork, settings.UseWebNetwork);
            m_Network.InitConnectionData();
            if (settings.UseWebNetwork || settings.UseLegacyNetwork)
            {
                m_Network.StartUdpBroadcast();
                m_Network.ListenForClient();
            }
            UpdateClientState();
        }

        private async Task SetOutputDevice()
        {
            try
            {
                m_BassInit.SwitchDevice(Settings.Settings.Instance.OutputDeviceIndex);
            }
            catch (Ares.Playing.BassInitException)
            {
                Ares.Settings.Settings.Instance.OutputDeviceIndex = -1;
                await ShowError(String.Format(StringResources.DeviceInitError));
            }
        }

        private void OpenButton_Click(object sender, RoutedEventArgs e)
        {
            OpenProject();
        }

        private async void OpenProject()
        {
            StopAllPlaying();
            String startPath = m_Project != null ? m_Project.FileName : null;
            String fileName = await Ui.OpenFile(this, null, UIStrings.Player_openFileDialog1_Filter, startPath);
            if (fileName == null)
                return;
            OpenProject(fileName, false);
        }

        private void OpenProjectFromRequest(String projectName, String projectPath)
        {
            Ui.Post(async () =>
            {
                if (await ShowMessage(String.Format(StringResources.OpenProjectQuestion, projectName), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    OpenProject(projectPath, false);
                }
            });
        }

        private void OpenProjectFromController(String fileName)
        {
            if (Ui.InvokeRequired)
            {
                Ui.Invoke(() => OpenProjectFromController(fileName));
                return;
            }
            String path = fileName;
            if (!System.IO.Path.IsPathRooted(path))
            {
                String oldPath = m_Project != null ? m_Project.FileName : System.Environment.CurrentDirectory;
                if (m_Project != null)
                {
                    oldPath = System.IO.Directory.GetParent(oldPath).FullName;
                }
                path = oldPath + System.IO.Path.DirectorySeparatorChar + fileName;
            }
            if (System.IO.File.Exists(path) && !path.Equals(m_CurrentProjectPath, StringComparison.OrdinalIgnoreCase))
            {
                if (path.EndsWith(".apkg", StringComparison.InvariantCultureIgnoreCase))
                {
                    ImportProject(path, true);
                }
                else
                {
                    OpenProject(path, true);
                }
            }
        }

        private String m_CurrentProjectPath = String.Empty;

        private void OpenProject(String filePath, bool onControllerRequest)
        {
            StopAllPlaying();
            if (m_Project != null)
            {
                if (onControllerRequest && m_Project.FileName.Equals(filePath, StringComparison.InvariantCultureIgnoreCase))
                {
                    if (m_Network != null)
                    {
                        m_Network.InformClientOfProject(m_Project);
                    }
                    return;
                }
                Ares.Data.DataModule.ProjectManager.UnloadProject(m_Project);
                m_Project = null;
                m_TagLanguageId = Ares.Tags.TagsModule.GetTagsDB().TranslationsInterface.GetIdOfCurrentUILanguage();
                m_Instance.SetLoadedProject("-");
            }
            try
            {
                m_Project = Ares.Data.DataModule.ProjectManager.LoadProject(filePath);
                m_CurrentProjectPath = filePath;
                if (m_Project != null && m_Project.TagLanguageId != -1)
                {
                    m_TagLanguageId = m_Project.TagLanguageId;
                }
                else
                {
                    m_TagLanguageId = Ares.Tags.TagsModule.GetTagsDB().TranslationsInterface.GetIdOfCurrentUILanguage();
                }
                Ares.Settings.Settings.Instance.RecentFiles.AddFile(new RecentFiles.ProjectEntry(m_Project.FileName, m_Project.Title));
            }
            catch (Exception e)
            {
                if (!onControllerRequest)
                {
                    _ = ShowError(String.Format(StringResources.LoadError, e.Message));
                }
                else
                {
                    m_Network.ErrorOccurred(-1, String.Format(StringResources.LoadError, e.Message));
                }
                m_Project = null;
                m_CurrentProjectPath = String.Empty;
            }
            projectNameLabel.Text = m_Project != null ? m_Project.Title : StringResources.NoOpenedProject;
            this.Title = String.Format(StringResources.AresPlayer, projectNameLabel.Text);
            Ares.Playing.PlayingModule.ProjectPlayer.SetProject(m_Project);
            DoModelChecks();
            if (m_Project != null)
            {
                try
                {
                    m_FileSystemWatcher.Path = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(m_Project.FileName));
                    m_FileSystemWatcher.EnableRaisingEvents = true;
                }
                catch (Exception ex) when (ex is ArgumentException || ex is System.IO.IOException || ex is PlatformNotSupportedException)
                {
                    m_FileSystemWatcher.EnableRaisingEvents = false;
                }
            }
            m_Instance.SetLoadedProject(filePath);
            if (m_Network != null)
            {
                m_Network.InformClientOfProject(m_Project);
                if (m_Project != null)
                {
                    m_Network.InformClientOfPossibleTags(m_TagLanguageId, m_Project);
                }
            }
            UpdateModesList();
        }

        private bool m_Listen = true;

        private void UpdateModesList()
        {
            m_ButtonsForIds.Clear();

            bool oldListen = m_Listen;
            m_Listen = false;
            var items = new List<String>();
            int currentMode = -1;
            if (m_Project != null)
            {
                IList<Ares.Data.IMode> modes = m_Project.GetModes();
                if (modes.Count > 0)
                {
                    items.Add(StringResources.MusicList);
                    items.Add(StringResources.MusicTags);
                    int i = 2;
                    currentMode = 0;
                    bool showKeys = Settings.Settings.Instance.ShowKeysInButtons;
                    foreach (Ares.Data.IMode mode in modes)
                    {
                        String title = mode.Title;
                        if (showKeys && mode.KeyCode != 0)
                        {
                            title += " (" + KeyCodes.GetName(mode.KeyCode) + ")";
                        }
                        items.Add(title);
                        if (mode == m_PlayingControl.CurrentMode)
                        {
                            currentMode = i;
                        }
                        ++i;
                    }
                }
            }
            modesList.ItemsSource = items;
            modesList.SelectedIndex = currentMode;
            UpdateElementsPanel();
            m_Listen = oldListen;
        }

        private Dictionary<int, ToggleButton> m_ButtonsForIds = new Dictionary<int, ToggleButton>();
        private bool m_ButtonsActive = true;
        private bool m_TagsControlsActive = false;

        private int m_TagLanguageId;
        private int m_LastTagCategoryId = -1;
        IList<Ares.Tags.CategoryForLanguage> m_MusicTagCategories;

        private static Control CreateInfoLabel(String text)
        {
            return new TextBlock { Text = text, Margin = new Thickness(4) };
        }

        private void UpdateElementsPanel()
        {
            int modeIndex = modesList.SelectedIndex;
            if (modeIndex == -1)
            {
                elementsPanel.Children.Clear();
                return;
            }
            if (modeIndex == 0)
            {
                var titles = new List<String>();
                int selIndex = -1;
                Ares.Data.IElement element = Ares.Data.DataModule.ElementRepository.GetElement(m_PlayingControl.CurrentMusicList);
                if (element != null && element is Ares.Data.IMusicList)
                {
                    Ares.Data.IMusicList currentMusicList = (Ares.Data.IMusicList)element;
                    var fileElements = currentMusicList.GetFileElements();
                    for (int i = 0; i < fileElements.Count; ++i)
                    {
                        titles.Add(fileElements[i].Title);
                        if (fileElements[i].Id == m_PlayingControl.CurrentMusicElement)
                            selIndex = i;
                    }
                }
                musicList.ItemsSource = titles;
                musicList.SelectedIndex = selIndex;
                elementsScroller.IsVisible = false;
                tagsPanel.IsVisible = false;
                m_ButtonsActive = false;
                m_TagsControlsActive = false;
                musicList.IsVisible = true;
            }
            else if (modeIndex == 1)
            {
                m_TagsControlsActive = false;
                Ares.Tags.ITagsDBReadByLanguage dbRead = Ares.Tags.TagsModule.GetTagsDB().GetReadInterfaceByLanguage(m_TagLanguageId);

                int selIndex = -1;
                try
                {
                    m_MusicTagCategories = dbRead.GetAllCategories();
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    Messages.AddMessage(MessageType.Error, String.Format(StringResources.TagsDbError, ex.Message));
                    m_MusicTagCategories = new List<Ares.Tags.CategoryForLanguage>();
                }
                if (m_Project != null && m_Project.GetHiddenTagCategories().Count > 0)
                {
                    HashSet<int> hiddenCategories = m_Project.GetHiddenTagCategories();
                    m_MusicTagCategories = m_MusicTagCategories.Where(category => !hiddenCategories.Contains(category.Id)).ToList();
                }
                var categoryNames = new List<String>();
                foreach (var category in m_MusicTagCategories)
                {
                    categoryNames.Add(category.Name);
                    if (category.Id == m_LastTagCategoryId)
                        selIndex = categoryNames.Count - 1;
                }
                if (selIndex == -1 && categoryNames.Count > 0)
                {
                    selIndex = 0;
                    m_LastTagCategoryId = m_MusicTagCategories[0].Id;
                }
                musicTagCategoryBox.ItemsSource = categoryNames;
                musicTagCategoryBox.SelectedIndex = selIndex;
                if (categoryNames.Count == 0)
                    m_LastTagCategoryId = -1;

                HashSet<int> currentTags = m_PlayingControl.GetCurrentMusicTags();

                tagSelectionPanel.Children.Clear();
                if (m_LastTagCategoryId != -1)
                {
                    IList<Ares.Tags.TagForLanguage> tags;
                    try
                    {
                        tags = dbRead.GetAllTags(m_LastTagCategoryId);
                    }
                    catch (Ares.Tags.TagsDbException ex)
                    {
                        Messages.AddMessage(MessageType.Error, String.Format(StringResources.TagsDbError, ex.Message));
                        tags = new List<Ares.Tags.TagForLanguage>();
                    }
                    if (m_Project != null && m_Project.GetHiddenTags().Count > 0)
                    {
                        HashSet<int> hiddenTags = m_Project.GetHiddenTags();
                        tags = tags.Where(tag => !hiddenTags.Contains(tag.Id)).ToList();
                    }

                    foreach (var tag in tags)
                    {
                        var button = new ToggleButton
                        {
                            Content = tag.Name,
                            IsChecked = currentTags.Contains(tag.Id),
                            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
                            HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                            Focusable = false,
                        };
                        int tagId = tag.Id;
                        int categoryId = m_LastTagCategoryId;
                        button.IsCheckedChanged += (sender, args) =>
                        {
                            if (m_Listen && m_TagsControlsActive)
                            {
                                if ((sender as ToggleButton).IsChecked == true)
                                {
                                    m_PlayingControl.AddMusicTag(categoryId, tagId);
                                }
                                else
                                {
                                    m_PlayingControl.RemoveMusicTag(categoryId, tagId);
                                }
                            }
                        };
                        tagSelectionPanel.Children.Add(button);
                    }
                    if (tags.Count == 0)
                    {
                        tagSelectionPanel.Children.Add(CreateInfoLabel(StringResources.NoTags));
                    }
                }

                if (m_UpdateCategoryCombinationBox)
                {
                    tagCategoryCombinationBox.SelectedIndex = (int)m_PlayingControl.GetMusicTagCategoriesCombination();
                }

                StringBuilder currentTagsBuilder = new StringBuilder();
                IList<Ares.Tags.TagInfoForLanguage> currentTagInfos;
                try
                {
                    currentTagInfos = dbRead.GetTagInfos(currentTags);
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    Messages.AddMessage(MessageType.Error, String.Format(StringResources.TagsDbError, ex.Message));
                    currentTagInfos = new List<Ares.Tags.TagInfoForLanguage>();
                }
                int catId = -1;
                foreach (var tagInfo in currentTagInfos)
                {
                    if (tagInfo.CategoryId != catId)
                    {
                        if (currentTagsBuilder.Length > 0)
                        {
                            currentTagsBuilder.Append("; ");
                        }
                        currentTagsBuilder.Append(tagInfo.Category);
                        currentTagsBuilder.Append(": ");
                        catId = tagInfo.CategoryId;
                    }
                    else
                    {
                        currentTagsBuilder.Append(", ");
                    }
                    currentTagsBuilder.Append(tagInfo.Name);
                }
                currentTagsLabel.Text = currentTagsBuilder.ToString();

                elementsScroller.IsVisible = false;
                tagsPanel.IsVisible = true;
                m_TagsControlsActive = true;
                m_ButtonsActive = false;
                musicList.IsVisible = false;
            }
            else
            {
                m_ButtonsForIds.Clear();
                elementsPanel.Children.Clear();

                if (m_Project != null && m_Project.GetModes().Count > modeIndex - 2)
                {
                    bool showKeys = Settings.Settings.Instance.ShowKeysInButtons;
                    IList<Ares.Data.IModeElement> elements = m_Project.GetModes()[modeIndex - 2].GetElements();
                    int count = 0;
                    foreach (IModeElement modeElement in elements)
                    {
                        if (!modeElement.IsVisibleInPlayer)
                            continue;
                        ++count;
                        String text = modeElement.Title;
                        if (showKeys && modeElement.Trigger != null && modeElement.Trigger.TriggerType == TriggerType.Key)
                        {
                            int keyCode = (modeElement.Trigger as IKeyTrigger).KeyCode;
                            if (keyCode != 0)
                                text += " (" + KeyCodes.GetName(keyCode) + ")";
                        }
                        var button = new ToggleButton
                        {
                            Content = text,
                            IsChecked = m_PlayingControl.CurrentModeElements.Contains(modeElement),
                            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
                            HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                            Focusable = false,
                        };
                        int id = modeElement.Id;
                        button.IsCheckedChanged += (sender, args) =>
                        {
                            if (m_Listen && m_ButtonsActive)
                            {
                                m_PlayingControl.SwitchElement(id);
                            }
                        };
                        m_ButtonsForIds[id] = button;
                        elementsPanel.Children.Add(button);
                    }
                    if (count == 0)
                    {
                        elementsPanel.Children.Add(CreateInfoLabel(StringResources.NoElements));
                    }
                }
                else
                {
                    elementsPanel.Children.Add(CreateInfoLabel(StringResources.NoElements));
                }
                m_ButtonsActive = true;
                musicList.IsVisible = false;
                tagsPanel.IsVisible = false;
                m_TagsControlsActive = false;
                elementsScroller.IsVisible = true;
            }
        }

        private void PrepareModelChecks()
        {
            Ares.ModelInfo.ModelChecks.Instance.AddCheck(new Ares.CommonGUI.KeyChecks());
        }

        private void DoModelChecks()
        {
            Ares.ModelInfo.ModelChecks.Instance.CheckSynchronously(m_Project);
            foreach (Ares.ModelInfo.ModelError error in Ares.ModelInfo.ModelChecks.Instance.GetAllErrors())
            {
                Messages.AddMessage(error.Severity == ModelInfo.ModelError.ErrorSeverity.Error ? MessageType.Error : MessageType.Warning,
                    error.Message);
            }
        }

        private int lastMusicElementId = -1;
        private String lastMode = String.Empty;
        private int lastMusicListId = -1;
        private HashSet<int> lastTagIds = null;

        private void UpdateStatus()
        {
            PlayingControl control = m_PlayingControl;
            m_Listen = false;
            IMode mode = control.CurrentMode;
            modeLabel.Text = mode != null ? mode.Title : String.Empty;
            if (m_Project != null && mode != null && mode.Title != lastMode)
            {
                for (int i = 0; i < m_Project.GetModes().Count; ++i)
                {
                    if (m_Project.GetModes()[i].Title == mode.Title)
                    {
                        modesList.SelectedIndex = i + 2;
                        break;
                    }
                }
                UpdateElementsPanel();
                lastMode = mode.Title;
            }
            StringBuilder modeElementsText = new StringBuilder();
            HashSet<int> currentModeElementIds = new HashSet<int>();
            foreach (IModeElement modeElement in control.CurrentModeElements)
            {
                if (modeElementsText.Length > 0)
                    modeElementsText.Append(", ");
                modeElementsText.Append(modeElement.Title);
                currentModeElementIds.Add(modeElement.Id);
            }
            foreach (int id in m_ButtonsForIds.Keys)
            {
                m_ButtonsForIds[id].IsChecked = currentModeElementIds.Contains(id);
            }
            elementsLabel.Text = modeElementsText.ToString();
            StringBuilder soundElementsText = new StringBuilder();
            foreach (int element in control.CurrentSoundElements)
            {
                if (soundElementsText.Length > 0)
                    soundElementsText.Append(", ");
                soundElementsText.Append(Ares.Data.DataModule.ElementRepository.GetElement(element).Title);
            }
            soundsLabel.Text = soundElementsText.ToString();
            int musicElementId = control.CurrentMusicElement;
            if (musicElementId != lastMusicElementId)
            {
                musicLabel.Text = MusicInfo.GetInfo(musicElementId).LongTitle;
                lastMusicElementId = musicElementId;
                var currentMusicList = Ares.Data.DataModule.ElementRepository.GetElement(m_PlayingControl.CurrentMusicList) as IMusicList;
                var elements = currentMusicList != null ? currentMusicList.GetFileElements() : null;
                if (elements != null && musicList.ItemCount > 0)
                {
                    for (int i = 0; i < elements.Count; ++i)
                    {
                        if (elements[i].Id == musicElementId)
                        {
                            if (musicList.ItemCount > i)
                                musicList.SelectedIndex = i;
                            break;
                        }
                    }
                }
            }
            bool repeat = m_PlayingControl.MusicRepeat;
            if (musicElementId == -1)
            {
                repeat = false;
            }
            repeatButton.IsChecked = repeat;
            repeatMenuItem.IsChecked = repeat;
            bool settingsChanged = false;
            bool onAllSpeakers = m_PlayingControl.MusicOnAllSpeakers;
            if (onAllSpeakers != Ares.Settings.Settings.Instance.PlayMusicOnAllSpeakers)
            {
                Ares.Settings.Settings.Instance.PlayMusicOnAllSpeakers = onAllSpeakers;
                settingsChanged = true;
            }
            int previousNextFadeMode = m_PlayingControl.FadingOnPreviousNext;
            if (previousNextFadeMode != Ares.Settings.Settings.Instance.ButtonMusicFadeMode)
            {
                Ares.Settings.Settings.Instance.ButtonMusicFadeMode = previousNextFadeMode;
                settingsChanged = true;
            }
            int previousNextFadeTime = m_PlayingControl.FadeOnPreviousNextTime;
            if (previousNextFadeTime != Ares.Settings.Settings.Instance.ButtonMusicFadeTime)
            {
                Ares.Settings.Settings.Instance.ButtonMusicFadeTime = previousNextFadeTime;
                settingsChanged = true;
            }
            if (control.CurrentMusicList != lastMusicListId && modesList.SelectedIndex == 0)
            {
                UpdateElementsPanel();
            }
            else if (modesList.SelectedIndex == 1)
            {
                HashSet<int> tags = lastTagIds != null ? new HashSet<int>(lastTagIds) : new HashSet<int>();
                HashSet<int> currentTags = control.GetCurrentMusicTags();
                tags.SymmetricExceptWith(currentTags);
                if (tags.Count > 0)
                {
                    // current tag set has changed
                    lastTagIds = currentTags;
                    UpdateElementsPanel();
                }
                else
                {
                    m_TagsControlsActive = false;
                    if (m_UpdateCategoryCombinationBox)
                    {
                        tagCategoryCombinationBox.SelectedIndex = (int)m_PlayingControl.GetMusicTagCategoriesCombination();
                    }
                    m_TagsControlsActive = true;
                }
            }
            lastMusicListId = control.CurrentMusicList;
            m_Listen = true;
            commitVolumes = false;
            if ((int)overallVolumeBar.Value != control.GlobalVolume)
            {
                overallVolumeBar.Value = control.GlobalVolume;
                m_Network.InformClientOfVolume(Ares.Playing.VolumeTarget.Both, control.GlobalVolume);
                Settings.Settings.Instance.GlobalVolume = control.GlobalVolume;
                settingsChanged = true;
            }
            if ((int)musicVolumeBar.Value != control.MusicVolume)
            {
                musicVolumeBar.Value = control.MusicVolume;
                m_Network.InformClientOfVolume(Ares.Playing.VolumeTarget.Music, control.MusicVolume);
                Settings.Settings.Instance.MusicVolume = control.MusicVolume;
                settingsChanged = true;
            }
            if ((int)soundVolumeBar.Value != control.SoundVolume)
            {
                soundVolumeBar.Value = control.SoundVolume;
                m_Network.InformClientOfVolume(Ares.Playing.VolumeTarget.Sounds, control.SoundVolume);
                Settings.Settings.Instance.SoundVolume = control.SoundVolume;
                settingsChanged = true;
            }
            commitVolumes = true;
            int musicFadeTime; bool fadeOnlyOnChange;
            control.GetMusicTagsFading(out musicFadeTime, out fadeOnlyOnChange);
            bool fadeChanged = false;
            commitFading = false;
            if (musicFadeTime != (int)(tagFadeUpDown.Value ?? 0) && !tagFadeUpDown.IsKeyboardFocusWithin)
            {
                tagFadeUpDown.Value = musicFadeTime;
                Settings.Settings.Instance.TagMusicFadeTime = musicFadeTime;
                fadeChanged = true;
                settingsChanged = true;
            }
            if (fadeOnlyOnChange != (fadeOnlyOnChangeBox.IsChecked == true))
            {
                fadeOnlyOnChangeBox.IsChecked = fadeOnlyOnChange;
                Settings.Settings.Instance.TagMusicFadeOnlyOnChange = fadeOnlyOnChange;
                fadeChanged = true;
                settingsChanged = true;
            }
            commitFading = true;
            if (fadeChanged)
            {
                m_Network.InformClientOfFading(musicFadeTime, fadeOnlyOnChange);
            }
            if (settingsChanged)
            {
                Settings.Settings.Instance.Commit();
            }
        }

        private BasicSettings m_BasicSettings;
        private IProject m_Project;
        private PlayingControl m_PlayingControl;
        private bool commitVolumes = true;

        private void OverallVolumeBar_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
        {
            if (!commitVolumes || m_Network == null) return;
            int value = (int)overallVolumeBar.Value;
            m_PlayingControl.GlobalVolume = value;
            m_Network.InformClientOfVolume(Ares.Playing.VolumeTarget.Both, value);
            Settings.Settings.Instance.GlobalVolume = value;
            Settings.Settings.Instance.Commit();
        }

        private void MusicVolumeBar_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
        {
            if (!commitVolumes || m_Network == null) return;
            int value = (int)musicVolumeBar.Value;
            m_PlayingControl.MusicVolume = value;
            m_Network.InformClientOfVolume(Ares.Playing.VolumeTarget.Music, value);
            Settings.Settings.Instance.MusicVolume = value;
            Settings.Settings.Instance.Commit();
        }

        private void SoundVolumeBar_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
        {
            if (!commitVolumes || m_Network == null) return;
            int value = (int)soundVolumeBar.Value;
            m_PlayingControl.SoundVolume = value;
            m_Network.InformClientOfVolume(Ares.Playing.VolumeTarget.Sounds, value);
            Settings.Settings.Instance.SoundVolume = value;
            Settings.Settings.Instance.Commit();
        }

        private async void AboutButton_Click(object sender, RoutedEventArgs e)
        {
            m_KeysEnabled = false;
            await new CommonGUI.AboutDialog().ShowModal(this);
            m_KeysEnabled = true;
        }

        private async void Player_Closing(object sender, WindowClosingEventArgs e)
        {
            if (m_ShutdownDone)
                return;
            e.Cancel = true;
            m_ShutdownDone = true;
            StopAllPlaying();
            await Shutdown();
            m_Closed = true;
            Close();
        }

        private async Task Shutdown()
        {
            m_UpdateTimer?.Stop();
            m_BroadCastTimer.Stop();
            m_FileSystemWatcher.EnableRaisingEvents = false;
            m_FileSystemWatcher.Dispose();
            if (m_Network != null)
            {
                if (m_Network.ClientConnected)
                {
                    m_Network.DisconnectClient(false);
                }
                else
                {
                    m_Network.StopListenForClient();
                    await Task.Delay(400);
                    if (m_Network.ClientConnected)
                    {
                        m_Network.DisconnectClient(false);
                    }
                }
                m_Network.StopUdpBroadcast();
                m_Network.Shutdown();
            }
            m_MessagesWindow?.Close();
            m_PlayingControl.Dispose();
            m_GlobalKeyHook.Dispose();
            if (m_BasicSettings != null)
            {
                await WriteSettings();
                Settings.Settings.Instance.Shutdown();
            }
        }

        private bool warnOnNetworkFail = true;

        void BroadCastTimer_Tick(object sender, EventArgs e)
        {
            if (m_Network != null)
            {
                if (!m_Network.SendUdpPacket())
                {
                    if (warnOnNetworkFail)
                    {
                        warnOnNetworkFail = false;
                        _ = ShowError(StringResources.NoStatusInfoError);
                    }
                }
            }
        }

        private async Task WriteSettings()
        {
            try
            {
                Ares.Settings.Settings.Instance.WriteToFile(m_BasicSettings.GetSettingsDir());
                m_BasicSettings.WriteToFile();
            }
            catch (Exception ex)
            {
                await ShowError(String.Format(StringResources.WriteSettingsError, ex.Message));
            }
        }

        private async Task ReadSettings()
        {
            bool foundSettings = m_BasicSettings.ReadFromFile();
            bool hasSettings = Ares.Settings.Settings.Instance.Initialize(Ares.Settings.Settings.PlayerID, foundSettings ? m_BasicSettings.GetSettingsDir() : null);
            Ui.ApplyAppearance(Ares.Settings.Settings.Instance.Appearance);
            if (!hasSettings)
            {
                await ShowMessage(StringResources.NoSettings, MessageBoxButtons.OK, MessageBoxIcon.Information);
                await ShowSettingsDialog(-1);
            }
            await SettingsChanged(true);
            Ares.Settings.Settings.Instance.SettingsChanged += new EventHandler<Settings.Settings.SettingsEventArgs>(SettingsChanged);
        }

        void SettingsChanged(object sender, Settings.Settings.SettingsEventArgs e)
        {
            bool fundamentalChange = e.FundamentalChange;
            Ui.Post(() => { _ = SettingsChanged(fundamentalChange); });
        }

        private void UpdateClientState()
        {
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
            String webAddress = settings.UseWebNetwork ? Ares.Players.Web.WebNetwork.GetControllerUrl() : String.Empty;
            webAddressLabel.Content = webAddress;
            webAddressLabel.IsVisible = !String.IsNullOrEmpty(webAddress);
            controllerPortLabel.Text = settings.UseLegacyNetwork ? "" + settings.TcpPort : "";
            if (settings.UseLegacyNetwork || settings.UseWebNetwork)
            {
                if (m_Network.ClientConnected)
                {
                    clientStateLabel.Text = StringResources.ConnectedWith + m_Network.ClientName;
                    clientStateLabel.Foreground = Brushes.Green;
                }
                else
                {
                    clientStateLabel.Text = StringResources.NotConnected;
                    clientStateLabel.Foreground = Brushes.Red;
                }
            }
            else
            {
                clientStateLabel.Text = StringResources.Disabled;
                clientStateLabel.Foreground = Brushes.Red;
            }
        }

        private async Task SettingsChanged(bool fundamentalChange)
        {
            if (m_Closed)
                return;
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
            Ui.ApplyAppearance(settings.Appearance);
            // see ShowSettingsDialog: before the first await
            m_PlayingControl.SetPlayMusicOnAllSpeakers(settings.PlayMusicOnAllSpeakers);
            m_PlayingControl.SetFadingOnPreviousNext(settings.ButtonMusicFadeMode != 0, settings.ButtonMusicFadeMode == 2, settings.ButtonMusicFadeTime);
            if (fundamentalChange)
            {
                m_PlayingControl.KeyReceived((int)Ares.Data.Keys.Escape);
                m_PlayingControl.UpdateDirectories();
                await LoadTagsDB();
                await SetOutputDevice();
            }
            commitVolumes = false;
            overallVolumeBar.Value = settings.GlobalVolume;
            musicVolumeBar.Value = settings.MusicVolume;
            soundVolumeBar.Value = settings.SoundVolume;
            m_PlayingControl.GlobalVolume = settings.GlobalVolume;
            m_PlayingControl.MusicVolume = settings.MusicVolume;
            m_PlayingControl.SoundVolume = settings.SoundVolume;
            commitVolumes = true;
            commitFading = false;
            tagFadeUpDown.Value = settings.TagMusicFadeTime;
            fadeOnlyOnChangeBox.IsChecked = settings.TagMusicFadeOnlyOnChange;
            m_PlayingControl.SetMusicTagFading(settings.TagMusicFadeTime, settings.TagMusicFadeOnlyOnChange);
            m_PlayingControl.SetPlayMusicOnAllSpeakers(settings.PlayMusicOnAllSpeakers);
            m_PlayingControl.SetFadingOnPreviousNext(settings.ButtonMusicFadeMode != 0, settings.ButtonMusicFadeMode == 2, settings.ButtonMusicFadeTime);
            commitFading = true;
            if (fundamentalChange && m_Network != null)
            {
                RestartNetwork();
            }
        }

        private async Task LoadTagsDB()
        {
            try
            {
                Ares.Tags.ITagsDBFiles tagsDBFiles = Ares.Tags.TagsModule.GetTagsDB().FilesInterface;
                String path = System.IO.Path.Combine(Ares.Settings.Settings.Instance.MusicDirectory, tagsDBFiles.DefaultFileName);
                tagsDBFiles.OpenOrCreateDatabase(path);
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                await ShowError(String.Format(StringResources.TagsDbError, ex.Message));
            }
        }

        private MessagesWindow m_MessagesWindow;

        private void MessagesButton_Click(object sender, RoutedEventArgs e)
        {
            ToggleMessagesWindow();
        }

        private void ToggleMessagesWindow()
        {
            if (m_MessagesWindow != null)
            {
                m_MessagesWindow.Close();
            }
            else
            {
                ShowMessagesWindow();
            }
        }

        private void EditorButton_Click(object sender, RoutedEventArgs e)
        {
            StartEditor();
        }

        private void StartEditor()
        {
            String appDir = AppContext.BaseDirectory;
            String commandLine = System.IO.Path.Combine(appDir, OperatingSystem.IsWindows() ? "Ares.Editor.exe" : "Ares.Editor");
            try
            {
                Ares.Ipc.ApplicationInstance.CreateOrActivate("Ares.Editor", commandLine,
                    m_Project != null ? m_Project.Title : "", m_Project != null ? m_Project.FileName : "");
            }
            catch (Exception ex)
            {
                _ = ShowError(String.Format(StringResources.EditorStartError, ex.Message));
            }
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            m_PlayingControl.KeyReceived((int)Ares.Data.Keys.Escape);
        }

        private void PreviousButton_Click(object sender, RoutedEventArgs e)
        {
            m_PlayingControl.KeyReceived((int)Ares.Data.Keys.Left);
        }

        private void NextButton_Click(object sender, RoutedEventArgs e)
        {
            m_PlayingControl.KeyReceived((int)Ares.Data.Keys.Right);
        }

        public void KeyReceived(int key)
        {
            m_PlayingControl.KeyReceived(key);
        }

        public void ChangeMode(String title)
        {
            m_PlayingControl.SetMode(title);
        }

        public void VolumeReceived(Ares.Playing.VolumeTarget target, int value)
        {
            switch (target)
            {
                case Ares.Playing.VolumeTarget.Both:
                    m_PlayingControl.GlobalVolume = value;
                    break;
                case Ares.Playing.VolumeTarget.Music:
                    m_PlayingControl.MusicVolume = value;
                    break;
                case Ares.Playing.VolumeTarget.Sounds:
                    m_PlayingControl.SoundVolume = value;
                    break;
                default:
                    break;
            }
        }

        public void ClientDataChanged(bool listenAgainAfterDisconnect)
        {
            if (listenAgainAfterDisconnect)
                m_Network.StartUdpBroadcast();
            if (m_Closed)
                return;
            // never wait for the UI thread here: it may be stopping the network
            Ui.Post(() => UpdateClientData());
        }

        public void ClientConnected()
        {
            m_Network.StopUdpBroadcast();
            if (m_Closed)
                return;
            // never wait for the UI thread here: it may be stopping the network
            Ui.Post(() => UpdateClientData());
        }

        public String GetProjectsDirectory()
        {
            String oldPath = m_Project != null ? m_Project.FileName : System.Environment.CurrentDirectory;
            if (m_Project != null)
            {
                oldPath = System.IO.Directory.GetParent(oldPath).FullName;
            }
            return oldPath;
        }

        public Ares.Settings.RecentFiles GetLastUsedProjects()
        {
            return Ares.Settings.Settings.Instance.RecentFiles;
        }

        public void ProjectShallChange(String newProjectPath)
        {
            OpenProjectFromController(newProjectPath);
        }

        public IProject GetCurrentProject()
        {
            return m_Project;
        }

        public void PlayOtherMusic(Int32 id)
        {
            m_PlayingControl.SelectMusicElement(id);
        }

        public void SwitchElement(Int32 id)
        {
            m_PlayingControl.SwitchElement(id);
        }

        public void SetMusicRepeat(bool repeat)
        {
            m_PlayingControl.SetRepeatCurrentMusic(repeat);
        }

        public void SwitchTag(Int32 categoryId, Int32 tagId, bool active)
        {
            if (active)
            {
                m_PlayingControl.AddMusicTag(categoryId, tagId);
            }
            else
            {
                m_PlayingControl.RemoveMusicTag(categoryId, tagId);
            }
        }

        public void DeactivateAllTags()
        {
            m_PlayingControl.RemoveAllMusicTags();
        }

        public void SetTagCategoryCombination(Data.TagCategoryCombination categoryCombination)
        {
            m_PlayingControl.SetMusicTagCategoriesCombination(categoryCombination);
        }

        public void SetMusicTagsFading(Int32 fadeTime, bool onlyOnChange)
        {
            m_PlayingControl.SetMusicTagFading(fadeTime, onlyOnChange);
        }

        public void SetPlayMusicOnAllSpeakers(bool onAllSpeakers)
        {
            m_PlayingControl.SetPlayMusicOnAllSpeakers(onAllSpeakers);
        }

        public void SetFadingOnPreviousNext(int fadeMode, int fadeTime)
        {
            m_PlayingControl.SetFadingOnPreviousNext(fadeMode != 0, fadeMode == 2, fadeTime);
        }

        private bool m_WasConnected = false;

        private void InformClientOfEverything()
        {
            m_Network.InformClientOfEverything(m_PlayingControl.GlobalVolume, m_PlayingControl.MusicVolume,
                m_PlayingControl.SoundVolume, m_PlayingControl.CurrentMode, MusicInfo.GetInfo(m_PlayingControl.CurrentMusicElement),
                m_PlayingControl.CurrentModeElements, m_Project,
                m_PlayingControl.CurrentMusicList, m_PlayingControl.MusicRepeat,
                m_TagLanguageId, new List<int>(m_PlayingControl.GetCurrentMusicTags()), m_PlayingControl.GetMusicTagCategoriesCombination(),
                Settings.Settings.Instance.TagMusicFadeTime, Settings.Settings.Instance.TagMusicFadeOnlyOnChange,
                Settings.Settings.Instance.PlayMusicOnAllSpeakers,
                Settings.Settings.Instance.ButtonMusicFadeMode, Settings.Settings.Instance.ButtonMusicFadeTime);
        }

        public void StateRequested()
        {
            if (m_Closed)
                return;
            Ui.Post(() =>
            {
                if (!m_Closed && m_Network != null)
                    InformClientOfEverything();
            });
        }

        private void UpdateClientData()
        {
            if (m_Closed)
                return;
            UpdateClientState();
            if (m_Network.ClientConnected)
            {
                InformClientOfEverything();
                m_WasConnected = true;
            }
            else
            {
                if (m_HideToTray && m_WasConnected)
                {
                    Close();
                }
            }
        }

        private void QrCodeFlyout_Opening(object sender, EventArgs e)
        {
            byte[] png = Ares.Players.Web.WebNetwork.GetControllerQrPng(8);
            using (var stream = new System.IO.MemoryStream(png))
            {
                var old = qrCodeImage.Source as IDisposable;
                qrCodeImage.Source = new Avalonia.Media.Imaging.Bitmap(stream);
                old?.Dispose();
            }
        }

        private void NetworkSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            _ = ShowSettingsDialog(1);
        }

        private void ExitMenuItem_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ExtrasMenuItem_SubmenuOpened(object sender, RoutedEventArgs e)
        {
            messagesMenuItem.IsChecked = m_MessagesWindow != null;
        }

        private void MessagesMenuItem_Click(object sender, RoutedEventArgs e)
        {
            ToggleMessagesWindow();
        }

        private void RecentMenuItem_SubmenuOpened(object sender, RoutedEventArgs e)
        {
            var items = new List<MenuItem>();
            foreach (RecentFiles.ProjectEntry projectEntry in Ares.Settings.Settings.Instance.RecentFiles.GetFiles())
            {
                var item = new MenuItem { Header = projectEntry.ProjectName, Tag = projectEntry };
                ToolTip.SetTip(item, projectEntry.FilePath);
                item.Click += RecentItem_Click;
                items.Add(item);
            }
            recentMenuItem.ItemsSource = items;
        }

        void RecentItem_Click(object sender, RoutedEventArgs e)
        {
            OpenProject(((sender as MenuItem).Tag as RecentFiles.ProjectEntry).FilePath, false);
        }

        private async void Player_Opened(object sender, EventArgs e)
        {
            if (m_HideToTray && m_FirstShow)
            {
                Hide();
            }
            m_FirstShow = false;

            foreach (String warning in Program.StartupWarnings)
            {
                await ShowMessage(warning, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            m_BasicSettings = new BasicSettings();
            await ReadSettings();
            showKeysMenuItem.IsChecked = Settings.Settings.Instance.ShowKeysInButtons;
            globalKeyHookItem.IsChecked = Settings.Settings.Instance.GlobalKeyHook;
            if (Settings.Settings.Instance.GlobalKeyHook)
            {
                if (!m_GlobalKeyHook.Start())
                    globalKeyHookItem.IsChecked = false;
            }
            Messages.Instance.MessageReceived += new MessageReceivedHandler(MessageReceived);

            if (m_Arguments.UdpPort > 0)
                Settings.Settings.Instance.UdpPort = m_Arguments.UdpPort;
            if (m_Arguments.TcpPort > 0)
                Settings.Settings.Instance.TcpPort = m_Arguments.TcpPort;
            if (m_Arguments.DeviceIndex != -2)
                Settings.Settings.Instance.OutputDeviceIndex = m_Arguments.DeviceIndex;

            if (Settings.Settings.Instance.OutputDeviceIndex != -1)
            {
                await SetOutputDevice();
            }

            String projectName = m_Arguments.ProjectName;
            if (!String.IsNullOrEmpty(projectName))
            {
                if (projectName.EndsWith(".apkg", StringComparison.InvariantCultureIgnoreCase))
                    ImportProject(projectName, false);
                else
                    OpenProject(projectName, false);
            }
            else if (Ares.Settings.Settings.Instance.RecentFiles.GetFiles().Count > 0)
            {
                OpenProject(Ares.Settings.Settings.Instance.RecentFiles.GetFiles()[0].FilePath, false);
            }
            else
            {
                projectNameLabel.Text = m_Project != null ? m_Project.Title : StringResources.NoOpenedProject;
                this.Title = String.Format(StringResources.AresPlayer, projectNameLabel.Text);
            }
            m_Network = new Networks(this, Settings.Settings.Instance.UseLegacyNetwork, Settings.Settings.Instance.UseWebNetwork);
            m_Network.InitConnectionData();
            if (Settings.Settings.Instance.UseWebNetwork || Settings.Settings.Instance.UseLegacyNetwork)
            {
                m_Network.StartUdpBroadcast();
            }
            UpdateClientState();
            m_BroadCastTimer.Tick += BroadCastTimer_Tick;
            m_BroadCastTimer.Start();
            m_Network.ListenForClient();
            m_UpdateTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            m_UpdateTimer.Tick += UpdateTimer_Tick;
            m_UpdateTimer.Start();
            m_FileSystemWatcher.Changed += FileSystemWatcher_Changed;
            if (Settings.Settings.Instance.CheckForUpdate)
            {
                Ares.Online.OnlineOperations.CheckForUpdate(this, false);
            }
        }

        private void HelpOnlineMenuItem_Click(object sender, RoutedEventArgs e)
        {
            Ares.Online.OnlineOperations.ShowHelppage(StringResources.HelpPage, this);
        }

        private void CheckForUpdateMenuItem_Click(object sender, RoutedEventArgs e)
        {
            Ares.Online.OnlineOperations.CheckForUpdate(this, true);
        }

        private async void ImportMenuItem_Click(object sender, RoutedEventArgs e)
        {
            StopAllPlaying();
            String fileName = await Ui.OpenFile(this, null, UIStrings.Player_importFileDialog_Filter, null);
            if (fileName == null)
                return;
            ImportProject(fileName, false);
        }

        private class MessageBoxProvider : Ares.ModelInfo.IMessageBoxProvider
        {
            private readonly Window m_Owner;

            public MessageBoxProvider(Window owner)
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

        class GUIAndNetworkProgressMonitor : ModelInfo.IProgressMonitor
        {
            private ModelInfo.IProgressMonitor mGUIMonitor;
            private INetwork mNetwork;
            private double mPercent;

            public GUIAndNetworkProgressMonitor(ModelInfo.IProgressMonitor guiMonitor, INetwork network)
            {
                mGUIMonitor = guiMonitor;
                mNetwork = network;
                mPercent = 0;
            }

            public bool Canceled
            {
                get
                {
                    return mGUIMonitor.Canceled;
                }
            }

            public void IncreaseProgress(double percent)
            {
                mGUIMonitor.IncreaseProgress(percent);
                mPercent += percent;
                mNetwork.InformClientOfImportProgress((int)mPercent, String.Empty);
            }

            public void IncreaseProgress(double percent, string text)
            {
                mGUIMonitor.IncreaseProgress(percent, text);
                mPercent += percent;
                mNetwork.InformClientOfImportProgress((int)mPercent, text);
            }

            public void SetIndeterminate(string text)
            {
                mGUIMonitor.SetIndeterminate(text);
                mNetwork.InformClientOfImportProgress(-1, text);
            }

            public void SetProgress(int percent, string text)
            {
                mGUIMonitor.SetProgress(percent, text);
                mPercent = percent;
                mNetwork.InformClientOfImportProgress(percent, text);
            }
        }

        private async void ImportProject(String fileName, bool controllerRequest)
        {
            if (Ui.InvokeRequired)
            {
                Ui.Post(() => ImportProject(fileName, controllerRequest));
                return;
            }
            String defaultProjectName = fileName;
            if (defaultProjectName.EndsWith(".apkg"))
            {
                defaultProjectName = defaultProjectName.Substring(0, defaultProjectName.Length - 5);
            }
            defaultProjectName = defaultProjectName + ".ares";
            String projectFileName = defaultProjectName;
            if (!controllerRequest)
            {
                projectFileName = await Ui.SaveFile(this, null, UIStrings.Player_saveFileDialog_Filter, "ares", defaultProjectName);
                if (projectFileName == null)
                    return;
            }

            Ares.CommonGUI.ProgressMonitor monitor = new Ares.CommonGUI.ProgressMonitor(this, StringResources.Importing);
            GUIAndNetworkProgressMonitor monitor2 = new GUIAndNetworkProgressMonitor(monitor, m_Network);
            Ares.ModelInfo.Importer.Import(monitor2, fileName, projectFileName, controllerRequest, new MessageBoxProvider(this), (error, cancelled) =>
            {
                monitor.Close();
                if (error != null)
                {
                    if (controllerRequest)
                    {
                        m_Network.ErrorOccurred(-1, String.Format(StringResources.LoadError, error.Message));
                    }
                    else
                    {
                        _ = ShowError(String.Format(StringResources.ImportError, error.Message));
                    }
                }
                else if (!cancelled)
                {
                    OpenProject(projectFileName, controllerRequest);
                }
            });
        }

        private void ModesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!m_Listen)
                return;
            if (modesList.SelectedIndex > 1 && m_Project != null && (modesList.SelectedIndex - 2) < m_Project.GetModes().Count)
            {
                m_PlayingControl.SetMode(m_Project.GetModes()[modesList.SelectedIndex - 2]);
            }
            m_Listen = false;
            UpdateElementsPanel();
            m_Listen = true;
        }

        private void MusicList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!m_Listen || musicList.SelectedIndex < 0)
                return;
            IMusicList list = Ares.Data.DataModule.ElementRepository.GetElement(m_PlayingControl.CurrentMusicList) as IMusicList;
            var elements = list != null ? list.GetFileElements() : null;
            if (elements != null && musicList.SelectedIndex < elements.Count)
            {
                m_PlayingControl.SelectMusicElement(elements[musicList.SelectedIndex].Id);
            }
        }

        private void ShowKeysMenuItem_Click(object sender, RoutedEventArgs e)
        {
            Settings.Settings.Instance.ShowKeysInButtons = showKeysMenuItem.IsChecked;
            Settings.Settings.Instance.Commit();
            m_Listen = false;
            UpdateModesList();
            m_Listen = true;
        }

        private void GlobalKeyHookItem_Click(object sender, RoutedEventArgs e)
        {
            bool global = globalKeyHookItem.IsChecked;
            if (global)
            {
                global = m_GlobalKeyHook.Start();
                globalKeyHookItem.IsChecked = global;
            }
            else
            {
                m_GlobalKeyHook.Stop();
            }
            Settings.Settings.Instance.GlobalKeyHook = global;
            Settings.Settings.Instance.Commit();
        }

        private void RepeatButton_Click(object sender, RoutedEventArgs e)
        {
            m_PlayingControl.SetRepeatCurrentMusic(!m_PlayingControl.MusicRepeat);
        }

        private void MusicTagCategoryBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (m_TagsControlsActive && musicTagCategoryBox.SelectedIndex >= 0)
            {
                m_LastTagCategoryId = m_MusicTagCategories[musicTagCategoryBox.SelectedIndex].Id;
                UpdateElementsPanel();
            }
        }

        private void ClearTagsButton_Click(object sender, RoutedEventArgs e)
        {
            if (m_TagsControlsActive)
            {
                m_PlayingControl.RemoveAllMusicTags();
            }
        }

        private bool commitFading = true;

        private void TagFadeUpDown_ValueChanged(object sender, NumericUpDownValueChangedEventArgs e)
        {
            int fadeTime = (int)(tagFadeUpDown.Value ?? 0);
            if (commitFading)
            {
                Settings.Settings.Instance.TagMusicFadeTime = fadeTime;
                Settings.Settings.Instance.Commit();
                if (m_PlayingControl != null)
                {
                    m_PlayingControl.SetMusicTagFading(fadeTime, Settings.Settings.Instance.TagMusicFadeOnlyOnChange);
                }
            }
        }

        private void FadeOnlyOnChangeBox_IsCheckedChanged(object sender, RoutedEventArgs e)
        {
            bool value = fadeOnlyOnChangeBox.IsChecked == true;
            if (commitFading)
            {
                Settings.Settings.Instance.TagMusicFadeOnlyOnChange = value;
                Settings.Settings.Instance.Commit();
                if (m_PlayingControl != null)
                {
                    m_PlayingControl.SetMusicTagFading(Settings.Settings.Instance.TagMusicFadeTime, value);
                }
            }
        }

        private void TagCategoryCombinationBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (m_TagsControlsActive && m_PlayingControl != null && tagCategoryCombinationBox.SelectedIndex >= 0)
            {
                m_PlayingControl.SetMusicTagCategoriesCombination((Data.TagCategoryCombination)tagCategoryCombinationBox.SelectedIndex);
            }
        }

        private bool m_UpdateCategoryCombinationBox = true;

        private void TagCategoryCombinationBox_DropDownOpened(object sender, EventArgs e)
        {
            m_UpdateCategoryCombinationBox = false;
        }

        private void TagCategoryCombinationBox_DropDownClosed(object sender, EventArgs e)
        {
            m_UpdateCategoryCombinationBox = true;
        }

        private void WebAddressLabel_Click(object sender, RoutedEventArgs e)
        {
            String url = webAddressLabel.Content as String;
            if (!String.IsNullOrEmpty(url))
            {
                _ = Ares.Online.OnlineOperations.OpenUrl(this, url, StringResources.OpenUrlError);
            }
        }
    }
}
