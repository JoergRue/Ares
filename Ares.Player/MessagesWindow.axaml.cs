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
using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Material.Icons;

using Ares.Players;
using Ares.CommonGUI;

namespace Ares.Player
{
    /// <summary>A line in the messages window.</summary>
    public class MessageItem
    {
        public IImage Icon { get; set; }
        public String Text { get; set; }
    }

    partial class MessagesWindow : Window
    {
        private readonly ObservableCollection<MessageItem> m_Items = new ObservableCollection<MessageItem>();

        public MessagesWindow()
        {
            InitializeComponent();
            messagesList.ItemsSource = m_Items;
            Messages.Instance.MessageReceived += new MessageReceivedHandler(MessageReceived);
            Closed += (s, e) => Messages.Instance.MessageReceived -= new MessageReceivedHandler(MessageReceived);
            int level = Ares.Settings.Settings.Instance.MessageFilterLevel;
            filterBox.SelectedIndex = level >= 0 && level < filterBox.ItemCount ? level : 0;
        }

        private void RefillList()
        {
            m_Items.Clear();
            foreach (Ares.Players.Message m in Messages.Instance.GetAllMessages())
            {
                AddMessage(m);
            }
        }

        private void MessageReceived(Ares.Players.Message m)
        {
            Ui.InvokeOrPost(() => AddMessage(m));
        }

        private void AddMessage(Ares.Players.Message m)
        {
            if (m.Type >= FilterLevel)
            {
                m_Items.Add(new MessageItem { Icon = GetIcon(m.Type), Text = m.Text });
                messagesList.ScrollIntoView(m_Items.Count - 1);
            }
        }

        private static IImage GetIcon(MessageType type)
        {
            switch (type)
            {
                case MessageType.Debug:
                    return AresIcons.Get(MaterialIconKind.BugOutline, AresIcons.DebugColor);
                case MessageType.Info:
                    return AresIcons.Get(MaterialIconKind.Information, AresIcons.InfoColor);
                case MessageType.Warning:
                    return AresIcons.Get(MaterialIconKind.Alert, AresIcons.WarningColor);
                case MessageType.Error:
                    return AresIcons.Get(MaterialIconKind.AlertCircle, AresIcons.ErrorColor);
                default:
                    return null;
            }
        }

        public MessageType FilterLevel { get; set; }

        private void FilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (filterBox.SelectedIndex < 0)
                return;
            FilterLevel = (MessageType)filterBox.SelectedIndex;
            Ares.Settings.Settings.Instance.MessageFilterLevel = filterBox.SelectedIndex;
            RefillList();
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            m_Items.Clear();
            Messages.Instance.Clear();
        }
    }
}
