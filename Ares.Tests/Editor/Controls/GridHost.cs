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
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Controls
{
    /// <summary>
    /// Hosts an element list (a ContainerControl) in a headless window and drives its grid
    /// through real input: keys, mouse clicks, cell edits and drops. Use it on the UI thread (UiTest.Run).
    /// </summary>
    internal sealed class GridHost
    {
        public Window Window { get; }
        public Ares.Editor.Controls.ContainerControl Control { get; }
        public DataGrid Grid { get; }

        /// <summary>Whether the last drop was taken by the control (PerformDrop returned true).</summary>
        public bool LastDropAccepted { get; private set; }

        public GridHost(Ares.Editor.Controls.ContainerControl control)
        {
            Control = control;
            Window = new Window { Width = 800, Height = 600, Content = control };
            // the element editors pass drag & drop events on to their list like this (EditorBase)
            control.AddHandler(DragDrop.DragEnterEvent, (s, e) => Control.PerformDragEnter(e));
            control.AddHandler(DragDrop.DragOverEvent, (s, e) => Control.PerformDragOver(e));
            control.AddHandler(DragDrop.DropEvent, (s, e) => { int row; LastDropAccepted = Control.PerformDrop(e, out row); });
            Window.Show();
            Grid = control.GetVisualDescendants().OfType<DataGrid>().First();
        }

        public void Close()
        {
            Window.Close();
        }

        /// <summary>Lets the grid lay out and realize its rows.</summary>
        public void Layout()
        {
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
        }

        public IList Rows
        {
            get { return (IList)Grid.ItemsSource; }
        }

        public void SelectRows(params int[] rows)
        {
            Layout();
            Grid.SelectedItems.Clear();
            Grid.SelectedItem = Rows[rows[0]];
            foreach (int row in rows.Skip(1))
                Grid.SelectedItems.Add(Rows[row]);
        }

        public void PressDelete()
        {
            Grid.Focus();
            Window.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null);
            Window.KeyRelease(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null);
            Layout();
        }

        /// <summary>Starts editing the cell and enters the value without committing it.</summary>
        public void StartEditingCell(int row, int column, decimal value)
        {
            SelectRows(row);
            Grid.CurrentColumn = Grid.Columns[column];
            Assert.IsTrue(Grid.BeginEdit(), "cell edit not started");
            Layout();
            NumericUpDown editor = RowVisual(row).GetVisualDescendants().OfType<NumericUpDown>().FirstOrDefault();
            Assert.IsNotNull(editor, "no editing control in row " + row);
            editor.Value = value;
        }

        /// <summary>Edits the cell as the user does: begin the edit, enter the value, commit (Enter).</summary>
        public void EditCell(int row, int column, decimal value)
        {
            StartEditingCell(row, column, value);
            Assert.IsTrue(Grid.CommitEdit(), "cell edit not committed");
            Layout();
        }

        public DataGridRow RowVisual(int row)
        {
            Layout();
            object item = Rows[row];
            DataGridRow visual = Grid.GetVisualDescendants().OfType<DataGridRow>().FirstOrDefault(r => r.DataContext == item && r.IsVisible);
            Assert.IsNotNull(visual, "row " + row + " isn't shown");
            return visual;
        }

        public Point PointInRow(int row)
        {
            DataGridRow visual = RowVisual(row);
            return ToWindow(visual, new Point(5, visual.Bounds.Height / 2));
        }

        public Point PointBelowTheLastRow()
        {
            DataGridRow last = RowVisual(Rows.Count - 1);
            Point point = ToWindow(last, new Point(5, last.Bounds.Height + 10));
            Assert.IsTrue(point.Y < ToWindow(Grid, new Point(0, Grid.Bounds.Height)).Y, "the grid ends right below its last row");
            return point;
        }

        public Point PointInColumnHeader(int column)
        {
            Layout();
            DataGridColumnHeader header = Grid.GetVisualDescendants().OfType<DataGridColumnHeader>()
                .FirstOrDefault(h => h.IsVisible && Equals(h.Content, Grid.Columns[column].Header));
            Assert.IsNotNull(header, "no header for column " + column);
            return ToWindow(header, new Point(header.Bounds.Width / 2, header.Bounds.Height / 2));
        }

        private Point ToWindow(Visual visual, Point point)
        {
            Point? result = visual.TranslatePoint(point, Window);
            Assert.IsTrue(result.HasValue, "no window position for " + visual);
            return result.Value;
        }

        public void DoubleClick(Point point)
        {
            for (int i = 0; i < 2; ++i)
            {
                Window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
                Window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            }
            Layout();
        }

        /// <summary>
        /// Drops rows of this grid at the point, as a move that started in this grid (Grid_PointerMoved).
        /// </summary>
        public void DropOwnRowsAsMove(IList<int> draggedRows, Point point)
        {
            Type controlType = typeof(Ares.Editor.Controls.ContainerControl);
            Type dataType = controlType.Assembly.GetType("Ares.Editor.Controls.GridDataExchangeData", true);
            object data = Activator.CreateInstance(dataType, true);
            dataType.GetProperty("SelectedRows").SetValue(data, new List<int>(draggedRows));
            dataType.GetProperty("SerializedData").SetValue(data, String.Empty);
            object format = controlType.GetField("GridDataFormat", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            MethodInfo create = typeof(DataTransferItem).GetMethods(BindingFlags.Static | BindingFlags.Public)
                .First(m => m.Name == "Create" && m.IsGenericMethodDefinition && m.GetParameters().Length == 2)
                .MakeGenericMethod(dataType);
            DataTransfer transfer = new DataTransfer();
            transfer.Add((DataTransferItem)create.Invoke(null, new object[] { format, data }));
            controlType.GetField("dragStartedHere", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(Control, true);

            LastDropAccepted = false;
            DragDropEffects allowed = DragDropEffects.Copy | DragDropEffects.Move;
            Window.DragDrop(point, RawDragEventType.DragEnter, transfer, allowed, RawInputModifiers.None);
            Window.DragDrop(point, RawDragEventType.DragOver, transfer, allowed, RawInputModifiers.None);
            Window.DragDrop(point, RawDragEventType.Drop, transfer, allowed, RawInputModifiers.None);
            controlType.GetField("dragStartedHere", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(Control, false);
            Layout();
        }
    }
}
