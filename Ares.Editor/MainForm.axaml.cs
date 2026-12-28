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
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Ares.CommonGUI;
using Ares.Settings;
using Ares.Editor.Plugins;
using Ares.Editor.AudioSourceSearch;

namespace Ares.Editor
{
    public partial class MainForm : Window, ErrorWindow.IErrorWindowClient, IFileExplorerParent, ElementEditors.IFileTagsEditorParent
    {
        private Ares.Ipc.ApplicationInstance m_Instance;

        private PluginManager m_PluginManager;

        private EditorDock m_Dock;

        private bool m_CloseConfirmed;

        public MainForm()
        {
            InitializeComponent();
        }

        public MainForm(Ares.Ipc.ApplicationInstance instance, String projectName)
        {
            m_Instance = instance;
            m_PluginManager = new Plugins.PluginManager();

            PrepareModelChecks();
            InitializeComponent();
            m_Dock = new EditorDock(dockPanel, UIStrings.MainForm_NoOpenEditors);
            m_Instance.ProjectOpenAction = (projectName2, projectPath) => Ui.Post(() => OpenProjectFromRequest(projectName2, projectPath));
            m_Instance.ActivateAction = () => Ui.Post(() => Activate());
            m_ProjectName = projectName;
            WireEvents();
            FitIntoScreen();
        }

        /// <summary>
        /// The default size (see MainForm.axaml) leaves room for the editors and the explorers' tabs;
        /// on a smaller screen the window starts maximized instead.
        /// </summary>
        private void FitIntoScreen()
        {
            var screen = Screens?.Primary;
            if (screen == null)
                return;
            var area = screen.WorkingArea.ToRect(screen.Scaling);
            if (area.Width < Width || area.Height < Height)
            {
                WindowState = WindowState.Maximized;
            }
        }

        private void WireEvents()
        {
            newToolStripMenuItem.Click += newToolStripMenuItem_Click;
            openToolStripMenuItem.Click += openToolStripMenuItem_Click;
            importToolStripMenuItem.Click += importToolStripMenuItem_Click;
            saveToolStripMenuItem.Click += saveToolStripMenuItem_Click;
            saveAsToolStripMenuItem.Click += saveAsToolStripMenuItem_Click;
            exportToolStripMenuItem.Click += exportToolStripMenuItem_Click;
            recentMenuItem.SubmenuOpened += recentMenuItem_DropDownOpening;
            exitToolStripMenuItem.Click += exitToolStripMenuItem_Click;
            editMenu.SubmenuOpened += editMenu_DropDownOpening;
            undoToolStripMenuItem.Click += undoToolStripMenuItem_Click;
            redoToolStripMenuItem.Click += redoToolStripMenuItem_Click;
            viewToolStripMenuItem.SubmenuOpened += viewToolStripMenuItem_DropDownOpened;
            projectExplorerToolStripMenuItem.Click += projectExplorerToolStripMenuItem_Click;
            fileExplorerToolStripMenuItem.Click += fileExplorerToolStripMenuItem_Click;
            soundFileExplorerToolStripMenuItem.Click += soundFileExplorerToolStripMenuItem_Click;
            volumesToolStripMenuItem.Click += volumesToolStripMenuItem_Click;
            projectErrorsToolStripMenuItem.Click += projectErrorsToolStripMenuItem_Click;
            audioSourceSearchToolStripMenuItem.Click += audioSourceSearchToolStripMenuItem_Click;
            tagsMenuItem.Click += tagsMenuItem_Click;
            usedKeysToolStripMenuItem.Click += usedKeysToolStripMenuItem_Click;
            usedFilesToolStripMenuItem.Click += usedFilesToolStripMenuItem_Click;
            extrasToolStripMenuItem.SubmenuOpened += extrasToolStripMenuItem_DropDownOpening;
            startPlayerToolStripMenuItem.Click += startPlayerToolStripMenuItem_Click;
            stopAllToolStipMenuItem.Click += toolStripMenuItem1_Click;
            settingsToolStripMenuItem.Click += settingsToolStripMenuItem_Click;
            helpOnlineToolStripMenuItem.Click += helpOnlineToolStripMenuItem_Click;
            toolStripMenuItem2.Click += toolStripMenuItem2_Click;
            checkForUpdateToolStripMenuItem.Click += checkForUpdateToolStripMenuItem_Click;
            toolStripMenuItem1.Click += toolStripMenuItem1_Click_1;
            showTipsMenuItem.Click += showTipsMenuItem_Click;
            aboutToolStripMenuItem.Click += aboutToolStripMenuItem_Click;
            newButton.Click += newButton_Click;
            openButton.Click += openButton_Click;
            saveButton.Click += saveButton_Click;
            undoButton.Click += undoButton_Click;
            redoButton.Click += redoButton_Click;
            stopButton.Click += stopButton_Click;
            Opened += MainForm_Load;
            Closing += MainForm_FormClosing;
            Closed += (s, e) => Shutdown();
            AddHandler(KeyDownEvent, MainForm_KeyDown, RoutingStrategies.Tunnel);
        }

