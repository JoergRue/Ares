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
using System.Text;
using Avalonia.Interactivity;
using Ares.CommonGUI;

namespace Ares.Editor.Dialogs
{
    public partial class TipOfDayDialog : DialogWindow
    {
        public TipOfDayDialog()
        {
            InitializeComponent();
            nextButton.Click += nextButton_Click;
            prevButton.Click += prevButton_Click;
            okButton.Click += okButton_Click;
        }

        public void SetTips(List<String> tips, int firstTip)
        {
            mTips = tips;
            if (mTips == null)
                mTips = new List<string>();
            mCurrentTip = firstTip;
            if (mCurrentTip < 0 || mCurrentTip >= mTips.Count)
                mCurrentTip = 0;
            if (mCurrentTip < mTips.Count)
                SetTipText(mTips[mCurrentTip]);
            prevButton.IsEnabled = mCurrentTip > 0;
            nextButton.IsEnabled = mCurrentTip + 1 < mTips.Count;
        }

        private int mCurrentTip;
        private List<String> mTips = new List<string>();

        private void SetTipText(String text)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("<html><body style=\"font-family: sans-serif; font-size: 10pt; margin: 6px\">");
            builder.Append(text);
            builder.Append("</body></html>");
            tipPanel.Text = builder.ToString();
        }

        private void prevButton_Click(object sender, RoutedEventArgs e)
        {
            --mCurrentTip;
            if (mCurrentTip >= 0 && mCurrentTip < mTips.Count)
                SetTipText(mTips[mCurrentTip]);
            prevButton.IsEnabled = mCurrentTip > 0;
            nextButton.IsEnabled = mCurrentTip + 1 < mTips.Count;
        }

        private void nextButton_Click(object sender, RoutedEventArgs e)
        {
            ++mCurrentTip;
            if (mCurrentTip >= 0 && mCurrentTip < mTips.Count)
                SetTipText(mTips[mCurrentTip]);
            prevButton.IsEnabled = mCurrentTip > 0;
            nextButton.IsEnabled = mCurrentTip + 1 < mTips.Count;
        }

        private void okButton_Click(object sender, RoutedEventArgs e)
        {
            var settings = Ares.Settings.Settings.Instance;
            settings.LastTipOfTheDay = mCurrentTip;
            settings.ShowTipOfTheDay = dontShowAgainBox.IsChecked != true;
            settings.Commit();
            Close(DialogResult.Cancel);
        }
    }
}
