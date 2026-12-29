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
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Ares.Data;
using Ares.ModelInfo;

namespace Ares.Editor.Controls
{
    public partial class SequentialContainerControl : ContainerControl
    {
        private bool mHasMusicColumns = false;

        public SequentialContainerControl()
        {
            InitializeComponent();
            AttachGridEvents();
            upButton.Click += upButton_Click;
            downButton.Click += downButton_Click;
        }

        public void SetContainer(ISequentialContainer container, Ares.Data.IProject project, bool hasMusicColumns)
        {
            m_Container = container;
            mHasMusicColumns = hasMusicColumns;
            InitMusicColumns(elementsGrid.Columns[1], elementsGrid.Columns[2], hasMusicColumns,
                () => container.ShowArtistColumn, show => container.ShowArtistColumn = show,
                () => container.ShowAlbumColumn, show => container.ShowAlbumColumn = show);
            ContainerSet(project);
            EnableUpDownButtons();
        }

        protected override void FillRow(ContainerRow row, IContainerElement element)
        {
            ISequentialElement e = (ISequentialElement)element;
            row.FixedDelay = (decimal)e.FixedStartDelay.TotalMilliseconds;
            row.RandomDelay = (decimal)e.MaximumRandomStartDelay.TotalMilliseconds;
        }

        protected override bool HasAdditionalElementData()
        {
            return mHasMusicColumns;
        }

        protected override void SetAdditionalElementData(int row, object data)
        {
            var musicFileInfo = (MusicFileInfo)data;
            if (musicFileInfo != null)
            {
                Rows[row].Artist = musicFileInfo.Artist ?? String.Empty;
                Rows[row].Album = musicFileInfo.Album ?? String.Empty;
            }
        }

        protected override object GetElementData(IContainerElement element)
        {
            return mHasMusicColumns ? element.GetMusicFileInfo() : null;
        }

        protected override void ChangeElementDataInGrid(int elementID, int row)
        {
            var element = Ares.Data.DataModule.ElementRepository.GetElement(elementID);
            Rows[row].Title = element.Title;
            if (mHasMusicColumns)
            {
                var musicFileInfo = element.GetMusicFileInfo();
                Rows[row].Artist = musicFileInfo != null ? (musicFileInfo.Artist ?? String.Empty) : String.Empty;
                Rows[row].Album = musicFileInfo != null ? (musicFileInfo.Album ?? String.Empty) : String.Empty;
            }
            ISequentialElement sequentialElement = m_Container.GetElement(elementID);
            if (sequentialElement != null)
            {
                Rows[row].FixedDelay = (decimal)sequentialElement.FixedStartDelay.TotalMilliseconds;
                Rows[row].RandomDelay = (decimal)sequentialElement.MaximumRandomStartDelay.TotalMilliseconds;
            }
        }

        protected override void CommitRowEdit(ContainerRow row)
        {
            int fixedDelay = (int)(row.FixedDelay ?? 0);
            int randomDelay = (int)(row.RandomDelay ?? 0);
            ISequentialElement element = m_Container.GetElements()[row.Index];
            if (fixedDelay != (int)element.FixedStartDelay.TotalMilliseconds || randomDelay != (int)element.MaximumRandomStartDelay.TotalMilliseconds)
            {
                Actions.Actions.Instance.AddNew(new Actions.SequentialElementChangeAction(element, fixedDelay, randomDelay), m_Project);
            }
        }

        protected override DataGrid Grid
        {
            get
            {
                return elementsGrid;
            }
        }

        protected override IGeneralElementContainer ElementsContainer
        {
            get
            {
                return m_Container;
            }
        }

        private ISequentialContainer m_Container;

        private void MoveSelection(int offset)
        {
            WaitForRefillTask();
            List<int> indices = SelectedRows.Select(r => r.Index).ToList();
            if (indices.Count == 0)
                return;
            Actions.Actions.Instance.AddNew(new Actions.ReorderElementsAction<ISequentialElement>(m_Container, indices, offset), m_Project);
            // note: the action modified the list
            SelectRows(indices);
        }

        private void upButton_Click(object sender, RoutedEventArgs e)
        {
            MoveSelection(-1);
        }

        private void downButton_Click(object sender, RoutedEventArgs e)
        {
            MoveSelection(1);
        }

        protected override void OnSelectionChanged()
        {
            EnableUpDownButtons();
        }

        private void EnableUpDownButtons()
        {
            var selected = SelectedRows;
            upButton.IsEnabled = Rows.Count > 0 && selected.Count > 0 && selected[0].Index != 0;
            downButton.IsEnabled = Rows.Count > 0 && selected.Count > 0 && selected[selected.Count - 1].Index != Rows.Count - 1;
        }
    }
}
