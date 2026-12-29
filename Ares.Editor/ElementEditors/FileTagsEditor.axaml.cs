/*
 Copyright (c) 2015  [Joerg Ruedenauer]
 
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
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Ares.CommonGUI;
using System.Threading.Tasks;

using Ares.Tags;

namespace Ares.Editor.ElementEditors
{
    public partial class FileTagsEditor : DockContent
    {
        public FileTagsEditor()
        {
            HideOnClose = true;
            InitializeComponent();
            Text = UIStrings.FileTagsEditor_Title;
            languageBox.SelectionChanged += languageBox_SelectedIndexChanged;
            tagsBox.ItemCheck += tagsBox_ItemCheck;
            categoriesBox.SelectionChanged += categoriesBox_SelectedIndexChanged;
            addTagButton.Click += addTagButton_Click;
            downloadButton.Click += downloadButton_Click;
            shareButton.Click += shareButton_Click;
            confirmButton.Click += confirmButton_Click;
            id3Button.Click += id3Button_Click;
            musicBrainzButton.Click += musicBrainzButton_Click;
            findInDBButton.Click += findInDBButton_Click;
            Ares.Editor.Actions.TagChanges.Instance.TagsDBChanged += new EventHandler<EventArgs>(TagsDBChanged);
        }

        protected override void OnClosed()
        {
            Ares.Editor.Actions.TagChanges.Instance.TagsDBChanged -= new EventHandler<EventArgs>(TagsDBChanged);
            base.OnClosed();
        }

        public override string PersistString
        {
            get { return "FileTagsEditor"; }
        }

        private async void id3Button_Click(object sender, RoutedEventArgs e)
        {
            Dialogs.AddID3TagsDialog dialog = new Dialogs.AddID3TagsDialog();
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                bool interpret = dialog.Interpret;
                bool album = dialog.Album;
                bool genre = dialog.Genre;
                bool mood = dialog.Mood;
                if (!interpret && !album && !genre && !mood)
                    return;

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

                var tokenSource = new System.Threading.CancellationTokenSource();
                Ares.CommonGUI.ProgressMonitorBase monitor = new TaskProgressMonitor(this, StringResources.ExtractingTags, tokenSource);

                var task = Ares.TagsImport.TagExtractor.ExtractTagsAsync(monitor, m_Files, Ares.Settings.Settings.Instance.MusicDirectory, languageId, interpret, album, genre, mood, tokenSource.Token);
                _ = task.ContinueWith((task2) =>
                {
                    monitor.Close();
                    if (task.Exception != null)
                    {
                        TaskHelpers.HandleTaskException(this, task.Exception, StringResources.TagExtractionError);
                    }
                    else
                    {
                        Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                        UpdateAll();
                    }
                }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.None, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
            }
        }

        private void confirmButton_Click(object sender, RoutedEventArgs e)
        {
            Ares.Tags.TagsModule.GetTagsDB().WriteInterface.ConfirmTags(m_Files);
            confirmButton.IsEnabled = Ares.Tags.TagsModule.GetTagsDB().WriteInterface.CanConfirmTags(m_Files);
        }

        private async void shareButton_Click(object sender, RoutedEventArgs e)
        {
            String user = Settings.Settings.Instance.OnlineDBUserId;
            if (String.IsNullOrEmpty(user))
            {
                DialogResult res = await MessageBoxes.Show(this, StringResources.OnlineDbUserIdRequired, StringResources.Ares, MessageBoxButtons.OKCancel);
                if (res == DialogResult.OK)
                {
                    await m_Parent.SetOnlineUserId();
                    user = Settings.Settings.Instance.OnlineDBUserId;
                }
            }
            if (String.IsNullOrEmpty(user))
            {
                // cancelled or didn't set a user name
                return;
            }

            bool includeLog = Settings.Settings.Instance.ShowDialogAfterUpload;

            System.Threading.CancellationTokenSource tokenSource = new System.Threading.CancellationTokenSource();
            TaskProgressMonitor monitor = new TaskProgressMonitor(this, StringResources.SharingTags, tokenSource);
            monitor.IncreaseProgress(0.1, StringResources.ExtractingMusicIds);
            List<String> usedFiles = new List<String>();
            var readIf = Ares.Tags.TagsModule.GetTagsDB().GetReadInterfaceByLanguage(m_LanguageId);
            foreach (String file in m_Files)
            {
                if (readIf.GetTagsForFile(file).Count > 0)
                {
                    usedFiles.Add(file);
                }
            }
            var task = Ares.TagsImport.MusicIdentification.UpdateMusicIdentificationAsync(monitor, usedFiles, Ares.Settings.Settings.Instance.MusicDirectory, tokenSource.Token);
            var task2 = task.ContinueWith((t) =>
            {
                return Ares.TagsImport.GlobalDbUpload.UploadTagsAsync(monitor, usedFiles, user, includeLog, tokenSource.Token);
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.NotOnFaulted, System.Threading.Tasks.TaskScheduler.Default).Unwrap();
            
            _ = task2.ContinueWith((t) =>
            {
                monitor.Close();
                if (includeLog)
                {
                    try
                    {
                        String log = task2.Result;
                        var dialog = new Dialogs.OnlineDbResultDialog();
                        dialog.Log = log;
                        dialog.SetIsUpload(usedFiles.Count, task.Result);
                        _ = dialog.ShowModal(this);
                    }
                    catch (AggregateException)
                    {
                    }
                }
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.NotOnFaulted, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
            
            _ = task.ContinueWith((t) =>
            {
                monitor.Close();
                if (t.Exception != null)
                {
                    TaskHelpers.HandleTaskException(this, t.Exception, StringResources.UploadError);
                }
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());

            _ = task2.ContinueWith((t) =>
            {
                monitor.Close();
                if (t.Exception != null)
                {
                    TaskHelpers.HandleTaskException(this, t.Exception, StringResources.MusicIdExtractionError);
                }
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void downloadButton_Click(object sender, RoutedEventArgs e)
        {
            bool includeLog = Settings.Settings.Instance.ShowDialogAfterDownload;

            System.Threading.CancellationTokenSource tokenSource = new System.Threading.CancellationTokenSource();
            TaskProgressMonitor monitor = new TaskProgressMonitor(this, StringResources.DownloadingTags, tokenSource);
            monitor.IncreaseProgress(0.1, StringResources.ExtractingMusicIds);
            var task = Ares.TagsImport.MusicIdentification.UpdateMusicIdentificationAsync(monitor, m_Files, Ares.Settings.Settings.Instance.MusicDirectory, tokenSource.Token);
            var task2 = task.ContinueWith((t) =>
            {
                return Ares.TagsImport.GlobalDbDownload.DownloadTagsAsync(monitor, m_Files, includeLog, tokenSource.Token);
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.NotOnFaulted, System.Threading.Tasks.TaskScheduler.Default).Unwrap();

            task2.ContinueWith((t) =>
            {
                monitor.Close();
                Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                UpdateAll();
                if (includeLog)
                {
                    try
                    {
                        String log = task2.Result.Result;
                        var dialog = new Dialogs.OnlineDbResultDialog();
                        dialog.Log = log;
                        dialog.SetIsDownload(m_Files.Count, task2.Result.NrOfFoundFiles, task.Result);
                        _ = dialog.ShowModal(this);
                    }
                    catch (AggregateException)
                    {
                    }
                }
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.NotOnFaulted, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
            task2.ContinueWith((t) =>
            {
                monitor.Close();
                if (t.Exception != null)
                {
                    TaskHelpers.HandleTaskException(this, t.Exception, StringResources.DownloadError);
                }
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
            task.ContinueWith((t) =>
            {
                monitor.Close();
                if (t.Exception != null)
                {
                    TaskHelpers.HandleTaskException(this, t.Exception, StringResources.MusicIdExtractionError);
                }
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
        }

        private async void addTagButton_Click(object sender, RoutedEventArgs e)
        {
            Dialogs.AddTagDialog dialog = new Dialogs.AddTagDialog();
            String[] categories = new String[m_Categories.Count];
            for (int i = 0; i < m_Categories.Count; ++i)
                categories[i] = m_Categories[i].Name;
            String selCat = ((categoriesBox.SelectedIndex != -1 && categoriesBox.SelectedIndex != categoriesBox.ItemCount - 1)
                ? categoriesBox.SelectedItem.ToString() : String.Empty);
            dialog.SetCategories(categories, selCat);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                String category = dialog.Category;
                String tagName = dialog.TagName;
                AddTag(category, tagName);
            }
        }

        void TagsDBChanged(object sender, EventArgs e)
        {
            if (sender != this)
            {
                UpdateAll();
            }
        }

        private Ares.Data.IProject m_Project;
        private List<String> m_Files;
        private IFileTagsEditorParent m_Parent;

        public void SetParent(IFileTagsEditorParent parent)
        {
            m_Parent = parent;
        }

        public void SetProject(Ares.Data.IProject project)
        {
            m_Project = project;
            m_LanguageId = m_Project != null ? m_Project.TagLanguageId : -1;
            if (m_LanguageId == -1)
            {
                try
                {
                    m_LanguageId = Ares.Tags.TagsModule.GetTagsDB().TranslationsInterface.GetIdOfCurrentUILanguage();
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            UpdateControls();
        }

        public void SetFiles(IList<String> files)
        {
            m_Files = files != null ? new List<String>(files) : new List<String>();
            UpdateAll();
        }

        private void UpdateAll()
        {
            if (m_Files.Count == 1)
            {
                titleLabel.Text = String.Format(StringResources.TagsForSingleFile, m_Files[0]);
            }
            else
            {
                titleLabel.Text = String.Format(StringResources.TagsForMultipleFiles, m_Files.Count);
            }

            UpdateControls();
        }

        private int m_LanguageId;

        private bool m_Listen = true;

        private IList<CategoryForLanguage> m_Categories;
        private IList<TagForLanguage> m_Tags;
        private IList<LanguageForLanguage> m_Languages;
        private int m_SelectedCategoryId = -1;

        private void UpdateControls()
        {
            bool hasFiles = (m_Files != null && m_Files.Count > 0);
            tagsBox.IsEnabled = hasFiles;
            shareButton.IsEnabled = hasFiles;
            downloadButton.IsEnabled = hasFiles;
            id3Button.IsEnabled = hasFiles;
            musicBrainzButton.IsEnabled = hasFiles;
            addTagButton.IsEnabled = hasFiles;
            confirmButton.IsEnabled = hasFiles;

            m_Listen = false;

            try
            {
                ITagsDBReadByLanguage tagsRead = TagsModule.GetTagsDB().GetReadInterfaceByLanguage(m_LanguageId);

                m_Categories = tagsRead.GetAllCategories();
                categoriesBox.Items.Clear();
                int selIndex = -1;
                foreach (CategoryForLanguage category in m_Categories)
                {
                    categoriesBox.Items.Add(category.Name);
                    if (category.Id == m_SelectedCategoryId)
                        selIndex = categoriesBox.ItemCount - 1;
                }
                categoriesBox.Items.Add(StringResources.All);
                if (m_SelectedCategoryId == -2)
                    selIndex = categoriesBox.ItemCount - 1;
                if (selIndex == -1)
                {
                    selIndex = 0;
                    if (m_Categories.Count > 0)
                    {
                        m_SelectedCategoryId = m_Categories[0].Id;
                    }
                    else
                    {
                        m_SelectedCategoryId = -2;
                    }
                }
                categoriesBox.SelectedIndex = selIndex;

                UpdateTagsBox(tagsRead);
                languageBox.Items.Clear();
                m_Languages = tagsRead.GetAllLanguages();
                selIndex = -1;
                foreach (LanguageForLanguage language in m_Languages)
                {
                    languageBox.Items.Add(language.Name);
                    if (language.Id == m_LanguageId)
                        selIndex = languageBox.ItemCount - 1;
                }
                if (selIndex != -1)
                {
                    languageBox.SelectedIndex = selIndex;
                }

                if (confirmButton.IsEnabled)
                {
                    confirmButton.IsEnabled = Ares.Tags.TagsModule.GetTagsDB().WriteInterface.CanConfirmTags(m_Files);
                }
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            m_Listen = true;
        }

        private void languageBox_SelectedIndexChanged(object sender, RoutedEventArgs e)
        {
            if (!m_Listen || ((sender as SelectingItemsControl)?.SelectedIndex ?? 0) < 0)
                return;
            if (languageBox.SelectedIndex < m_Languages.Count)
            {
                m_LanguageId = m_Languages[languageBox.SelectedIndex].Id;
                if (m_Project != null)
                {
                    Actions.ProjectTagLanguage.Set(m_Project, m_LanguageId);
                    Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                }
                UpdateControls();
            }
        }

        private void categoriesBox_SelectedIndexChanged(object sender, RoutedEventArgs e)
        {
            if (!m_Listen || ((sender as SelectingItemsControl)?.SelectedIndex ?? 0) < 0)
                return;
            if (categoriesBox.SelectedIndex == categoriesBox.ItemCount - 1)
            {
                m_SelectedCategoryId = -2;
            }
            else
            {
                m_SelectedCategoryId = m_Categories[categoriesBox.SelectedIndex].Id;
            }
            m_Listen = false;
            try
            {
                ITagsDBReadByLanguage tagsRead = TagsModule.GetTagsDB().GetReadInterfaceByLanguage(m_LanguageId);
                UpdateTagsBox(tagsRead);
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            m_Listen = true;
        }

        private void UpdateTagsBox(ITagsDBReadByLanguage tagsRead)
        {
            tagsBox.ClearItems();
            if (m_SelectedCategoryId >= 0)
            {
                m_Tags = tagsRead.GetAllTags(m_SelectedCategoryId);
            }
            else
            {
                IList<TagInfoForLanguage> allTags = tagsRead.GetAllTags();
                m_Tags = new List<TagForLanguage>(allTags.Count);
                foreach (TagInfoForLanguage tagInfo in allTags)
                {
                    m_Tags.Add(new TagForLanguage() { Name = tagInfo.Name, Id = tagInfo.Id });
                }
            }
            try
            {
                var readIf = Ares.Tags.TagsModule.GetTagsDB().ReadInterface;
                foreach (TagForLanguage tag in m_Tags)
                {
                    tagsBox.AddItem(tag.Name);
                    if (m_Files != null && m_Files.Count > 0)
                    {
                        HashSet<int> tagsSet = new HashSet<int>();
                        tagsSet.Add(tag.Id);
                        var files = readIf.GetAllFilesWithAnyTag(tagsSet);
                        bool allFilesHaveTag = true;
                        bool anyFileHasTag = false;
                        foreach (String file in m_Files)
                        {
                            if (files.Contains(file, StringComparer.InvariantCultureIgnoreCase))
                            {
                                anyFileHasTag = true;
                                if (!allFilesHaveTag)
                                    break;
                            }
                            else
                            {
                                allFilesHaveTag = false;
                                if (anyFileHasTag)
                                    break;
                            }
                        }
                        if (anyFileHasTag)
                        {
                            tagsBox.SetItemCheckState(tagsBox.ItemCount - 1, allFilesHaveTag ? CheckState.Checked : CheckState.Indeterminate);
                        }
                    }
                }
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void tagsBox_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (!m_Listen)
                return;
            if (e.CurrentValue == e.NewValue)
                return;
            int tagId = m_Tags[e.Index].Id;
            bool committed = true;
            try
            {
                if (e.NewValue == CheckState.Checked)
                {
                    committed = await AddTagToFiles(tagId);
                }
                else if (e.NewValue == CheckState.Unchecked)
                {
                    committed = await RemoveTagFromFiles(tagId);
                }
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                committed = false;
                _ = MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            if (!committed)
            {
                // the check box has already changed: undo it
                m_Listen = false;
                tagsBox.SetItemCheckState(e.Index, e.CurrentValue);
                m_Listen = true;
            }
        }

        private async void AddTag(String category, String tagName)
        {
            try
            {
                bool hasChanges = false;
                int categoryId = -1;
                int existingTagId = -1;
                CategoryForLanguage existing = m_Categories.FirstOrDefault((categoryForLanguage) => { return categoryForLanguage.Name.Equals(category, StringComparison.OrdinalIgnoreCase); });
                if (existing == null)
                {
                    // the category is new
                    hasChanges = true;
                    categoryId = TagsModule.GetTagsDB().GetWriteInterfaceByLanguage(m_LanguageId).AddCategory(category);
                }
                else
                {
                    categoryId = existing.Id;
                    IList<TagForLanguage> tags = TagsModule.GetTagsDB().GetReadInterfaceByLanguage(m_LanguageId).GetAllTags(categoryId);
                    TagForLanguage existingTag = tags.FirstOrDefault((tagForLanguage) => { return tagForLanguage.Name.Equals(tagName, StringComparison.OrdinalIgnoreCase); });
                    if (existingTag == null)
                    {
                        hasChanges = true;
                    }
                    else
                    {
                        existingTagId = existingTag.Id;
                    }
                }
                if (hasChanges)
                {
                    // either category or tag inside the category is new
                    int tagId = TagsModule.GetTagsDB().GetWriteInterfaceByLanguage(m_LanguageId).AddTag(categoryId, tagName);
                    await AddTagToFiles(tagId);
                    UpdateControls();
                }
                else if (existingTagId != -1)
                {
                    // the tag exists already: give it to the files
                    if (await AddTagToFiles(existingTagId))
                        UpdateControls();
                }
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                _ = MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task<bool> AddTagToFiles(int tagId)
        {
            if (!await CheckForMultiFilesWarning())
                return false;
            List<IList<int>> newTags = new List<IList<int>>();
            for (int i = 0; i < m_Files.Count; ++i)
            {
                newTags.Add(new List<int>() { tagId });
            }
            Ares.Tags.TagsModule.GetTagsDB().WriteInterface.AddFileTags(m_Files, newTags);
            Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
            return true;
        }

        private async Task<bool> RemoveTagFromFiles(int tagId)
        {
            if (!await CheckForMultiFilesWarning())
                return false;
            List<IList<int>> removedTags = new List<IList<int>>();
            for (int i = 0; i < m_Files.Count; ++i)
            {
                removedTags.Add(new List<int>() { tagId });
            }
            Ares.Tags.TagsModule.GetTagsDB().WriteInterface.RemoveFileTags(m_Files, removedTags);
            Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
            return true;
        }

        private async Task<bool> CheckForMultiFilesWarning()
        {
            if (m_Files.Count > 10)
            {
                HashSet<String> directories = new HashSet<string>();
                foreach (String file in m_Files)
                {
                    String path = System.IO.Path.Combine(Settings.Settings.Instance.MusicDirectory, file);
                    String dir = System.IO.Path.GetDirectoryName(path);
                    directories.Add(dir);
                }
                if (directories.Count > 1)
                {
                    if (await MessageBoxes.Show(this, String.Format(StringResources.MultiFileTagQuestion, m_Files.Count, directories.Count), StringResources.Ares,
                        MessageBoxButtons.OKCancel, MessageBoxIcon.None) == DialogResult.Cancel)
                        return false;
                }
            }
            return true;
        }

        private void musicBrainzButton_Click(object sender, RoutedEventArgs e)
        {
            System.Threading.CancellationTokenSource tokenSource = new System.Threading.CancellationTokenSource();
            TaskProgressMonitor monitor = new TaskProgressMonitor(this, StringResources.DownloadingTags, tokenSource);
            monitor.IncreaseProgress(0.1, StringResources.ExtractingMusicIds);
            Ares.TagsImport.SequentialProgressMonitor musicIdMonitor = new TagsImport.SequentialProgressMonitor(monitor, 0.1, 89.9);
            var task = Ares.TagsImport.MusicIdentification.UpdateMusicIdentificationAsync(musicIdMonitor, m_Files, Ares.Settings.Settings.Instance.MusicDirectory, tokenSource.Token);
            var task2 = task.ContinueWith((t) =>
            {
                var dbRead = Ares.Tags.TagsModule.GetTagsDB().ReadInterface;
                var fileIds = dbRead.GetIdentificationForFiles(m_Files);
                return Ares.TagsImport.TagsFromIds.SetTagsFromIdsAsync(monitor, fileIds, m_LanguageId, true, true, tokenSource.Token);
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.NotOnFaulted, System.Threading.Tasks.TaskScheduler.Default).Unwrap();

            task2.ContinueWith((t) =>
            {
                monitor.Close();
                Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                UpdateAll();
                try
                {
                    int result = task2.Result;
                    MessageBoxes.Show(this, String.Format(StringResources.TagsDownloadStats, result, m_Files.Count), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (AggregateException)
                {
                }
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.NotOnFaulted, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
            task2.ContinueWith((t) =>
            {
                monitor.Close();
                if (t.Exception != null)
                {
                    TaskHelpers.HandleTaskException(this, t.Exception, StringResources.TagsDbError);
                }
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
            task.ContinueWith((t) =>
            {
                monitor.Close();
                if (t.Exception != null)
                {
                    TaskHelpers.HandleTaskException(this, t.Exception, StringResources.MusicIdExtractionError);
                }
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());

        }

        private void findInDBButton_Click(object sender, RoutedEventArgs e)
        {
            System.Threading.CancellationTokenSource tokenSource = new System.Threading.CancellationTokenSource();
            TaskProgressMonitor monitor = new TaskProgressMonitor(this, StringResources.FindingFilesInDB, tokenSource);
            monitor.IncreaseProgress(0.1, StringResources.ExtractingMusicIds);
            Ares.TagsImport.SequentialProgressMonitor musicIdMonitor = new TagsImport.SequentialProgressMonitor(monitor, 0.1, 89.9);
            var task = Ares.TagsImport.MusicIdentification.UpdateMusicIdentificationAsync(musicIdMonitor, m_Files, Ares.Settings.Settings.Instance.MusicDirectory, tokenSource.Token);
            var task2 = task.ContinueWith((t) =>
            {
                var dbRead = Ares.Tags.TagsModule.GetTagsDB().ReadInterface;
                var fileIds = dbRead.GetIdentificationForFiles(m_Files);
                return Ares.TagsImport.TagsFromIds.FindTagsByIdsAsync(monitor, fileIds, m_Files, tokenSource.Token);
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.NotOnFaulted, System.Threading.Tasks.TaskScheduler.Default).Unwrap();

            task2.ContinueWith((t) =>
            {
                monitor.Close();
                Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                UpdateAll();
                try
                {
                    int result = task2.Result;
                    MessageBoxes.Show(this, String.Format(StringResources.TagsDownloadStats, result, m_Files.Count), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (AggregateException)
                {
                }
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.NotOnFaulted, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
            task2.ContinueWith((t) =>
            {
                monitor.Close();
                if (t.Exception != null)
                {
                    TaskHelpers.HandleTaskException(this, t.Exception, StringResources.TagsDbError);
                }
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
            task.ContinueWith((t) =>
            {
                monitor.Close();
                if (t.Exception != null)
                {
                    TaskHelpers.HandleTaskException(this, t.Exception, StringResources.MusicIdExtractionError);
                }
            }, System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());

        }
    }

    public interface IFileTagsEditorParent
    {
        System.Threading.Tasks.Task SetOnlineUserId();
    }
}
