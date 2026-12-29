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
using Ares.CommonGUI;

namespace Ares.Editor.Dialogs
{
    public partial class ProjectFilterDialog : DialogWindow
    {
        public ProjectFilterDialog()
        {
            InitializeComponent();
            okButton.Click += (s, e) => Close(DialogResult.OK);
            cancelButton.Click += (s, e) => Close(DialogResult.Cancel);
        }

        public ProjectUseFilterMode FilterMode
        {
            get
            {
                if (noFilterButton.IsChecked == true) return ProjectUseFilterMode.NoFilter;
                else if (onlyUsedFilesButton.IsChecked == true) return ProjectUseFilterMode.UsedFilter;
                else return ProjectUseFilterMode.UnusedFilter;
            }
            set
            {
                switch (value)
                {
                    case ProjectUseFilterMode.NoFilter:
                        noFilterButton.IsChecked = true;
                        break;
                    case ProjectUseFilterMode.UnusedFilter:
                        showNotUsedButton.IsChecked = true;
                        break;
                    case ProjectUseFilterMode.UsedFilter:
                    default:
                        onlyUsedFilesButton.IsChecked = true;
                        break;
                }
            }
        }

        public bool AutoUpdateTree
        {
            get { return autoUpdateBox.IsChecked == true; }
            set { autoUpdateBox.IsChecked = value; }
        }
    }
}
