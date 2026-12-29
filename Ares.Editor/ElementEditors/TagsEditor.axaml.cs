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
using Avalonia.Interactivity;
using Ares.CommonGUI;

namespace Ares.Editor.ElementEditors
{

    public partial class TagsEditor : DockContent
    {
        public TagsEditor()
        {
            HideOnClose = true;
            InitializeComponent();
            Text = UIStrings.TagsEditor_Title;
            ShowHint = DockState.Document;
            languageSelectionBox.SelectionChanged += languageSelectionBox_SelectedIndexChanged;
            categoryHiddenBox.IsCheckedChanged += categoryHiddenBox_CheckedChanged;
            deleteCategoryButton.Click += deleteCategoryButton_Click;
            renameCategoryButton.Click += renameCategoryButton_Click;
            addCategoryButton.Click += addCategoryButton_Click;
            categoriesList.SelectionChanged += categoriesList_SelectedIndexChanged;
            translationsList.SelectionChanged += translationsList_SelectedIndexChanged;
            deleteTranslationButton.Click += deleteTranslationButton_Click;
            renameTranslationButton.Click += renameTranslationButton_Click;
            addTranslationButton.Click += addTranslationButton_Click;
            deleteLanguageButton.Click += deleteLanguageButton_Click;
            renameLanguageButton.Click += renameLanguageButton_Click;
            addLanguageButton.Click += addLanguageButton_Click;
            languagesList.SelectionChanged += languagesList_SelectedIndexChanged;
            tagHiddenBox.IsCheckedChanged += tagHiddenBox_CheckedChanged;
            deleteTagButton.Click += deleteTagButton_Click;
            renameTagButton.Click += renameTagButton_Click;
            addTagButton.Click += addTagButton_Click;
            tagsList.SelectionChanged += tagsList_SelectedIndexChanged;
            cleanupDBButton.Click += cleanupDBButton_Click;
            Ares.Editor.Actions.TagChanges.Instance.TagsDBChanged += new EventHandler<EventArgs>(TagsDBChanged);
        }

        protected override void OnClosed()
        {
            Ares.Editor.Actions.TagChanges.Instance.TagsDBChanged -= new EventHandler<EventArgs>(TagsDBChanged);
            base.OnClosed();
        }

        void TagsDBChanged(object sender, EventArgs e)
        {
            if (sender != this)
            {
                UpdateAll();
            }
        }

        public override string PersistString
        {
            get { return "TagsEditor"; }
        }

        private Ares.Data.IProject m_Project;

        public void SetProject(Ares.Data.IProject project)
        {
            m_Project = project;
            UpdateAll();
        }

        private void UpdateAll()
        {
            m_Listen = false;
            UpdateLanguageSelectionBox();
            UpdateLanguages();
            UpdateCategories();
            UpdateTags();
            UpdateTranslations();
            m_Listen = true;
        }

        private bool m_Listen = true;

        private enum TranslationType { Category, Tag, Language };
        private TranslationType m_LastTranslationType = TranslationType.Category;

        private int m_LanguageId = -1;

        private void UpdateSelectedTagLanguage()
        {
            if (languageSelectionBox.SelectedIndex >= 0 && languageSelectionBox.SelectedIndex < m_LanguagesForGUI.Count)
            {
                m_LanguageId = m_LanguagesForGUI[languageSelectionBox.SelectedIndex].Id;
                if (m_Project != null)
                {
                    Actions.ProjectTagLanguage.Set(m_Project, m_LanguageId);
                    Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                }
                UpdateAll();
            }
        }

        private IList<Ares.Tags.LanguageForLanguage> m_LanguagesForGUI;

