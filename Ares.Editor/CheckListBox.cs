/*
 Copyright (c) 2026 [Joerg Ruedenauer]
 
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
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;

namespace Ares.Editor
{
    enum CheckState
    {
        Unchecked,
        Checked,
        Indeterminate
    }

    class ItemCheckEventArgs : EventArgs
    {
        public ItemCheckEventArgs(int index, CheckState newValue, CheckState currentValue)
        {
            Index = index;
            NewValue = newValue;
            CurrentValue = currentValue;
        }

        public int Index { get; private set; }
        public CheckState NewValue { get; private set; }
        public CheckState CurrentValue { get; private set; }
    }

    /// <summary>
    /// An entry of a <see cref="CheckListBox"/>.
    /// </summary>
    class CheckListItem : INotifyPropertyChanged
    {
        private bool? m_IsChecked = false;

        public String Text { get; set; }

        public bool? IsChecked
        {
            get
            {
                return m_IsChecked;
            }
            set
            {
                if (m_IsChecked != value)
                {
                    bool? old = m_IsChecked;
                    m_IsChecked = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsChecked)));
                    CheckedChanged?.Invoke(this, old);
                }
            }
        }

        internal event Action<CheckListItem, bool?> CheckedChanged;

        public event PropertyChangedEventHandler PropertyChanged;

        public override string ToString()
        {
            return Text;
        }
    }

    /// <summary>
    /// A list of check boxes (like WinForms' CheckedListBox): an item that is indeterminate
    /// (e.g. a tag that only some files have) becomes checked when clicked, then unchecked.
    /// </summary>
    class CheckListBox : ListBox
    {
        private readonly ObservableCollection<CheckListItem> m_Items = new ObservableCollection<CheckListItem>();
        private bool m_Setting;

        protected override Type StyleKeyOverride => typeof(ListBox);

        public CheckListBox()
        {
            ItemsSource = m_Items;
            SelectionMode = SelectionMode.Single;
            ItemTemplate = new FuncDataTemplate<CheckListItem>((item, scope) =>
            {
                var box = new CheckBox
                {
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    IsThreeState = false,
                };
                box.Bind(CheckBox.ContentProperty, new Binding(nameof(CheckListItem.Text)));
                box.Bind(CheckBox.IsCheckedProperty, new Binding(nameof(CheckListItem.IsChecked)) { Mode = BindingMode.TwoWay });
                return box;
            });
        }

        /// <summary>Arranges the items in columns (top to bottom, then left to right).</summary>
        public bool MultiColumn
        {
            get
            {
                return ItemsPanel != null && m_MultiColumn;
            }
            set
            {
                m_MultiColumn = value;
                if (value)
                {
                    ItemsPanel = new FuncTemplate<Panel>(() => new WrapPanel { Orientation = Orientation.Vertical });
                    ScrollViewer.SetHorizontalScrollBarVisibility(this, Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);
                    ScrollViewer.SetVerticalScrollBarVisibility(this, Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled);
                }
            }
        }

        private bool m_MultiColumn;

        /// <summary>Fired when the user changes the check state of an item.</summary>
        public event EventHandler<ItemCheckEventArgs> ItemCheck;

        public new int ItemCount
        {
            get
            {
                return m_Items.Count;
            }
        }

        public void ClearItems()
        {
            foreach (CheckListItem item in m_Items)
            {
                item.CheckedChanged -= Item_CheckedChanged;
            }
            m_Items.Clear();
        }

        public int AddItem(String text)
        {
            var item = new CheckListItem { Text = text };
            item.CheckedChanged += Item_CheckedChanged;
            m_Items.Add(item);
            return m_Items.Count - 1;
        }

        public String GetItemText(int index)
        {
            return m_Items[index].Text;
        }

        public void SetItemCheckState(int index, CheckState state)
        {
            m_Setting = true;
            m_Items[index].IsChecked = ToBool(state);
            m_Setting = false;
        }

        public CheckState GetItemCheckState(int index)
        {
            return ToState(m_Items[index].IsChecked);
        }

        public bool GetItemChecked(int index)
        {
            return m_Items[index].IsChecked == true;
        }

        private void Item_CheckedChanged(CheckListItem item, bool? oldValue)
        {
            if (m_Setting)
                return;
            int index = m_Items.IndexOf(item);
            if (index < 0)
                return;
            if (oldValue == null && item.IsChecked == false)
            {
                // indeterminate -> checked on click
                m_Setting = true;
                item.IsChecked = true;
                m_Setting = false;
            }
            ItemCheck?.Invoke(this, new ItemCheckEventArgs(index, ToState(item.IsChecked), ToState(oldValue)));
        }

        private static bool? ToBool(CheckState state)
        {
            switch (state)
            {
                case CheckState.Checked:
                    return true;
                case CheckState.Unchecked:
                    return false;
                default:
                    return null;
            }
        }

        private static CheckState ToState(bool? value)
        {
            return value == true ? CheckState.Checked : (value == false ? CheckState.Unchecked : CheckState.Indeterminate);
        }
    }
}