        private void PrepareModelChecks()
        {
            Ares.ModelInfo.ModelChecks.Instance.AddCheck(new Ares.CommonGUI.KeyChecks());
        }

        private void SettingsChanged(object sender, Settings.Settings.SettingsEventArgs e)
        {
            Ui.InvokeOrPost(() => SettingsChanged(e.FundamentalChange));
        }

        private void SettingsChanged(bool fundamentalChange)
        {
            Ui.ApplyAppearance(Ares.Settings.Settings.Instance.Appearance);
            Actions.Playing.Instance.SetDirectories(Ares.Settings.Settings.Instance.MusicDirectory, Ares.Settings.Settings.Instance.SoundDirectory);
            Actions.FilesWatcher.Instance.SetDirectories(Ares.Settings.Settings.Instance.MusicDirectory, Ares.Settings.Settings.Instance.SoundDirectory);
            Tags.TagsModule.GetTagsDB().FilesInterface.CloseDatabase();
            LoadTagsDB();
            // The file watcher reports no change when it is set up for the first time
            // (settings dialog at the first start), so check the explorers directly.
            foreach (FileExplorer explorer in m_FileExplorers)
            {
                explorer?.ReFillTreeIfDirectoryChanged();
            }
        }

        private void LoadTagsDB()
        {
            try
            {
                Ares.Tags.ITagsDBFiles tagsDBFiles = Ares.Tags.TagsModule.GetTagsDB().FilesInterface;
                String path = System.IO.Path.Combine(Ares.Settings.Settings.Instance.MusicDirectory, tagsDBFiles.DefaultFileName);
                tagsDBFiles.OpenOrCreateDatabase(path);
                Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                ShowError(String.Format(StringResources.TagsDbError, ex.Message));
            }
        }

        private Task<DialogResult> ShowError(String message)
        {
            return MessageBoxes.Show(this, message, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void Shutdown()
        {
            Actions.FilesWatcher.Instance.DeInit();
            Settings.Settings.Instance.SettingsChanged -= new EventHandler<Settings.Settings.SettingsEventArgs>(SettingsChanged);
            Settings.Settings.Instance.Shutdown();
            Tags.TagsModule.GetTagsDB().FilesInterface.CloseDatabase();
        }

        private void HandlePlayingError(Ares.Data.IElement element, String errorMessage)
        {
            if (element is Ares.Data.IFileElement)
            {
                errorMessage += "\n";
                errorMessage += String.Format(StringResources.FilePlayed, (element as Ares.Data.IFileElement).FilePath);
            }
            ShowError(errorMessage);
        }

        private async Task ShowSettingsDialog(int pageIndex)
        {
            CommonGUI.SettingsDialog dialog = new CommonGUI.SettingsDialog(Ares.Settings.Settings.Instance, m_BasicSettings);
            dialog.AddPage(new Dialogs.ToolsPageHost());
            dialog.AddPage(new Dialogs.OnlineDbPageHost());
            dialog.SetVisiblePage(pageIndex);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                SettingsChanged(true);
                WriteSettings();
            }
        }

        private void projectExplorerToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            ShowProjectExplorer();
        }

        private ProjectExplorer m_ProjectExplorer;

        private void ShowProjectExplorer()
        {
            if (m_ProjectExplorer == null)
            {
                m_ProjectExplorer = new ProjectExplorer();
                m_ProjectExplorer.SetProject(m_CurrentProject);
                m_ProjectExplorer.ShowHint = DockState.DockLeft;
                m_ProjectExplorer.Show(m_Dock);
            }
            else UpdateWindowState(m_ProjectExplorer);
            ActivateWindow(m_ProjectExplorer);
        }

        private ElementEditors.TagsEditor m_TagsEditor;

        private void ShowTagsEditor()
        {
            if (m_TagsEditor == null)
            {
                m_TagsEditor = new ElementEditors.TagsEditor();
                m_TagsEditor.SetProject(m_CurrentProject);
                m_TagsEditor.ShowHint = DockState.Document;
                m_TagsEditor.Show(m_Dock);
            }
            else UpdateWindowState(m_TagsEditor);
            ActivateWindow(m_TagsEditor);
        }

        private VolumeWindow m_VolumeWindow;

        private ErrorWindow m_ErrorWindow;

        private void UpdateWindowState(DockContent window)
        {
            m_Dock.ToggleVisible(window);
        }

        private void ActivateWindow(DockContent window)
        {
            if (!window.IsHidden)
            {
                window.Activate();
            }
        }