        private void UpdateLanguageSelectionBox()
        {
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
                    m_LanguageId = -1;
                }
            }
            m_LanguagesForGUI = new List<Ares.Tags.LanguageForLanguage>();
            if (m_LanguageId != -1)
            {
                try
                {
                    languageSelectionBox.Items.Clear();
                    m_LanguagesForGUI = Ares.Tags.TagsModule.GetTagsDB().GetReadInterfaceByLanguage(m_LanguageId).GetAllLanguages();
                    int selIndex = -1;
                    foreach (var language in m_LanguagesForGUI)
                    {
                        languageSelectionBox.Items.Add(language.Name);
                        if (language.Id == m_LanguageId)
                            selIndex = languageSelectionBox.ItemCount - 1;
                    }
                    if (selIndex == -1 && languageSelectionBox.ItemCount > 0)
                    {
                        selIndex = 0;
                    }
                    if (selIndex != -1)
                    {
                        languageSelectionBox.SelectedIndex = selIndex;
                        if (m_LanguagesForGUI[selIndex].Id != m_LanguageId)
                        {
                            m_LanguageId = m_LanguagesForGUI[selIndex].Id;
                            if (m_Project != null)
                            {
                                Actions.ProjectTagLanguage.Set(m_Project, m_LanguageId);
                            }
                        }
                    }
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private int m_LastLanguageId = -1;
        private IList<Ares.Tags.LanguageForLanguage> m_Languages;

        private void LanguageSelected()
        {
            if (languagesList.SelectedIndex >= 0 && languagesList.SelectedIndex < m_Languages.Count)
            {
                m_LastLanguageId = m_Languages[languagesList.SelectedIndex].Id;
                deleteLanguageButton.IsEnabled = m_Languages.Count > 1 && m_LastLanguageId != m_LanguageId;
                m_LastTranslationType = TranslationType.Language;
                m_Listen = false;
                UpdateTranslations();
                m_Listen = true;
            }
        }

        private void UpdateLanguages()
        {
            languagesList.Items.Clear();
            m_Languages = new List<Ares.Tags.LanguageForLanguage>();
            if (m_LanguageId == -1)
            {
                deleteLanguageButton.IsEnabled = false;
                renameLanguageButton.IsEnabled = false;
                m_LastLanguageId = -1;
                return;
            }
            try
            {
                m_Languages = Ares.Tags.TagsModule.GetTagsDB().GetReadInterfaceByLanguage(m_LanguageId).GetAllLanguages();
                int selIndex = -1;
                foreach (var language in m_Languages)
                {
                    languagesList.Items.Add(language.Name);
                    if (language.Id == m_LastLanguageId)
                        selIndex = languagesList.ItemCount - 1;
                }
                if (selIndex == -1 && m_Languages.Count > 0)
                    selIndex = 0;
                if (selIndex != -1)
                {
                    m_LastLanguageId = m_Languages[selIndex].Id;
                    languagesList.SelectedIndex = selIndex;
                }
                deleteLanguageButton.IsEnabled = m_Languages.Count > 1 && m_LastLanguageId != m_LanguageId;
                renameLanguageButton.IsEnabled = m_Languages.Count > 0;
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                deleteLanguageButton.IsEnabled = false;
                renameLanguageButton.IsEnabled = false;
            }
        }

        private int m_LastCategoryId = -1;
        private IList<Ares.Tags.CategoryForLanguage> m_Categories;

        private void CategorySelected()
        {
            if (categoriesList.SelectedIndex >= 0 && categoriesList.SelectedIndex < m_Categories.Count)
            {
                m_LastCategoryId = m_Categories[categoriesList.SelectedIndex].Id;
                m_LastTranslationType = TranslationType.Category;
                m_Listen = false;
                UpdateTags();
                UpdateTranslations();
                categoryHiddenBox.IsChecked = m_Project != null && m_Project.GetHiddenTagCategories().Contains(m_LastCategoryId);
                m_Listen = true;
            }
        }

        private void UpdateCategories()
        {
            categoriesList.Items.Clear();
            m_Categories = new List<Ares.Tags.CategoryForLanguage>();
            if (m_LanguageId == -1)
            {
                deleteCategoryButton.IsEnabled = false;
                renameCategoryButton.IsEnabled = false;
                categoryHiddenBox.IsEnabled = false;
                m_LastCategoryId = -1;
                return;
            }
            try
            {
                m_Categories = Ares.Tags.TagsModule.GetTagsDB().GetReadInterfaceByLanguage(m_LanguageId).GetAllCategories();
                int selIndex = -1;
                foreach (var category in m_Categories)
                {
                    categoriesList.Items.Add(category.Name);
                    if (category.Id == m_LastCategoryId)
                    {
                        selIndex = categoriesList.ItemCount - 1;
                    }
                }
                if (selIndex == -1 && m_Categories.Count > 0)
                {
                    selIndex = 0;
                }
                if (selIndex != -1)
                {
                    m_LastCategoryId = m_Categories[selIndex].Id;
                    categoriesList.SelectedIndex = selIndex;
                    categoryHiddenBox.IsChecked = m_Project != null && m_Project.GetHiddenTagCategories().Contains(m_LastCategoryId);
                }
                else
                {
                    categoryHiddenBox.IsChecked = false;
                }
                deleteCategoryButton.IsEnabled = m_Categories.Count > 0;
                renameCategoryButton.IsEnabled = m_Categories.Count > 0;
                categoryHiddenBox.IsEnabled = m_Project != null && m_Categories.Count > 0;
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                deleteCategoryButton.IsEnabled = false;
                renameCategoryButton.IsEnabled = false;
                categoryHiddenBox.IsEnabled = false;
            }
        }

        private int m_LastTagId = -1;
        private IList<Ares.Tags.TagForLanguage> m_Tags;

        private void TagSelected()
        {
            if (tagsList.SelectedIndex >= 0 && tagsList.SelectedIndex < m_Tags.Count)
            {
                m_LastTagId = m_Tags[tagsList.SelectedIndex].Id;
                m_LastTranslationType = TranslationType.Tag;
                m_Listen = false;
                UpdateTranslations();
                tagHiddenBox.IsChecked = m_Project != null && m_Project.GetHiddenTags().Contains(m_LastTagId);
                m_Listen = true;
            }
        }


        private void UpdateTags()
        {
            tagsList.Items.Clear();
            m_Tags = new List<Ares.Tags.TagForLanguage>();
            if (m_LanguageId == -1 || m_LastCategoryId == -1)
            {
                deleteTagButton.IsEnabled = false;
                renameTagButton.IsEnabled = false;
                tagHiddenBox.IsEnabled = false;
                m_LastTagId = -1;
                return;
            }
            try
            {
                m_Tags = Ares.Tags.TagsModule.GetTagsDB().GetReadInterfaceByLanguage(m_LanguageId).GetAllTags(m_LastCategoryId);
                int selIndex = -1;
                foreach (var tag in m_Tags)
                {
                    tagsList.Items.Add(tag.Name);
                    if (tag.Id == m_LastTagId)
                        selIndex = tagsList.ItemCount - 1;
                }
                if (selIndex == -1 && m_Tags.Count > 0)
                    selIndex = 0;
                if (selIndex != -1)
                {
                    m_LastTagId = m_Tags[selIndex].Id;
                    tagsList.SelectedIndex = selIndex;
                    tagHiddenBox.IsChecked = m_Project != null && m_Project.GetHiddenTags().Contains(m_LastTagId);
                }
                else
                {
                    tagHiddenBox.IsChecked = false;
                }
                deleteTagButton.IsEnabled = m_Tags.Count > 0;
                renameTagButton.IsEnabled = m_Tags.Count > 0;
                tagHiddenBox.IsEnabled = m_Project != null && m_Tags.Count > 0;
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                deleteTagButton.IsEnabled = false;
                renameTagButton.IsEnabled = false;
            }
        }

        private int m_LastTranslationId = -1;
        private IDictionary<int, string> m_Translations;
        private IDictionary<int, string> m_LanguageTranslations;

        private void UpdateTranslations()
        {
            translationsList.ItemsSource = null;
            List<TranslationItem> translationItems = new List<TranslationItem>();
            m_Translations = new Dictionary<int, string>();
            m_LanguageTranslations = new Dictionary<int, string>();
            translationsLabel.Text = StringResources.NoTranslationsLabelText;
            bool hasItem = false;
            if (m_LanguageId != -1)
            {
                try 
                {
                    var dbTranslations = Ares.Tags.TagsModule.GetTagsDB().TranslationsInterface;
                    switch (m_LastTranslationType)
                    {
                        case TranslationType.Category:
                            if (m_LastCategoryId != -1)
                            {
                                m_Translations = dbTranslations.GetCategoryTranslations(m_LastCategoryId);
                                translationsLabel.Text = String.Format(StringResources.TranslationsLabelText, StringResources.Category,
                                    categoriesList.SelectedItem);
                                hasItem = true;
                            }
                            break;
                        case TranslationType.Tag:
                            if (m_LastTagId != -1)
                            {
                                m_Translations = dbTranslations.GetTagTranslations(m_LastTagId);
                                translationsLabel.Text = String.Format(StringResources.TranslationsLabelText, StringResources.Tag,
                                    tagsList.SelectedItem);
                                hasItem = true;
                            }
                            break;
                        case TranslationType.Language:
                            if (m_LastLanguageId != -1)
                            {
                                m_Translations = dbTranslations.GetLanguageTranslations(m_LastLanguageId);
                                translationsLabel.Text = String.Format(StringResources.TranslationsLabelText, StringResources.Language,
                                    languagesList.SelectedItem);
                                hasItem = true;
                            }
                            break;
                        default:
                            break;
                    }
                    var languageTranslations = Ares.Tags.TagsModule.GetTagsDB().GetReadInterfaceByLanguage(m_LanguageId).GetAllLanguages();
                    foreach (var language in languageTranslations)
                    {
                        m_LanguageTranslations[language.Id] = language.Name;
                    }
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            int selIndex = -1;
            foreach (var translation in m_Translations)
            {
                if (translation.Key == m_LanguageId)
                    continue;
                if (!m_LanguageTranslations.ContainsKey(translation.Key))
                    continue;
                translationItems.Add(new TranslationItem { Language = m_LanguageTranslations[translation.Key], Name = translation.Value, LanguageId = translation.Key });
                if (translation.Key == m_LastTranslationId)
                    selIndex = translationItems.Count - 1;
            }
            translationsList.ItemsSource = translationItems;
            if (selIndex == -1 && translationItems.Count > 0)
                selIndex = 0;
            if (selIndex != -1)
            {
                m_LastTranslationId = translationItems[selIndex].LanguageId;
                translationsList.SelectedIndex = selIndex;
            }
            if (translationItems.Count == 0)
            {
                addTranslationButton.IsEnabled = hasItem && m_Languages.Count > 1;
                deleteTranslationButton.IsEnabled = false;
                renameTranslationButton.IsEnabled = false;
            }
            else
            {
                addTranslationButton.IsEnabled = m_Languages.Count > translationItems.Count + 1;
                deleteTranslationButton.IsEnabled = m_LastTranslationType != TranslationType.Language ||  m_LastTranslationId != m_LastLanguageId;
                renameTranslationButton.IsEnabled = true;
            }
        }

        private void languageSelectionBox_SelectedIndexChanged(object sender, RoutedEventArgs e)
        {
            if (!m_Listen)
                return;
            UpdateSelectedTagLanguage();
        }

        private void categoriesList_SelectedIndexChanged(object sender, RoutedEventArgs e)
        {
            if (!m_Listen)
                return;
            CategorySelected();
        }

        private void tagsList_SelectedIndexChanged(object sender, RoutedEventArgs e)
        {
            if (!m_Listen)
                return;
            TagSelected();
        }

        private void languagesList_SelectedIndexChanged(object sender, RoutedEventArgs e)
        {
            if (!m_Listen)
                return;
            LanguageSelected();
        }

        private void addCategoryButton_Click(object sender, RoutedEventArgs e)
        {
            AddCategory();
        }

        private async void AddCategory()
        {
            if (m_LanguageId == -1)
                return;

            String newName;
            var input1 = await Dialogs.InputDialogs.ShowInputDialog(this, StringResources.AddCategory, StringResources.NewCategoryName);
            newName = input1.Input;
            if (input1.Result == DialogResult.OK)
            {
                if (String.IsNullOrEmpty(newName))
                    return;
                if (m_Categories.FirstOrDefault((Ares.Tags.CategoryForLanguage item) => { return item.Name.Equals(newName, StringComparison.OrdinalIgnoreCase); }) != null)
                {
                    // category exists
                    _ = MessageBoxes.Show(this, StringResources.CategoryExists, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                try
                {
                    int newId = Ares.Tags.TagsModule.GetTagsDB().GetWriteInterfaceByLanguage(m_LanguageId).AddCategory(newName);
                    m_LastCategoryId = newId;
                    m_LastTranslationType = TranslationType.Category;
                    Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                    m_Listen = false;
                    UpdateCategories();
                    UpdateTags();
                    UpdateTranslations();
                    m_Listen = true;
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    _ = MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void renameCategoryButton_Click(object sender, RoutedEventArgs e)
        {
            RenameCategory();
        }

        private async void RenameCategory()
        {
            if (m_LanguageId == -1)
                return;
            if (m_LastCategoryId == -1)
                return;

            String newName;
            String oldName = categoriesList.SelectedItem != null ? categoriesList.SelectedItem.ToString() : String.Empty;
            var input2 = await Dialogs.InputDialogs.ShowInputDialog(this, StringResources.RenameCategory, StringResources.NewCategoryName2, oldName);
            newName = input2.Input;
            if (input2.Result == DialogResult.OK)
            {
                if (String.IsNullOrEmpty(newName))
                    return;
                if (oldName.Equals(newName, StringComparison.Ordinal))
                    return;
                var existing = m_Categories.FirstOrDefault((Ares.Tags.CategoryForLanguage item) => { return item.Name.Equals(newName, StringComparison.OrdinalIgnoreCase); });
                if (existing != null && existing.Id != m_LastCategoryId)
                {
                    // category exists
                    _ = MessageBoxes.Show(this, StringResources.CategoryExists, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                try
                {
                    Ares.Tags.TagsModule.GetTagsDB().GetWriteInterfaceByLanguage(m_LanguageId).SetCategoryName(m_LastCategoryId, newName);
                    m_LastTranslationType = TranslationType.Category;
                    Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                    m_Listen = false;
                    UpdateCategories();
                    UpdateTranslations();
                    m_Listen = true;
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    _ = MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void deleteCategoryButton_Click(object sender, RoutedEventArgs e)
        {
            DeleteCategory();
        }

        private async void DeleteCategory()
        {
            if (m_LastCategoryId == -1)
                return;

            if (await MessageBoxes.Show(this, StringResources.ReallyDeleteCategory, StringResources.Ares, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK)
            {
                try
                {
                    Ares.Tags.TagsModule.GetTagsDB().WriteInterface.RemoveCategory(m_LastCategoryId);
                    m_LastCategoryId = -1;
                    Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                    m_Listen = false;
                    UpdateCategories();
                    UpdateTags();
                    UpdateTranslations();
                    m_Listen = true;
                    if (m_Project != null)
                    {
                        Ares.ModelInfo.ModelChecks.Instance.AdaptHiddenTags(m_Project);
                        Ares.ModelInfo.ModelChecks.Instance.CheckAll(m_Project);
                    }
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    _ = MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void addTagButton_Click(object sender, RoutedEventArgs e)
        {
            AddTag();
        }

        private async void AddTag()
        {
            if (m_LanguageId == -1)
                return;

            String[] categories = new String[m_Categories.Count];
            for (int i = 0; i < categories.Length; ++i)
            {
                categories[i] = m_Categories[i].Name;
            }
            String selCat = categoriesList.SelectedIndex != -1 && categoriesList.ItemCount > 0 ? categoriesList.Items[categoriesList.SelectedIndex].ToString() : String.Empty;

            Dialogs.AddTagDialog dialog = new Dialogs.AddTagDialog();
            dialog.SetCategories(categories, selCat);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                String category = dialog.Category;
                String tagName = dialog.TagName;
                var existingCategory = m_Categories.FirstOrDefault((Ares.Tags.CategoryForLanguage item) => { return item.Name.Equals(category, StringComparison.OrdinalIgnoreCase); });
                int catId;
                try
                {
                    var dbWrite = Ares.Tags.TagsModule.GetTagsDB().GetWriteInterfaceByLanguage(m_LanguageId);
                    var dbRead = Ares.Tags.TagsModule.GetTagsDB().GetReadInterfaceByLanguage(m_LanguageId);
                    if (existingCategory != null)
                    {
                        catId = existingCategory.Id;
                    }
                    else
                    {
                        catId = dbWrite.AddCategory(category);
                    }
                    var allTags = dbRead.GetAllTags(catId);
                    var existingTag = allTags.FirstOrDefault((tagForLanguage) => { return tagForLanguage.Name.Equals(tagName, StringComparison.OrdinalIgnoreCase); });
                    if (existingTag != null)
                    {
                        _ = MessageBoxes.Show(this, StringResources.TagExists, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        m_LastTagId = existingTag.Id;
                    }
                    else
                    {
                        m_LastTagId = dbWrite.AddTag(catId, tagName);
                    }
                    Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                    m_Listen = false;
                    if (m_LastCategoryId != catId)
                    {
                        m_LastCategoryId = catId;
                        UpdateCategories();
                    }
                    UpdateTags();
                    m_LastTranslationType = TranslationType.Tag;
                    UpdateTranslations();
                    m_Listen = true;
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    _ = MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void renameTagButton_Click(object sender, RoutedEventArgs e)
        {
            RenameTag();
        }

        private async void RenameTag()
        {
            if (m_LanguageId == -1)
                return;
            if (m_LastTagId == -1)
                return;

            String newName;
            String oldName = tagsList.SelectedItem != null ? tagsList.SelectedItem.ToString() : String.Empty;
            var input3 = await Dialogs.InputDialogs.ShowInputDialog(this, StringResources.RenameTag, StringResources.NewTagName, oldName);
            newName = input3.Input;
            if (input3.Result == DialogResult.OK)
            {
                if (String.IsNullOrEmpty(newName))
                    return;
                if (oldName.Equals(newName, StringComparison.Ordinal))
                    return;
                var existing = m_Tags.FirstOrDefault((Ares.Tags.TagForLanguage item) => { return item.Name.Equals(newName, StringComparison.OrdinalIgnoreCase); });
                if (existing != null && existing.Id != m_LastTagId)
                {
                    // tag exists
                    _ = MessageBoxes.Show(this, StringResources.TagExists, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                try
                {
                    Ares.Tags.TagsModule.GetTagsDB().GetWriteInterfaceByLanguage(m_LanguageId).SetTagName(m_LastTagId, newName);
                    m_LastTranslationType = TranslationType.Tag;
                    Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                    m_Listen = false;
                    UpdateTags();
                    UpdateTranslations();
                    m_Listen = true;
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    _ = MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void deleteTagButton_Click(object sender, RoutedEventArgs e)
        {
            DeleteTag();
        }

        private async void DeleteTag()
        {
            if (m_LastTagId == -1)
                return;

            if (await MessageBoxes.Show(this, StringResources.ReallyDeleteTag, StringResources.Ares, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK)
            {
                try
                {
                    Ares.Tags.TagsModule.GetTagsDB().WriteInterface.RemoveTag(m_LastTagId);
                    m_LastTagId = -1;
                    Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                    m_Listen = false;
                    UpdateTags();
                    UpdateTranslations();
                    m_Listen = true;
                    if (m_Project != null)
                    {
                        Ares.ModelInfo.ModelChecks.Instance.AdaptHiddenTags(m_Project);
                        Ares.ModelInfo.ModelChecks.Instance.CheckAll(m_Project);
                    }
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    _ = MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void addTranslationButton_Click(object sender, RoutedEventArgs e)
        {
            AddOrRenameTranslation(-1, String.Empty);
        }

        private async void AddOrRenameTranslation(int defaultLanguageId, String defaultName)
        {
            if (m_LanguageId == -1)
                return;
            if (m_Languages.Count < 2)
                return;

            String currentName = String.Empty;
            switch (m_LastTranslationType)
            {
                case TranslationType.Tag:
                    currentName = tagsList.SelectedItem.ToString();
                    break;
                case TranslationType.Category:
                    currentName = categoriesList.SelectedItem.ToString();
                    break;
                case TranslationType.Language:
                    currentName = languagesList.SelectedItem.ToString();
                    break;
                default:
                    return;
            }

            Dialogs.AddTranslationDialog dialog = new Dialogs.AddTranslationDialog();
            dialog.SetData(m_Languages, m_LanguageId, currentName, defaultName, defaultLanguageId);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                int langId = dialog.LanguageId;
                String name = dialog.Translation;
                try
                {
                    var dbWrite = Ares.Tags.TagsModule.GetTagsDB().GetWriteInterfaceByLanguage(langId);
                    switch (m_LastTranslationType)
                    {
                        case TranslationType.Tag:
                            dbWrite.SetTagName(m_LastTagId, name);
                            break;
                        case TranslationType.Category:
                            dbWrite.SetCategoryName(m_LastCategoryId, name);
                            break;
                        case TranslationType.Language:
                            Ares.Tags.TagsModule.GetTagsDB().TranslationsInterface.SetLanguageName(langId, m_LastLanguageId, name);
                            break;
                        default:
                            break;
                    }
                    Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                    m_Listen = false;
                    UpdateTranslations();
                    m_Listen = true;
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    _ = MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void translationsList_SelectedIndexChanged(object sender, RoutedEventArgs e)
        {
            if (!(translationsList.SelectedItem is TranslationItem selectedTranslation))
            {
                renameTranslationButton.IsEnabled = false;
                deleteTranslationButton.IsEnabled = false;
            }
            else
            {
                m_LastTranslationId = selectedTranslation.LanguageId;
                renameTranslationButton.IsEnabled = true;
                deleteTranslationButton.IsEnabled = m_LastTranslationType != TranslationType.Language ||  m_LastTranslationId != m_LastLanguageId;
            }
        }

        private void renameTranslationButton_Click(object sender, RoutedEventArgs e)
        {
            AddOrRenameTranslation(m_LastTranslationId, m_Translations[m_LastTranslationId]);
        }

        private void deleteTranslationButton_Click(object sender, RoutedEventArgs e)
        {
            DeleteTranslation();
        }

        private async void DeleteTranslation()
        {
            if (m_LastTranslationId == -1)
                return;

            if (await MessageBoxes.Show(this, StringResources.ReallyDeleteTranslation, StringResources.Ares, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK)
            {
                try
                {
                    switch (m_LastTranslationType)
                    {
                        case TranslationType.Tag:
                            if (m_LastTagId == -1)
                                return;
                            Ares.Tags.TagsModule.GetTagsDB().GetWriteInterfaceByLanguage(m_LastTranslationId).RemoveTag(m_LastTagId);
                            break;
                        case TranslationType.Category:
                            if (m_LastCategoryId == -1)
                                return;
                            Ares.Tags.TagsModule.GetTagsDB().GetWriteInterfaceByLanguage(m_LastTranslationId).RemoveCategory(m_LastCategoryId);
                            break;
                        case TranslationType.Language:
                            break;
                        default:
                            return;
                    }
                    m_LastTranslationId = -1;
                    Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                    m_Listen = false;
                    UpdateTranslations();
                    m_Listen = true;
                    if (m_Project != null)
                    {
                        Ares.ModelInfo.ModelChecks.Instance.AdaptHiddenTags(m_Project);
                        Ares.ModelInfo.ModelChecks.Instance.CheckAll(m_Project);
                    }
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    _ = MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void addLanguageButton_Click(object sender, RoutedEventArgs e)
        {
            AddLanguage();
        }

        private async void AddLanguage()
        {
            if (m_LanguageId == -1)
                return;
            String currentLanguageName = languageSelectionBox.SelectedItem.ToString();
            Dialogs.AddLanguageDialog dialog = new Dialogs.AddLanguageDialog();
            dialog.SetCurrentLanguageName(currentLanguageName);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                String name = dialog.NameInCurrentLanguage;
                String nameInNewLanguage = dialog.NameInNewLanguage;
                String langCode = dialog.LanguageCode;
                
                var existing = m_Languages.FirstOrDefault((Ares.Tags.LanguageForLanguage item) => { return item.Name.Equals(name, StringComparison.OrdinalIgnoreCase); });
                if (existing != null)
                {
                    _ = MessageBoxes.Show(this, StringResources.LanguageExists, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                try
                {
                    var dbIf = Ares.Tags.TagsModule.GetTagsDB().TranslationsInterface;
                    if (dbIf.HasLanguageForCode(langCode))
                    {
                        _ = MessageBoxes.Show(this, String.Format(StringResources.LanguageExists2, currentLanguageName), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    int newId = dbIf.AddLanguage(langCode, nameInNewLanguage);
                    dbIf.SetLanguageName(m_LanguageId, newId, name);
                    Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                    m_Listen = false;
                    m_LastTranslationType = TranslationType.Language;
                    m_LastLanguageId = newId;
                    UpdateLanguageSelectionBox();
                    UpdateLanguages();
                    UpdateTranslations();
                    m_Listen = true;
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    _ = MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void renameLanguageButton_Click(object sender, RoutedEventArgs e)
        {
            RenameLanguage();
        }

        private async void RenameLanguage()
        {
            if (m_LanguageId == -1)
                return;
            if (m_LastLanguageId == -1)
                return;

            String newName;
            String oldName = languagesList.SelectedItem != null ? languagesList.SelectedItem.ToString() : String.Empty;
            var input4 = await Dialogs.InputDialogs.ShowInputDialog(this, StringResources.RenameLanguage, StringResources.NewLanguageName, oldName);
            newName = input4.Input;
            if (input4.Result == DialogResult.OK)
            {
                if (String.IsNullOrEmpty(newName))
                    return;
                if (oldName.Equals(newName, StringComparison.Ordinal))
                    return;
                var existing = m_Languages.FirstOrDefault((Ares.Tags.LanguageForLanguage item) => { return item.Name.Equals(newName, StringComparison.OrdinalIgnoreCase); });
                if (existing != null && existing.Id != m_LastLanguageId)
                {
                    // tag exists
                    _ = MessageBoxes.Show(this, StringResources.LanguageExists, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                try
                {
                    Ares.Tags.TagsModule.GetTagsDB().TranslationsInterface.SetLanguageName(m_LanguageId, m_LastLanguageId, newName);
                    m_LastTranslationType = TranslationType.Language;
                    Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                    m_Listen = false;
                    UpdateLanguageSelectionBox();
                    UpdateLanguages();
                    UpdateTranslations();
                    m_Listen = true;
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    _ = MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void deleteLanguageButton_Click(object sender, RoutedEventArgs e)
        {
            DeleteLanguage();
        }

        private async void DeleteLanguage()
        {
            if (m_LanguageId == -1)
                return;
            if (m_LastLanguageId == m_LanguageId)
                return;
            if (await MessageBoxes.Show(this, StringResources.ReallyDeleteLanguage, StringResources.Ares, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK)
            {
                try
                {
                    Ares.Tags.TagsModule.GetTagsDB().TranslationsInterface.RemoveLanguage(m_LastLanguageId);
                    m_LastLanguageId = -1;
                    Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                    m_Listen = false;
                    UpdateLanguageSelectionBox();
                    UpdateLanguages();
                    UpdateTranslations();
                    m_Listen = true;
                    if (m_Project != null)
                    {
                        Ares.ModelInfo.ModelChecks.Instance.AdaptHiddenTags(m_Project);
                        Ares.ModelInfo.ModelChecks.Instance.CheckAll(m_Project);
                    }
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    _ = MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void categoryHiddenBox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!m_Listen)
                return;
            if (m_Project != null)
            {
                Ares.Editor.Actions.Actions.Instance.AddNew(new Ares.Editor.Actions.HideCategoryAction(m_LastCategoryId, (categoryHiddenBox.IsChecked == true), m_Project), m_Project);
            }
        }

        private void tagHiddenBox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!m_Listen)
                return;
            if (m_Project != null)
            {
                Ares.Editor.Actions.Actions.Instance.AddNew(new Ares.Editor.Actions.HideTagAction(m_LastTagId, (tagHiddenBox.IsChecked == true), m_Project), m_Project);
            }
        }

        private async void cleanupDBButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                String tempFileName = System.IO.Path.GetTempFileName() + ".txt";
                using (System.IO.StreamWriter writer = new System.IO.StreamWriter(tempFileName))
                {
                    Ares.Tags.TagsModule.GetTagsDB().WriteInterface.CleanupDB(writer, Ares.Settings.Settings.Instance.MusicDirectory, m_LanguageId);
                    Ares.Editor.Actions.TagChanges.Instance.FireTagsDBChanged(this);
                    m_Listen = false;
                    UpdateAll();
                    m_Listen = true;
                    if (await MessageBoxes.Show(this, StringResources.TagsCleanedUp, StringResources.Ares, MessageBoxButtons.YesNo, MessageBoxIcon.None) == DialogResult.Yes)
                    {
                        System.Diagnostics.Process.Start(tempFileName);
                    }
                }
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                _ = MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                _ = MessageBoxes.Show(this, ex.Message, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

    }

    /// <summary>A line in the translations list.</summary>
    public class TranslationItem
    {
        public String Language { get; set; }
        public String Name { get; set; }
        public int LanguageId { get; set; }
    }
}
