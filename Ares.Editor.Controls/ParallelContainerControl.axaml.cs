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
    public partial class ParallelContainerControl : ContainerControl
    {
        public ParallelContainerControl()
        {
            InitializeComponent();
            AttachGridEvents();
            elementsGrid.CurrentCellChanged += (s, e) => ActiveRowChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetContainer(IElementContainer<IParallelElement> container, IProject project)
        {
            m_Container = container;
            ContainerSet(project);
        }

        public event EventHandler ActiveRowChanged;

        public IParallelElement ActiveElement
        {
            get
            {
                ContainerRow row = elementsGrid.SelectedItem as ContainerRow;
                if (m_Container.GetElements().Count > 0 && row != null && row.Index < m_Container.GetElements().Count)
                {
                    return m_Container.GetElements()[row.Index];
                }
                else
                {
                    return null;
                }
            }
        }

        protected override void ChangeElementDataInGrid(int elementID, int row)
        {
            Rows[row].Title = Ares.Data.DataModule.ElementRepository.GetElement(elementID).Title;
            ActiveRowChanged?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnSelectionChanged()
        {
            ActiveRowChanged?.Invoke(this, EventArgs.Empty);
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

        private IElementContainer<IParallelElement> m_Container;
    }
}
