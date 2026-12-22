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
using Avalonia.Input;
using Ares.CommonGUI;

namespace Ares.Editor
{
    partial class ErrorWindow : DockContent
    {
        public interface IErrorWindowClient
        {
            void MoveToElement(Object element);
        }

        public ErrorWindow()
        {
            InitializeComponent();
            HideOnClose = true;
            Text = UIStrings.ErrorWindow_Title;
            messagesGrid.DoubleTapped += messagesGrid_CellDoubleClick;
            Ares.ModelInfo.ModelChecks.Instance.ErrorsUpdated += new EventHandler<EventArgs>(ErrorsUpdated);
            Refill();
        }

        protected override void OnClosed()
        {
            Ares.ModelInfo.ModelChecks.Instance.ErrorsUpdated -= new EventHandler<EventArgs>(ErrorsUpdated);
            base.OnClosed();
        }

        private void ErrorsUpdated(object sender, EventArgs e)
        {
            Ui.InvokeOrPost(Refill);
        }

        public override string PersistString
        {
            get { return "ErrorWindow"; }
        }

        public IErrorWindowClient Client { get; set; }

        public void Refill()
        {
            List<ErrorEntry> entries = new List<ErrorEntry>();
            int maxCount = 500;
            foreach (Ares.ModelInfo.ModelError error in Ares.ModelInfo.ModelChecks.Instance.GetAllErrors())
            {
                entries.Add(new ErrorEntry
                {
                    Icon = error.Severity == ModelInfo.ModelError.ErrorSeverity.Error ? ImageResources.eventlogError : ImageResources.eventlogWarn,
                    Message = error.Message,
                    Element = error.Element
                });
                if (entries.Count == maxCount)
                {
                    break;
                }
            }
            messagesGrid.ItemsSource = entries;
        }

        private void messagesGrid_CellDoubleClick(object sender, TappedEventArgs e)
        {
            if (Client != null && messagesGrid.SelectedItem is ErrorEntry entry)
            {
                Client.MoveToElement(entry.Element);
            }
        }
    }

    /// <summary>A line in the error window.</summary>
    public class ErrorEntry
    {
        public Avalonia.Media.Imaging.Bitmap Icon { get; set; }
        public String Message { get; set; }
        public Object Element { get; set; }
    }
}