        private void ShowVolumeWindow()
        {
            if (m_VolumeWindow == null)
            {
                m_VolumeWindow = new VolumeWindow();
                m_VolumeWindow.ShowHint = DockState.DockBottom;
                m_VolumeWindow.Show(m_Dock);
            }
            else UpdateWindowState(m_VolumeWindow);
            ActivateWindow(m_VolumeWindow);
        }

        private void ShowErrorWindow()
        {
            if (m_ErrorWindow == null)
            {
                m_ErrorWindow = new ErrorWindow();
                m_ErrorWindow.Client = this;
                m_ErrorWindow.ShowHint = DockState.DockBottom;
                m_ErrorWindow.Show(m_Dock);
            }
            else UpdateWindowState(m_ErrorWindow);
            ActivateWindow(m_ErrorWindow);
        }

        private async void settingsToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            await ShowSettingsDialog(-1);
        }

        private BasicSettings m_BasicSettings;

        private void exitToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private async void MainForm_FormClosing(object sender, WindowClosingEventArgs e)
        {
            if (m_CloseConfirmed)
                return;
            // Asking whether to save the project needs a dialog: cancel and close again when done
            e.Cancel = true;
            if (!await UnloadProject())
                return;
            WriteSettings();
            m_CloseConfirmed = true;
            Close();
        }

        private void WriteSettings()
        {
            try
            {
                Ares.Settings.Settings.Instance.WindowLayout = m_Dock.SaveLayout();
                Ares.Settings.Settings.Instance.WriteToFile(m_BasicSettings.GetSettingsDir());
                m_BasicSettings.WriteToFile();
            }
            catch (Exception ex)
            {
                ShowError(String.Format(StringResources.WriteSettingsError, ex.Message));
            }
        }

