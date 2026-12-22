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
using Ares.Tags;

namespace Ares.Editor.Dialogs
{
    public partial class TagFilterDialog : DialogWindow
    {
        public TagFilterDialog()
        {
            InitializeComponent();
            okButton.Click += (s, e) => Close(DialogResult.OK);
            cancelButton.Click += (s, e) => Close(DialogResult.Cancel);
            tagsBox.ItemCheck += tagsBox_ItemCheck;
            categoriesBox.SelectionChanged += categoriesBox_SelectedIndexChanged;
            normalFilterButton.IsCheckedChanged += normalFilterButton_CheckedChanged;
            noTagsFilterButton.IsCheckedChanged += noTagsFilterButton_CheckedChanged;
            allFilesButton.IsCheckedChanged += allFilesButton_CheckedChanged;
            autoUpdateBox.IsCheckedChanged += autoUpdateBox_CheckedChanged;
        }

        private Dictionary<int, HashSet<int>> m_TagsByCategory;
        private HashSet<int> m_SelectedTags;

        public Dictionary<int, HashSet<int>> TagsByCategory
        {
            get
            {
                Dictionary<int, HashSet<int>> result = new Dictionary<int, HashSet<int>>();
                foreach (var entry in m_TagsByCategory)
                {
                    result[entry.Key] = new HashSet<int>(entry.Value);
                }
                return result;
            }

            set
            {
                m_SelectedTags = new HashSet<int>();
                m_TagsByCategory = new Dictionary<int, HashSet<int>>();
                foreach (var entry in value)
                {
                    m_TagsByCategory[entry.Key] = new HashSet<int>(entry.Value);
                    m_SelectedTags.UnionWith(entry.Value);
                }
                UpdateControls();
            }
        }

        public Data.TagCategoryCombination TagCategoryCombination
        {
            get
            {
                return (Data.TagCategoryCombination)Math.Max(0, tagCategoryCombinationBox.SelectedIndex);
            }
            set
            {
                tagCategoryCombinationBox.SelectedIndex = (int)value;
            }
        }

        private int m_LanguageId;

        public int LanguageId
        {
            get { return m_LanguageId; }
            set
            {
                m_LanguageId = value;
                UpdateControls();
            }
        }

        private bool m_Listen = true;

        private IList<CategoryForLanguage> m_Categories;
        private IList<TagForLanguage> m_Tags;
        private int m_SelectedCategoryId = -1;
        private TagsFilterMode m_FilterMode = TagsFilterMode.NormalFilter;

        public TagsFilterMode FilterMode
        {
            get { return m_FilterMode; }
            set
            {
                m_Listen = false;
                switch (value)
                {
                    case TagsFilterMode.NoFilter:
                        allFilesButton.IsChecked = true;
                        normalFilterButton.IsChecked = false;
                        noTagsFilterButton.IsChecked = false;
                        categoriesBox.IsEnabled = false;
                        tagCategoryCombinationBox.IsEnabled = false;
                        tagsBox.IsEnabled = false;
                        break;
                    case TagsFilterMode.UntaggedFiles:
                        noTagsFilterButton.IsChecked = true;
                        normalFilterButton.IsChecked = false;
                        allFilesButton.IsChecked = false;
                        categoriesBox.IsEnabled = false;
                        tagCategoryCombinationBox.IsEnabled = false;
                        tagsBox.IsEnabled = false;
                        break;
                    case TagsFilterMode.NormalFilter:
                    default:
                        normalFilterButton.IsChecked = true;
                        allFilesButton.IsChecked = false;
                        noTagsFilterButton.IsChecked = false;
                        tagCategoryCombinationBox.IsEnabled = true;
                        categoriesBox.IsEnabled = true;
                        tagsBox.IsEnabled = true;
                        break;
                }
                m_FilterMode = value;
                m_Listen = true;
            }
        }

        private bool m_AutoUpdateTree = true;

        public bool AutoUpdateTree
        {
            get
            {
                return m_AutoUpdateTree;
            }
            set
            {
                m_AutoUpdateTree = value;
                m_Listen = false;
                autoUpdateBox.IsChecked = value;
                m_Listen = true;
            }

        }

        private void UpdateControls()
        {
            if (m_TagsByCategory == null)
            {
                return;
            }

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
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            m_Listen = true;
        }

        private void categoriesBox_SelectedIndexChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!m_Listen || categoriesBox.SelectedIndex < 0)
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
            foreach (TagForLanguage tag in m_Tags)
            {
                tagsBox.AddItem(tag.Name);
                if (m_SelectedTags.Contains(tag.Id))
                {
                    tagsBox.SetItemCheckState(tagsBox.ItemCount - 1, CheckState.Checked);
                }
            }
        }

        private void tagsBox_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (!m_Listen)
                return;
            if (e.CurrentValue == e.NewValue)
                return;
            int tagId = m_Tags[e.Index].Id;
            int categoryId = m_SelectedCategoryId;
            if (categoryId < 0)
            {
                try
                {
                    List<int> tagIds = new List<int>();
                    tagIds.Add(tagId);
                    var tagInfo = Ares.Tags.TagsModule.GetTagsDB().GetReadInterfaceByLanguage(m_LanguageId).GetTagInfos(tagIds);
                    if (tagInfo.Count > 0)
                    {
                        categoryId = tagInfo[0].CategoryId;
                    }
                    else
                    {
                        MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, "No Info for tag Id!"), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }
                catch (Ares.Tags.TagsDbException ex)
                {
                    MessageBoxes.Show(this, String.Format(StringResources.TagsDbError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            if (e.NewValue == CheckState.Checked)
            {
                m_SelectedTags.Add(tagId);
                if (!m_TagsByCategory.ContainsKey(categoryId))
                    m_TagsByCategory[categoryId] = new HashSet<int>();
                m_TagsByCategory[categoryId].Add(tagId);
            }
            else if (e.NewValue == CheckState.Unchecked)
            {
                m_SelectedTags.Remove(tagId);
                if (m_TagsByCategory.ContainsKey(categoryId))
                {
                    m_TagsByCategory[categoryId].Remove(tagId);
                    if (m_TagsByCategory[categoryId].Count == 0)
                        m_TagsByCategory.Remove(categoryId);
                }
            }
        }

        private void normalFilterButton_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!m_Listen || normalFilterButton.IsChecked != true)
                return;
            FilterMode = TagsFilterMode.NormalFilter;
        }

        private void noTagsFilterButton_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!m_Listen || noTagsFilterButton.IsChecked != true)
                return;
            FilterMode = TagsFilterMode.UntaggedFiles;
        }

        private void allFilesButton_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!m_Listen || allFilesButton.IsChecked != true)
                return;
            FilterMode = TagsFilterMode.NoFilter;
        }

        private void autoUpdateBox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!m_Listen)
                return;
            m_AutoUpdateTree = (autoUpdateBox.IsChecked == true);
        }
    }
}
