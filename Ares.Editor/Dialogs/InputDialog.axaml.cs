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
using System.Threading.Tasks;
using Avalonia;
using Ares.CommonGUI;

namespace Ares.Editor.Dialogs
{
    partial class InputDialog : DialogWindow
    {
        public InputDialog()
        {
            InitializeComponent();
            okButton.Click += (s, e) => Close(DialogResult.OK);
            cancelButton.Click += (s, e) => Close(DialogResult.Cancel);
            Opened += (s, e) => { inputBox.Focus(); inputBox.SelectAll(); };
        }

        public String Input
        {
            get
            {
                return inputBox.Text ?? String.Empty;
            }

            set
            {
                inputBox.Text = value;
            }
        }

        public String Prompt
        {
            set
            {
                promptLabel.Text = value;
            }
        }
    }

    public class InputDialogs
    {
        public static Task<(DialogResult Result, String Input)> ShowInputDialog(Visual parent, String title, String prompt)
        {
            return ShowInputDialog(parent, title, prompt, String.Empty);
        }

        public static async Task<(DialogResult Result, String Input)> ShowInputDialog(Visual parent, String title, String prompt, String initial)
        {
            InputDialog dialog = new InputDialog();
            dialog.Prompt = prompt;
            dialog.Title = title;
            dialog.Input = initial;
            DialogResult dialogResult = await dialog.ShowModal(parent);
            return (dialogResult, dialog.Input);
        }
    }
}
