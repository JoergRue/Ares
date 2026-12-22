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

namespace Ares.Editor.ElementEditorControls
{
    public partial class ChoiceContainerControl : Ares.Editor.Controls.ContainerControl
    {
        private bool mHasMusicColumns = false;

        public ChoiceContainerControl()
        {
            InitializeComponent();
            AttachGridEvents();
        }

        public void SetContainer(IElementContainer<IChoiceElement> container, Ares.Data.IProject project, bool hasMusicColumns)
        {
            m_Container = container;
            mHasMusicColumns = hasMusicColumns;
            InitMusicColumns(elementsGrid.Columns[1], elementsGrid.Columns[2], hasMusicColumns,
                () => container.ShowArtistColumn, show => container.ShowArtistColumn = show,
                () => container.ShowAlbumColumn, show => container.ShowAlbumColumn = show);
            ContainerSet(project);
        }

        private IElementContainer<IChoiceElement> m_Container;

        protected override void CommitRowEdit(Ares.Editor.Controls.ContainerRow row)
        {
            int chance = (int)(row.Chance ?? 0);
            IChoiceElement element = m_Container.GetElements()[row.Index];
            if (chance != element.RandomChance)
            {
                Actions.Actions.Instance.AddNew(new Actions.ChoiceElementChangeAction(element, chance), m_Project);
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

        protected override void FillRow(Ares.Editor.Controls.ContainerRow row, IContainerElement element)
        {
            row.Chance = ((IChoiceElement)element).RandomChance;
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
            IChoiceElement choiceElement = m_Container.GetElement(elementID);
            if (choiceElement != null)
            {
                Rows[row].Chance = choiceElement.RandomChance;
            }
        }
    }
}
