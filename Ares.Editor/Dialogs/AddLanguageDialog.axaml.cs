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
using Avalonia.Interactivity;
using Ares.CommonGUI;

namespace Ares.Editor.Dialogs
{
    public partial class AddLanguageDialog : DialogWindow
    {
        private readonly ErrorProvider errorProvider1 = new ErrorProvider();

        public AddLanguageDialog()
        {
            InitializeComponent();
            okbutton.Click += okbutton_Click;
            cancelButton.Click += (s, e) => Close(DialogResult.Cancel);
            langCodeBox.LostFocus += langCodeBox_Leave;
            nameBox.TextChanged += nameBox_TextChanged;
            nameBox2.TextChanged += nameBox2_TextChanged;
        }

        public void SetCurrentLanguageName(String name)
        {
            nameLabel.Text = String.Format(StringResources.NameInLanguage, name);
        }

        private String m_NameInCurrentLanguage;
        private String m_NameInNewLanguage;
        private String m_LangCode;

        public String NameInCurrentLanguage { get { return m_NameInCurrentLanguage; } }
        public String NameInNewLanguage { get { return m_NameInNewLanguage; } }
        public String LanguageCode { get { return m_LangCode; } }

        private bool CheckName()
        {
            if (String.IsNullOrEmpty(nameBox.Text))
            {
                errorProvider1.SetError(nameBox, StringResources.LanguageMustHaveName);
                return false;
            }
            else
            {
                errorProvider1.SetError(nameBox, String.Empty);
                m_NameInCurrentLanguage = nameBox.Text;
                return true;
            }
        }

        private bool CheckName2()
        {
            if (String.IsNullOrEmpty(nameBox2.Text))
            {
                errorProvider1.SetError(nameBox2, StringResources.LanguageMustHaveTranslation);
                return false;
            }
            else
            {
                errorProvider1.SetError(nameBox2, String.Empty);
                m_NameInNewLanguage = nameBox2.Text;
                return true;
            }
        }

        private bool CheckLangCode()
        {
            if ((langCodeBox.Text ?? String.Empty).Length != 2)
            {
                errorProvider1.SetError(langCodeBox, StringResources.LangCodeWrong);
                return false;
            }
            else
            {
                errorProvider1.SetError(langCodeBox, String.Empty);
                m_LangCode = langCodeBox.Text;
                return true;
            }
        }

        private void nameBox_TextChanged(object sender, EventArgs e)
        {
            CheckName();
        }

        private void nameBox2_TextChanged(object sender, EventArgs e)
        {
            CheckName2();
        }

        private async void okbutton_Click(object sender, RoutedEventArgs e)
        {
            bool res = CheckName();
            res = CheckName2() && res;
            res = CheckLangCode() && res;
            if (!res)
            {
                await MessageBoxes.Show(this, StringResources.CorrectErrorsFirst, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Close(DialogResult.OK);
        }

        private void langCodeBox_Leave(object sender, RoutedEventArgs e)
        {
            CheckLangCode();
        }
    }
}