        private void fileExplorerToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            ShowFileExplorer(FileType.Music);
        }

        private void audioSourceSearchToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            ShowAudioSourceSearch();
        }

        private FileExplorer[] m_FileExplorers = new FileExplorer[2];
        private AudioSourceSearchWindow m_AudioSourceSearch;

        private void ShowAudioSourceSearch()
        {
            if (m_AudioSourceSearch == null)
            {
                m_AudioSourceSearch = new AudioSourceSearchWindow(m_PluginManager);
                m_AudioSourceSearch.SetProject(m_CurrentProject);
                m_AudioSourceSearch.ShowHint = DockState.DockRight;
                m_AudioSourceSearch.Show(m_Dock);
            }
            else UpdateWindowState(m_AudioSourceSearch);
            ActivateWindow(m_AudioSourceSearch);
        }

        private void ShowFileExplorer(FileType fileType)
        {
            int index = (int)fileType;
            if (m_FileExplorers[index] == null)
            {
                m_FileExplorers[index] = new FileExplorer(fileType, this);
                m_FileExplorers[index].SetProject(m_CurrentProject);
                m_FileExplorers[index].ShowHint = DockState.DockRight;
                m_FileExplorers[index].Show(m_Dock);
            }
            else UpdateWindowState(m_FileExplorers[index]);
            ActivateWindow(m_FileExplorers[index]);
        }

        private Ares.Data.IProject m_CurrentProject;

        private async void newToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            await NewProject();
        }

        private void DoModelChecks()
        {
            Ares.ModelInfo.ModelChecks.Instance.CheckSynchronously(m_CurrentProject);
            if (Ares.ModelInfo.ModelChecks.Instance.GetErrorCount() > 0)
            {
                if (m_ErrorWindow == null)
                {
                    ShowErrorWindow();
                }
                else
                {
                    if (m_ErrorWindow.IsHidden)
                    {
                        UpdateWindowState(m_ErrorWindow);
                    }
                    m_ErrorWindow.Refill();
                }
            }
            else if (m_ErrorWindow != null)
            {
                m_ErrorWindow.Refill();
            }
        }

        private async Task NewProject()
        {
            String title = StringResources.NewProject;

            if (!await UnloadProject())
                return;

            m_CurrentProject = Ares.Data.DataModule.ProjectManager.CreateProject(title);
            try
            {
                m_CurrentProject.TagLanguageId = Ares.Tags.TagsModule.GetTagsDB().TranslationsInterface.GetIdOfCurrentUILanguage();
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                await ShowError(String.Format(StringResources.TagsDbError, ex.Message));
            }
            DoModelChecks();

            SetProjectInWindows();

            if (m_ProjectExplorer.IsHidden)
                ShowProjectExplorer();
            UpdateGUI();

            m_ProjectExplorer.InitNewProject();
        }

        private void SetProjectInWindows()
        {
            Ares.Editor.Actions.FilesWatcher.Instance.Project = m_CurrentProject;
            if (m_ProjectExplorer != null)
            {
                m_ProjectExplorer.SetProject(m_CurrentProject);
            }
            if (m_TagsEditor != null)
            {
                m_TagsEditor.SetProject(m_CurrentProject);
            }
            if (m_FileTagsEditor != null)
            {
                m_FileTagsEditor.SetProject(m_CurrentProject);
            }
            for (int i = 0; i < m_FileExplorers.Length; ++i)
            {
                if (m_FileExplorers[i] != null)
                {
                    m_FileExplorers[i].SetProject(m_CurrentProject);
                }
            }
            if (m_AudioSourceSearch != null)
            {
                m_AudioSourceSearch.SetProject(m_CurrentProject);
            }
        }

        void UpdateGUI()
        {
            String projectName = m_CurrentProject != null ? m_CurrentProject.Title : StringResources.NoOpenedProject;
            if (projectName == String.Empty)
                projectName = StringResources.NoProjectName;
            String title = String.Format(StringResources.AresEditorTitle, projectName);
            if (Actions.Actions.Instance.IsChanged)
                title += "*";
            this.Title = title;

            undoButton.IsEnabled = Actions.Actions.Instance.CanUndo && !Actions.Playing.Instance.IsPlaying;
            redoButton.IsEnabled = Actions.Actions.Instance.CanRedo && !Actions.Playing.Instance.IsPlaying;
            undoToolStripMenuItem.IsEnabled = undoButton.IsEnabled;
            redoToolStripMenuItem.IsEnabled = redoButton.IsEnabled;

            stopButton.IsEnabled = Actions.Playing.Instance.IsPlaying;
        }

        private async Task<bool> UnloadProject()
        {
            if (!await SaveCurrentProject())
                return false;

            if (m_CurrentProject != null)
            {
                foreach (DockContent document in m_Dock.Documents)
                {
                    if (!(document is ElementEditors.FileTagsEditor) && !(document is ElementEditors.TagsEditor))
                    {
                        document.Close();
                    }
                }
                Ares.ModelInfo.ModelChecks.Instance.CancelChecks();
                Ares.Data.DataModule.ProjectManager.UnloadProject(m_CurrentProject);
                m_CurrentProject = null;
                DoModelChecks();
                Actions.Actions.Instance.Clear();
                m_Instance.SetLoadedProject("-");
            }

            return true;
        }

        private async Task<bool> SaveCurrentProject()
        {
            if (m_CurrentProject != null && Actions.Actions.Instance.IsChanged)
            {
                DialogResult result = await MessageBoxes.Show(this, StringResources.ProjectChanged, StringResources.Ares, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                {
                    return await SaveProject();
                }
                else if (result == DialogResult.No)
                    return true;
                else
                    // cancel
                    return false;
            }
            else
                return true;
        }

        private async Task<bool> SaveProject()
        {
            if (m_CurrentProject == null)
                return true;
            if (String.IsNullOrEmpty(m_CurrentProject.FileName))
            {
                return await SaveProjectAs();
            }
            else
            {
                try
                {
                    Ares.Data.DataModule.ProjectManager.SaveProject(m_CurrentProject);
                    Actions.Actions.Instance.SetCurrentAsNoChange();
                    return true;
                }
                catch (Exception e)
                {
                    await ShowError(String.Format(StringResources.SaveError, e.Message));
                    return false;
                }
            }
        }

        private Task<String> SelectProjectFileToSave(String suggestedPath)
        {
            return Ui.SaveFile(this, null, UIStrings.MainForm_saveFileDialog_Filter, "ares", suggestedPath);
        }

        private async Task<bool> SaveProjectAs()
        {
            if (m_CurrentProject == null)
                return true;
            String suggestedPath = null;
            if (!String.IsNullOrEmpty(m_CurrentProject.FileName))
            {
                suggestedPath = m_CurrentProject.FileName;
            }
            else if (!String.IsNullOrEmpty(m_CurrentProject.Title))
            {
                suggestedPath = m_CurrentProject.Title + ".ares";
            }
            String fileName = await SelectProjectFileToSave(suggestedPath);
            if (String.IsNullOrEmpty(fileName))
                return false;
            m_CurrentProject.FileName = fileName;
            bool result2 = await SaveProject();
            if (result2)
            {
                Ares.Settings.Settings.Instance.RecentFiles.AddFile(new RecentFiles.ProjectEntry(m_CurrentProject.FileName, m_CurrentProject.Title));
            }
            return result2;
        }

        private async void saveToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            await SaveProject();
        }

        private async void saveAsToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            await SaveProjectAs();
        }

        private async void openToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            await OpenProject();
        }

        private async Task OpenProject()
        {
            String fileName = await Ui.OpenFile(this, null, UIStrings.MainForm_openFileDialog_Filter, null);
            if (String.IsNullOrEmpty(fileName))
                return;
            if (!await OpenProject(fileName))
            {
                await ShowError(StringResources.OpenProjectError);
            }
        }

        private async void OpenProjectFromRequest(String projectName, String projectPath)
        {
            Activate();
            if (await MessageBoxes.Show(this, String.Format(StringResources.OpenProjectQuestion, projectName), StringResources.Ares, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                if (!await OpenProject(projectPath))
                {
                    await ShowError(StringResources.OpenProjectError);
                }
            }
        }

        private async Task<bool> OpenProject(String filePath)
        {
            if (!await UnloadProject())
                return true;

            bool result = true;
            try
            {
                m_CurrentProject = Ares.Data.DataModule.ProjectManager.LoadProject(filePath);
                Ares.Settings.Settings.Instance.RecentFiles.AddFile(new RecentFiles.ProjectEntry(m_CurrentProject.FileName, m_CurrentProject.Title));
            }
            catch (Ares.Data.InvalidProjectException)
            {
                m_CurrentProject = null;
                result = false;
            }
            catch (Exception e)
            {
                await ShowError(String.Format(StringResources.LoadError, e.Message));
                m_CurrentProject = null;
            }

            SetProjectInWindows();

            DoModelChecks();
            Ares.ModelInfo.ModelChecks.Instance.AdaptHiddenTags(m_CurrentProject);
            m_Instance.SetLoadedProject(filePath);
            UpdateGUI();
            return result;
        }

        private void Undo()
        {
            if (!undoButton.IsEnabled)
                return;
            try
            {
                Actions.Actions.Instance.Undo(m_CurrentProject);
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                ShowError(String.Format(StringResources.TagsDbError, ex.Message));
            }
        }

        private void Redo()
        {
            if (!redoButton.IsEnabled)
                return;
            try
            {
                Actions.Actions.Instance.Redo(m_CurrentProject);
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                ShowError(String.Format(StringResources.TagsDbError, ex.Message));
            }
        }

        private void undoToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            Undo();
        }

        private void redoToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            Redo();
        }

        private void editMenu_DropDownOpening(object sender, RoutedEventArgs e)
        {
            // The project explorer's edit commands for its selection follow undo and redo
            const int cNrOfStaticItems = 2;
            while (editMenu.Items.Count > cNrOfStaticItems)
            {
                editMenu.Items.RemoveAt(cNrOfStaticItems);
            }
            IList<Control> editItems = m_ProjectExplorer != null ? m_ProjectExplorer.CreateEditMenuItems() : null;
            if (editItems != null && editItems.Count > 0)
            {
                editMenu.Items.Add(new Separator());
                foreach (Control item in editItems)
                {
                    editMenu.Items.Add(item);
                }
            }
            undoToolStripMenuItem.IsEnabled = Actions.Actions.Instance.CanUndo && !Actions.Playing.Instance.IsPlaying;
            redoToolStripMenuItem.IsEnabled = Actions.Actions.Instance.CanRedo && !Actions.Playing.Instance.IsPlaying;
        }

        private void toolStripMenuItem1_Click(object sender, RoutedEventArgs e)
        {
            Actions.Playing.Instance.StopAll();
        }

        private void extrasToolStripMenuItem_DropDownOpening(object sender, RoutedEventArgs e)
        {
            settingsToolStripMenuItem.IsEnabled = !Actions.Playing.Instance.IsPlaying;
            stopAllToolStipMenuItem.IsEnabled = Actions.Playing.Instance.IsPlaying;
        }

        private void viewToolStripMenuItem_DropDownOpened(object sender, RoutedEventArgs e)
        {
            UpdateViewMenu();
        }

        private void UpdateViewMenu()
        {
            projectExplorerToolStripMenuItem.IsChecked = m_ProjectExplorer != null && !m_ProjectExplorer.IsHidden;
            fileExplorerToolStripMenuItem.IsChecked = m_FileExplorers[0] != null && !m_FileExplorers[0].IsHidden;
            soundFileExplorerToolStripMenuItem.IsChecked = m_FileExplorers[1] != null && !m_FileExplorers[1].IsHidden;
            audioSourceSearchToolStripMenuItem.IsChecked = m_AudioSourceSearch != null && !m_AudioSourceSearch.IsHidden;
            volumesToolStripMenuItem.IsChecked = m_VolumeWindow != null && !m_VolumeWindow.IsHidden;
            projectErrorsToolStripMenuItem.IsChecked = m_ErrorWindow != null && !m_ErrorWindow.IsHidden;
            tagsMenuItem.IsChecked = m_TagsEditor != null && !m_TagsEditor.IsHidden;
        }

        private void recentMenuItem_DropDownOpening(object sender, RoutedEventArgs e)
        {
            recentMenuItem.Items.Clear();
            foreach (RecentFiles.ProjectEntry projectEntry in Ares.Settings.Settings.Instance.RecentFiles.GetFiles())
            {
                MenuItem item = new MenuItem { Header = projectEntry.ProjectName, Tag = projectEntry };
                ToolTip.SetTip(item, projectEntry.FilePath);
                item.Click += recentItem_Click;
                recentMenuItem.Items.Add(item);
            }
        }

        async void recentItem_Click(object sender, RoutedEventArgs e)
        {
            if (!await OpenProject(((sender as MenuItem).Tag as RecentFiles.ProjectEntry).FilePath))
            {
                await ShowError(StringResources.OpenProjectError);
            }
        }

        private async void saveButton_Click(object sender, RoutedEventArgs e)
        {
            await SaveProject();
        }

        private async void openButton_Click(object sender, RoutedEventArgs e)
        {
            await OpenProject();
        }

        private async void newButton_Click(object sender, RoutedEventArgs e)
        {
            await NewProject();
        }

        private void undoButton_Click(object sender, RoutedEventArgs e)
        {
            Undo();
        }

        private void redoButton_Click(object sender, RoutedEventArgs e)
        {
            Redo();
        }

        private void stopButton_Click(object sender, RoutedEventArgs e)
        {
            Actions.Playing.Instance.StopAll();
        }

        private async void startPlayerToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            await StartPlayer();
        }

        private async Task StartPlayer()
        {
            if (!await SaveCurrentProject())
                return;
            String appDir = AppContext.BaseDirectory;
            String commandLine = System.IO.Path.Combine(appDir, OperatingSystem.IsWindows() ? "Ares.Player.exe" : "Ares.Player");
            try
            {
                Ares.Ipc.ApplicationInstance.CreateOrActivate("Ares.Player", commandLine,
                    m_CurrentProject != null ? m_CurrentProject.Title : "", m_CurrentProject != null ? m_CurrentProject.FileName : "");
            }
            catch (Exception ex)
            {
                await ShowError(String.Format(StringResources.PlayerStartError, ex.Message));
            }
        }

        private async void aboutToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            Ares.CommonGUI.AboutDialog dialog = new Ares.CommonGUI.AboutDialog();
            await dialog.ShowModal(this);
        }

        private void volumesToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            ShowVolumeWindow();
        }

        private String m_ProjectName;

        private async void MainForm_Load(object sender, EventArgs e)
        {
            m_BasicSettings = new BasicSettings();
            bool foundSettings = m_BasicSettings.ReadFromFile();
            bool hasSettings = Ares.Settings.Settings.Instance.Initialize(Ares.Settings.Settings.EditorID, foundSettings ? m_BasicSettings.GetSettingsDir() : null);
            Ui.ApplyAppearance(Ares.Settings.Settings.Instance.Appearance);
            // window layouts of older versions (DockPanelSuite) can't be read: then the default layout is used
            bool hasLayout = hasSettings && m_Dock.LoadLayout(Ares.Settings.Settings.Instance.WindowLayout);
            ShowProjectExplorer();
            ShowFileExplorer(FileType.Music);
            ShowFileExplorer(FileType.Sound);
            ShowAudioSourceSearch();
            ShowVolumeWindow();
            if (hasLayout)
            {
                m_Dock.ApplyLoadedLayout();
            }
            else
            {
                ActivateWindow(m_FileExplorers[0]);
                ActivateWindow(m_ProjectExplorer);
            }
            if (!hasSettings)
            {
                await MessageBoxes.Show(this, StringResources.NoSettings, StringResources.Ares);
                await ShowSettingsDialog(0);
            }
            LoadTagsDB();
            Settings.Settings.Instance.SettingsChanged += new EventHandler<Settings.Settings.SettingsEventArgs>(SettingsChanged);
            Actions.Actions.Instance.UpdateGUI = UpdateGUI;
            Actions.Playing.Instance.SetDirectories(Ares.Settings.Settings.Instance.MusicDirectory, Ares.Settings.Settings.Instance.SoundDirectory);
            Actions.FilesWatcher.Instance.SetDirectories(Ares.Settings.Settings.Instance.MusicDirectory, Ares.Settings.Settings.Instance.SoundDirectory);
            Actions.Playing.Instance.ErrorHandling = new Actions.Playing.ErrorHandler(HandlePlayingError);
            UpdateGUI();
            if (!String.IsNullOrEmpty(m_ProjectName))
            {
                if (m_ProjectName.EndsWith(".apkg", StringComparison.InvariantCultureIgnoreCase))
                {
                    await ImportProject(m_ProjectName);
                }
                else
                {
                    await OpenProject(m_ProjectName);
                }
            }
            else if (Ares.Settings.Settings.Instance.RecentFiles.GetFiles().Count > 0)
            {
                await OpenProject(Ares.Settings.Settings.Instance.RecentFiles.GetFiles()[0].FilePath);
            }
            foreach (String warning in Program.StartupWarnings)
            {
                await MessageBoxes.Show(this, warning, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            if (Settings.Settings.Instance.CheckForUpdate)
            {
                Ares.Online.OnlineOperations.CheckForUpdate(this, false);
                Ares.Online.OnlineOperations.CheckForNews(this, false);
            }
            if (Settings.Settings.Instance.ShowTipOfTheDay)
            {
                await ShowTipsOfTheDay();
            }
        }

        private async Task ShowTipsOfTheDay()
        {
            List<String> tips = TipsOfTheDay.GetTipsOfTheDay();
            int lastTip = Settings.Settings.Instance.LastTipOfTheDay;
            if (tips != null && tips.Count > 0)
            {
                ++lastTip;
                if (lastTip < 0 || lastTip >= tips.Count)
                    lastTip = 0;
                Dialogs.TipOfDayDialog dialog = new Dialogs.TipOfDayDialog();
                dialog.SetTips(tips, lastTip);
                await dialog.ShowModal(this);
            }
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyModifiers != KeyModifiers.None)
                return;
            switch (e.Key)
            {
                case Key.Escape:
                    if (Actions.Playing.Instance.IsPlaying)
                    {
                        Actions.Playing.Instance.StopAll();
                        e.Handled = true;
                    }
                    break;
                case Key.F5:
                    ShowTagsEditor();
                    e.Handled = true;
                    break;
                case Key.F6:
                    ShowProjectExplorer();
                    e.Handled = true;
                    break;
                case Key.F7:
                    ShowFileExplorer(FileType.Music);
                    e.Handled = true;
                    break;
                case Key.F8:
                    ShowFileExplorer(FileType.Sound);
                    e.Handled = true;
                    break;
                case Key.F9:
                    ShowVolumeWindow();
                    e.Handled = true;
                    break;
                case Key.F10:
                    ShowErrorWindow();
                    e.Handled = true;
                    break;
                case Key.F11:
                    ShowAudioSourceSearch();
                    e.Handled = true;
                    break;
                default:
                    break;
            }
        }

        private void projectErrorsToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            ShowErrorWindow();
        }

        public void MoveToElement(object element)
        {
            if (m_ProjectExplorer == null || m_ProjectExplorer.IsHidden)
            {
                ShowProjectExplorer();
            }
            m_ProjectExplorer.MoveToElement(element);
            ActivateWindow(m_ProjectExplorer);
        }

        private void helpOnlineToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            Ares.Online.OnlineOperations.ShowHelppage(StringResources.HelpPage, this);
        }

        private void checkForUpdateToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            Ares.Online.OnlineOperations.CheckForUpdate(this, true);
        }

        private void soundFileExplorerToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            ShowFileExplorer(FileType.Sound);
        }

        private async Task ShowTextFile(String path)
        {
            if (!await Ui.LaunchFile(this, path))
            {
                await ShowError(String.Format(StringResources.WriteFileListError, path));
            }
        }

        private async void usedFilesToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (m_CurrentProject == null)
                return;
            ModelInfo.FileLists lists = new ModelInfo.FileLists();
            try
            {
                String tempFileName = System.IO.Path.GetTempFileName() + ".txt";
                using (System.IO.StreamWriter writer = new System.IO.StreamWriter(tempFileName))
                {
                    foreach (String path in lists.GetAllFilePaths(m_CurrentProject).OrderBy(x => x))
                    {
                        writer.WriteLine(path);
                    }
                    writer.Flush();
                }
                await ShowTextFile(tempFileName);
            }
            catch (Exception ex)
            {
                await ShowError(String.Format(StringResources.WriteFileListError, ex.Message));
            }
        }

        private async void usedKeysToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (m_CurrentProject == null)
                return;
            try
            {
                String tempFileName = System.IO.Path.GetTempFileName() + ".txt";
                using (System.IO.StreamWriter writer = new System.IO.StreamWriter(tempFileName))
                {
                    foreach (Data.IMode mode in m_CurrentProject.GetModes())
                    {
                        String modeKey = mode.KeyCode != 0 ? Ares.Data.KeyNames.GetName(mode.KeyCode) : StringResources.NoKey;
                        String line = modeKey + " - " + mode.Title;
                        writer.WriteLine(line);
                        writer.WriteLine(new String('=', line.Length));
                        foreach (Data.IModeElement element in mode.GetElements())
                        {
                            String keyString = element.Trigger != null && element.Trigger.TriggerType == Data.TriggerType.Key ?
                                Ares.Data.KeyNames.GetName(((Data.IKeyTrigger)element.Trigger).KeyCode) : StringResources.NoKey;
                            writer.WriteLine(keyString + " - " + element.Title);
                        }
                        writer.WriteLine();
                    }
                    writer.WriteLine(StringResources.General);
                    writer.WriteLine();
                    writer.Flush();
                }
                await ShowTextFile(tempFileName);
            }
            catch (Exception ex)
            {
                await ShowError(String.Format(StringResources.WriteFileListError, ex.Message));
            }
        }

        private async void exportToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (m_CurrentProject == null)
                return;
            // the package takes the project file from disk, so save unsaved changes first
            if ((m_CurrentProject.Changed || Actions.Actions.Instance.IsChanged) && !await SaveProject())
                return;
            if (String.IsNullOrEmpty(m_CurrentProject.FileName))
                return;

            String exportFileName = m_CurrentProject.FileName;
            if (exportFileName.EndsWith(".ares", StringComparison.InvariantCultureIgnoreCase))
            {
                exportFileName = exportFileName.Substring(0, exportFileName.Length - 5);
            }
            exportFileName = exportFileName + ".apkg";

            String targetFileName = await Ui.SaveFile(this, null, UIStrings.MainForm_exportFileDialog_Filter, "apkg", exportFileName);
            if (String.IsNullOrEmpty(targetFileName))
                return;

            Ares.CommonGUI.ProgressMonitor monitor = new Ares.CommonGUI.ProgressMonitor(this, StringResources.Exporting);
            Ares.ModelInfo.Exporter.Export(monitor, m_CurrentProject, m_CurrentProject.FileName, targetFileName, error =>
            {
                monitor.Close();
                if (error != null)
                {
                    ShowError(String.Format(StringResources.ExportError, error.Message));
                }
            });
        }

        private async void importToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            String fileName = await Ui.OpenFile(this, null, UIStrings.MainForm_importFileDialog_Filter, null);
            if (String.IsNullOrEmpty(fileName))
                return;
            if (!await UnloadProject())
                return;
            await ImportProject(fileName);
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

        private async Task ImportProject(String fileName)
        {
            String defaultProjectName = fileName;
            if (defaultProjectName.EndsWith(".apkg"))
            {
                defaultProjectName = defaultProjectName.Substring(0, defaultProjectName.Length - 5);
            }
            defaultProjectName = defaultProjectName + ".ares";
            String projectFileName = await SelectProjectFileToSave(defaultProjectName);
            if (String.IsNullOrEmpty(projectFileName))
                return;

            Ares.Editor.Actions.FilesWatcher.Instance.Enabled = false;
            Ares.CommonGUI.ProgressMonitor monitor = new Ares.CommonGUI.ProgressMonitor(this, StringResources.Importing);
            Ares.ModelInfo.Importer.Import(monitor, fileName, projectFileName, false, new MessageBoxProvider(this), async (error, cancelled) =>
            {
                monitor.Close();
                Ares.Editor.Actions.FilesWatcher.Instance.Enabled = true;
                if (error != null)
                {
                    await ShowError(String.Format(StringResources.ImportError, error.Message));
                }
                else if (!cancelled)
                {
                    if (!await OpenProject(projectFileName))
                    {
                        await ShowError(StringResources.ImportNoProject);
                    }
                }
            });
        }

        public async System.Threading.Tasks.Task SetEditor()
        {
            await ShowSettingsDialog(1);
        }

        private ElementEditors.FileTagsEditor m_FileTagsEditor;

        public void ShowFileTagsEditor(IList<String> selectedFiles)
        {
            if (m_FileTagsEditor == null)
            {
                m_FileTagsEditor = new ElementEditors.FileTagsEditor();
                m_FileTagsEditor.SetParent(this);
                m_FileTagsEditor.SetProject(m_CurrentProject);
                m_FileTagsEditor.SetFiles(selectedFiles);
                m_FileTagsEditor.ShowHint = DockState.Document;
                m_FileTagsEditor.Show(m_Dock);
            }
            else if (m_FileTagsEditor.IsHidden)
            {
                m_FileTagsEditor.Show(m_Dock);
            }
            ActivateWindow(m_FileTagsEditor);
        }

        public void SetSelectedFiles(IList<String> selectedFiles)
        {
            m_SelectedFiles = selectedFiles;
            if (m_FileTagsEditor != null)
            {
                m_FileTagsEditor.SetFiles(selectedFiles);
            }
        }

        private IList<String> m_SelectedFiles;

        public async System.Threading.Tasks.Task SetOnlineUserId()
        {
            await ShowSettingsDialog(2);
        }

        private void tagsMenuItem_Click(object sender, RoutedEventArgs e)
        {
            ShowTagsEditor();
        }

        private void toolStripMenuItem1_Click_1(object sender, RoutedEventArgs e)
        {
            Ares.Online.OnlineOperations.CheckForNews(this, true);
        }

        private void toolStripMenuItem2_Click(object sender, RoutedEventArgs e)
        {
            Ares.Online.OnlineOperations.ShowHelppage(StringResources.ForumPage, this);
        }

        private async void showTipsMenuItem_Click(object sender, RoutedEventArgs e)
        {
            await ShowTipsOfTheDay();
        }
    }
}
