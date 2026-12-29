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
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Ares.CommonGUI;
using Ares.Data;

namespace Ares.Editor.Controls
{
    /// <summary>
    /// One row of a container grid. The derived controls use the properties they show.
    /// </summary>
    public class ContainerRow : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        private void Set<T>(ref T field, T value, [CallerMemberName] String name = null)
        {
            if (!EqualityComparer<T>.Default.Equals(field, value))
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            }
        }

        /// <summary>Index of the element in the container.</summary>
        public int Index { get; set; }

        private String m_Title = String.Empty;
        public String Title { get { return m_Title; } set { Set(ref m_Title, value); } }

        private String m_Artist = String.Empty;
        public String Artist { get { return m_Artist; } set { Set(ref m_Artist, value); } }

        private String m_Album = String.Empty;
        public String Album { get { return m_Album; } set { Set(ref m_Album, value); } }

        private String m_Condition = String.Empty;
        public String Condition { get { return m_Condition; } set { Set(ref m_Condition, value); } }

        private decimal? m_FixedDelay;
        public decimal? FixedDelay { get { return m_FixedDelay; } set { Set(ref m_FixedDelay, value); } }

        private decimal? m_RandomDelay;
        public decimal? RandomDelay { get { return m_RandomDelay; } set { Set(ref m_RandomDelay, value); } }

        private decimal? m_Chance;
        public decimal? Chance { get { return m_Chance; } set { Set(ref m_Chance, value); } }

        private String m_ToolTip;
        /// <summary>File path and model errors, shown as tool tip of the name.</summary>
        public String ToolTip { get { return m_ToolTip; } set { Set(ref m_ToolTip, value); } }

        private bool m_HasWarning;
        public bool HasWarning { get { return m_HasWarning; } set { Set(ref m_HasWarning, value); } }

        private bool m_HasError;
        public bool HasError { get { return m_HasError; } set { Set(ref m_HasError, value); } }
    }

    /// <summary>
    /// Base class of the controls that show the elements of a container in a grid:
    /// selection, drag &amp; drop, clipboard, context menu with effects.
    /// The derived control calls <see cref="AttachGridEvents"/> after InitializeComponent.
    /// </summary>
    public class ContainerControl : UserControl, Actions.IContainerDisplay
    {
        public event EventHandler<ElementDoubleClickEventArgs> ElementDoubleClick;

        public event EventHandler<ElementImportEventArgs> ElementsImported;

        protected readonly ObservableCollection<ContainerRow> Rows = new ObservableCollection<ContainerRow>();

        public void AddElements(IList<IElement> elements, int insertionRow)
        {
            bool oldListen = listen;
            listen = false;
            Actions.Actions.Instance.AddNew(new Actions.AddContainerElementsAction(mMassOperationControl, ElementsContainer, elements, insertionRow), m_Project);
            RefillGrid();
            ScrollToRow(insertionRow);
            listen = oldListen;
        }

        public void AddImportedElements(IList<IXmlWritable> elements, int insertionRow)
        {
            // a link (also a copied one) that would start this container again is refused (T7)
            List<IXmlWritable> allowedElements = elements.Where(element => !ReferenceCycles.WouldCreateCycle(ElementsContainer, element, false)).ToList();
            if (allowedElements.Count < elements.Count)
            {
                Ui.Post(() => MessageBoxes.Show(this, StringResources.LinkStartsItself, "Ares", MessageBoxButtons.OK, MessageBoxIcon.Warning));
                elements = allowedElements;
                if (elements.Count == 0)
                    return;
            }
            bool oldListen = listen;
            listen = false;
            Actions.Actions.Instance.AddNew(new Actions.AddImportedContainerElementsAction(mMassOperationControl, ElementsContainer, elements, insertionRow), m_Project);
            RefillGrid();
            ScrollToRow(insertionRow);
            listen = oldListen;
        }

        private void ScrollToRow(int row)
        {
            if (Rows.Count == 0)
                return;
            int index = row < 0 ? 0 : (row < Rows.Count ? row : Rows.Count - 1);
            Grid.ScrollIntoView(Rows[index], null);
        }

        protected bool listen = true;

        private class MassOperationControl : Actions.IContainerDisplay
        {
            private ContainerControl mControl;

            public MassOperationControl(ContainerControl control)
            {
                mControl = control;
            }

            public bool BeginMassAction()
            {
                return mControl.BeginMassAction();
            }

            public void EndMassAction(bool oldVal)
            {
                mControl.EndMassAction(oldVal);
            }
        }

        private MassOperationControl mMassOperationControl;

        protected ContainerControl()
        {
            mMassOperationControl = new MassOperationControl(this);
        }

        private ContextMenu m_GridContextMenu;
        private MenuItem m_EditMenuItem, m_EffectsMenuItem, m_CutMenuItem, m_CopyMenuItem, m_PasteMenuItem, m_DeleteMenuItem;
        private ContextMenu m_ColumnMenu;

        protected void AttachGridEvents()
        {
            Grid.ItemsSource = Rows;
            Grid.AddHandler(PointerPressedEvent, Grid_PointerPressed, RoutingStrategies.Tunnel, true);
            Grid.AddHandler(PointerMovedEvent, Grid_PointerMoved, RoutingStrategies.Tunnel, true);
            Grid.AddHandler(PointerReleasedEvent, Grid_PointerReleased, RoutingStrategies.Tunnel, true);
            Grid.AddHandler(ContextRequestedEvent, Grid_ContextRequested, RoutingStrategies.Bubble, true);
            Grid.AddHandler(KeyDownEvent, Grid_KeyDown, RoutingStrategies.Bubble, false);
            Grid.DoubleTapped += Grid_DoubleTapped;
            Grid.CellEditEnded += Grid_CellEditEnded;
            Grid.SelectionChanged += (s, e) => OnSelectionChanged();
            CreateGridContextMenu();
        }

        private void CreateGridContextMenu()
        {
            m_EditMenuItem = new MenuItem { Header = UIStrings.ContainerControl_editMenuItem };
            m_EditMenuItem.Click += editMenuItem_Click;
            m_EffectsMenuItem = new MenuItem { Header = UIStrings.ContainerControl_effectsMenuItem };
            foreach (var (text, handler) in new (String, EventHandler<RoutedEventArgs>)[] {
                (UIStrings.ContainerControl_volumeToolStripMenuItem, volumeToolStripMenuItem_Click),
                (UIStrings.ContainerControl_balanceToolStripMenuItem, balanceToolStripMenuItem_Click),
                (UIStrings.ContainerControl_pitchToolStripMenuItem, pitchToolStripMenuItem_Click),
                (UIStrings.ContainerControl_volumedBToolStripMenuItem, volumedBToolStripMenuItem_Click),
                (UIStrings.ContainerControl_reverbToolStripMenuItem, reverbToolStripMenuItem_Click),
                (UIStrings.ContainerControl_speakersToolStripMenuItem, speakersToolStripMenuItem_Click),
                (UIStrings.ContainerControl_tempoToolStripMenuItem, tempoToolStripMenuItem_Click) })
            {
                MenuItem item = new MenuItem { Header = text };
                item.Click += handler;
                m_EffectsMenuItem.Items.Add(item);
            }
            m_CutMenuItem = new MenuItem { Header = UIStrings.ContainerControl_cutMenuItem, InputGesture = new KeyGesture(Key.X, KeyModifiers.Control) };
            m_CutMenuItem.Click += cutMenuItem_Click;
            m_CopyMenuItem = new MenuItem { Header = UIStrings.ContainerControl_copyMenuItem, InputGesture = new KeyGesture(Key.C, KeyModifiers.Control) };
            m_CopyMenuItem.Click += copyMenuItem_Click;
            m_PasteMenuItem = new MenuItem { Header = UIStrings.ContainerControl_pasteMenuItem, InputGesture = new KeyGesture(Key.V, KeyModifiers.Control) };
            m_PasteMenuItem.Click += pasteMenuItem_Click;
            m_DeleteMenuItem = new MenuItem { Header = UIStrings.ContainerControl_deleteMenuItem, InputGesture = new KeyGesture(Key.Delete) };
            m_DeleteMenuItem.Click += deleteMenuItem_Click;
            m_GridContextMenu = new ContextMenu();
            m_GridContextMenu.Items.Add(m_EditMenuItem);
            m_GridContextMenu.Items.Add(m_EffectsMenuItem);
            m_GridContextMenu.Items.Add(new Separator());
            m_GridContextMenu.Items.Add(m_CutMenuItem);
            m_GridContextMenu.Items.Add(m_CopyMenuItem);
            m_GridContextMenu.Items.Add(m_PasteMenuItem);
            m_GridContextMenu.Items.Add(new Separator());
            m_GridContextMenu.Items.Add(m_DeleteMenuItem);
            m_GridContextMenu.Opening += gridContextMenu_Opening;
        }

        /// <summary>
        /// Lets the user show or hide the artist and album columns through the column headers' context menu.
        /// </summary>
        protected void InitMusicColumns(DataGridColumn artistColumn, DataGridColumn albumColumn, bool hasMusicColumns,
            Func<bool> showArtist, Action<bool> setShowArtist, Func<bool> showAlbum, Action<bool> setShowAlbum)
        {
            artistColumn.IsVisible = hasMusicColumns && showArtist();
            albumColumn.IsVisible = hasMusicColumns && showAlbum();
            if (!hasMusicColumns)
            {
                m_ColumnMenu = null;
                return;
            }
            MenuItem artistItem = new MenuItem { Header = UIStrings.ContainerControl_artistMenuItem, ToggleType = MenuItemToggleType.CheckBox };
            MenuItem albumItem = new MenuItem { Header = UIStrings.ContainerControl_albumMenuItem, ToggleType = MenuItemToggleType.CheckBox };
            artistItem.Click += (s, e) => { setShowArtist(artistItem.IsChecked); artistColumn.IsVisible = artistItem.IsChecked; if (m_Project != null) m_Project.Changed = true; };
            albumItem.Click += (s, e) => { setShowAlbum(albumItem.IsChecked); albumColumn.IsVisible = albumItem.IsChecked; if (m_Project != null) m_Project.Changed = true; };
            m_ColumnMenu = new ContextMenu();
            m_ColumnMenu.Items.Add(artistItem);
            m_ColumnMenu.Items.Add(albumItem);
            m_ColumnMenu.Opening += (s, e) => { artistItem.IsChecked = artistColumn.IsVisible; albumItem.IsChecked = albumColumn.IsVisible; };
        }

        private void Grid_ContextRequested(object sender, ContextRequestedEventArgs e)
        {
            Visual source = e.Source as Visual;
            if (source != null && source.FindAncestorOfType<DataGridColumnHeader>(true) != null)
            {
                m_ColumnMenu?.Open(Grid);
            }
            else
            {
                m_GridContextMenu.Open(Grid);
            }
            e.Handled = true;
        }

        private void Grid_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyModifiers == KeyModifiers.None && e.Key == Key.Delete && Grid.SelectedItems.Count > 0)
            {
                e.Handled = true;
                WaitForRefillTask();
                RemoveSelectedRows();
            }
            else if (e.KeyModifiers == KeyModifiers.Control && e.Key == Key.C && Grid.SelectedItems.Count > 0)
            {
                e.Handled = true;
                copyMenuItem_Click(this, e);
            }
            else if (e.KeyModifiers == KeyModifiers.Control && e.Key == Key.X && Grid.SelectedItems.Count > 0)
            {
                e.Handled = true;
                cutMenuItem_Click(this, e);
            }
            else if (e.KeyModifiers == KeyModifiers.Control && e.Key == Key.V)
            {
                e.Handled = true;
                pasteMenuItem_Click(this, e);
            }
        }

        private void Grid_DoubleTapped(object sender, TappedEventArgs e)
        {
            ContainerRow row = GetRowAt(e.Source);
            if (row == null)
                return;
            WaitForRefillTask();
            if (Grid.CurrentColumn != null && !Grid.CurrentColumn.IsReadOnly)
            {
                // editable cell (delay, chance): edit it instead of opening the element's editor
                Grid.BeginEdit();
                return;
            }
            OnRowDoubleClick(row);
        }

        /// <summary>Default: open the editor of the element.</summary>
        protected virtual void OnRowDoubleClick(ContainerRow row)
        {
            FireElementDoubleClick(ElementsContainer.GetGeneralElements()[row.Index]);
        }

        private bool m_RefillingRows;

        private void Grid_CellEditEnded(object sender, DataGridCellEditEndedEventArgs e)
        {
            ContainerRow row = e.Row.DataContext as ContainerRow;
            if (row == null || m_RefillingRows)
                return; // during a refill (e.g. by an undo) the edited row no longer matches the container
            bool oldListen = listen;
            listen = false;
            if (e.EditAction == DataGridEditAction.Commit)
            {
                CommitRowEdit(row);
            }
            listen = oldListen;
            // show the values the model has now (also restores a cancelled edit)
            IContainerElement element = ElementsContainer.GetGeneralElements()[row.Index];
            ChangeElementDataInGrid(element.Id, row.Index);
        }

        /// <summary>Writes the edited values of the row into the model (through an action).</summary>
        protected virtual void CommitRowEdit(ContainerRow row)
        {
        }

        protected virtual void OnSelectionChanged()
        {
        }

        protected Ares.Data.IProject m_Project;

        protected void ContainerSet(IProject project)
        {
            m_Project = project;
            if (m_Listening)
            {
                StopListening();
            }
            if (this.IsAttachedToVisualTree())
            {
                StartListening();
            }
            else
            {
                FillGrid();
            }
        }

        // Listens to model changes only while shown; refills the grid when shown again.
        private bool m_Listening;

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            if (ElementsContainer != null && !m_Listening)
            {
                StartListening();
            }
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            if (m_Listening)
            {
                StopListening();
            }
        }

        private void StartListening()
        {
            m_Listening = true;
            Actions.ElementChanges.Instance.AddListener(ElementsContainer.Id, Update);
            Actions.FilesWatcher.Instance.AnyDirChanges += FileDirChanges;
            FillGrid();
        }

        private void StopListening()
        {
            CancelRefillTask();
            foreach (int key in m_ElementsToRows.Keys)
            {
                Actions.ElementChanges.Instance.RemoveListener(key, Update);
            }
            m_ElementsToRows.Clear();
            if (ElementsContainer != null)
                Actions.ElementChanges.Instance.RemoveListener(ElementsContainer.Id, Update);
            Actions.FilesWatcher.Instance.AnyDirChanges -= FileDirChanges;
            m_Listening = false;
        }

        private void FileDirChanges(object sender, EventArgs e)
        {
            Ui.InvokeOrPost(() =>
            {
                if (m_Listening)
                    FillGrid();
            });
        }

        protected int GetElementIndex(ContainerRow row)
        {
            return row.Index;
        }

        /// <summary>The selected rows, in the order of the container.</summary>
        protected List<ContainerRow> SelectedRows
        {
            get { return Grid.SelectedItems.OfType<ContainerRow>().OrderBy(r => r.Index).ToList(); }
        }

        /// <summary>Selects the rows with the element indices.</summary>
        protected void SelectRows(IEnumerable<int> indices)
        {
            Grid.SelectedItems.Clear();
            foreach (int index in indices)
            {
                if (index >= 0 && index < Rows.Count)
                    Grid.SelectedItems.Add(Rows[index]);
            }
        }

        private void FillGrid()
        {
            if (ElementsContainer == null)
                return;
            bool oldListen = listen;
            listen = false;
            RefillGrid();
            listen = oldListen;
        }

        protected void FireElementDoubleClick(Ares.Data.IContainerElement element)
        {
            if (ElementDoubleClick != null)
                ElementDoubleClick(this, new ElementDoubleClickEventArgs(element));
        }

        protected void FireElementsImported(String data, int row)
        {
            if (ElementsImported != null)
                ElementsImported(this, new ElementImportEventArgs(data, row));
        }

        protected void SetElementAttributes(Ares.Data.IContainerElement element, int rowIndex)
        {
            ContainerRow row = Rows[rowIndex];
            String toolTip = null;
            if (element.InnerElement is Ares.Data.IFileElement)
            {
                toolTip = (element.InnerElement as Ares.Data.IFileElement).FilePath;
            }
            IList<Ares.ModelInfo.ModelError> errors = Ares.ModelInfo.ModelChecks.Instance.GetErrorsForElement(element.InnerElement);
            bool onlyWarnings = true;
            foreach (Ares.ModelInfo.ModelError error in errors)
            {
                toolTip = toolTip != null ? toolTip + "\n" + error.Message : error.Message;
                if (error.Severity == ModelInfo.ModelError.ErrorSeverity.Error)
                    onlyWarnings = false;
            }
            row.ToolTip = toolTip;
            row.HasWarning = errors.Count > 0 && onlyWarnings;
            row.HasError = errors.Count > 0 && !onlyWarnings;
        }

        private Task<List<Object>> refillGridTask;
        private CancellationTokenSource tokenSource;

        protected bool CancelRefillTask()
        {
            if (refillGridTask != null)
            {
                if (tokenSource != null)
                {
                    tokenSource.Cancel();
                }
                try
                {
                    refillGridTask.Wait();
                }
                catch (AggregateException)
                { }
                if (tokenSource != null)
                {
                    tokenSource.Dispose();
                    tokenSource = null;
                }
                refillGridTask = null;
                return true;
            }
            else
            {
                return false;
            }
        }

        protected void WaitForRefillTask()
        {
            if (refillGridTask != null)
            {
                try
                {
                    refillGridTask.Wait();
                }
                catch (AggregateException)
                { }
            }
        }

        protected void StartRefillTask()
        {
            // a drop or paste refills the grid (starting a task) and then starts the task again
            CancelRefillTask();
            if (HasAdditionalElementData())
            {
                CancellationTokenSource source = new CancellationTokenSource();
                tokenSource = source;
                var token = source.Token;
                var elements = ElementsContainer.GetGeneralElements();
                refillGridTask = Task.Factory.StartNew(() =>
                {
                    List<Object> ret = new List<object>();
                    foreach (IContainerElement element in elements)
                    {
                        token.ThrowIfCancellationRequested();
                        ret.Add(GetElementData(element));
                    }
                    return ret;
                }, token);
                refillGridTask.ContinueWith((result) =>
                {
                    // only the current task may write its results and clean up
                    if (result.Status == TaskStatus.RanToCompletion && tokenSource == source)
                    {
                        bool cancel = tokenSource.IsCancellationRequested;
                        refillGridTask = null;
                        tokenSource.Dispose();
                        tokenSource = null;
                        if (!cancel)
                        {
                            SetAdditionalGridData(result.Result);
                        }
                    }
                }, TaskScheduler.FromCurrentSynchronizationContext());
            }
        }

        protected void RefillGrid()
        {
            CancelRefillTask();
            StartRefillTask();

            List<int> selected = SelectedRows.Select(r => r.Index).ToList();
            // clearing the rows ends a running cell edit: its row no longer matches the container
            m_RefillingRows = true;
            try
            {
                Rows.Clear();
            }
            finally
            {
                m_RefillingRows = false;
            }
            foreach (int key in m_ElementsToRows.Keys)
            {
                Actions.ElementChanges.Instance.RemoveListener(key, Update);
            }
            m_ElementsToRows.Clear();
            int rowIndex = 0;
            foreach (IContainerElement element in ElementsContainer.GetGeneralElements())
            {
                ContainerRow row = new ContainerRow { Index = rowIndex, Title = element.Title };
                FillRow(row, element);
                Rows.Add(row);
                if (m_Listening)
                {
                    foreach (int id in GetInterestingElementIds(element))
                    {
                        if (!m_ElementsToRows.ContainsKey(id))
                        {
                            m_ElementsToRows[id] = new List<int>();
                            Actions.ElementChanges.Instance.AddListener(id, Update);
                        }
                        m_ElementsToRows[id].Add(rowIndex);
                    }
                }
                SetElementAttributes(element, rowIndex);
                ++rowIndex;
            }
            SelectRows(selected);
        }

        private void SetAdditionalGridData(List<object> data)
        {
            for (int row = 0; row < data.Count && row < Rows.Count; ++row)
            {
                SetAdditionalElementData(row, data[row]);
            }
        }

        protected virtual IEnumerable<int> GetInterestingElementIds(IContainerElement element)
        {
            yield return element.Id;
        }

        private ContainerRow GetRowAt(object source)
        {
            Visual visual = source as Visual;
            DataGridRow gridRow = visual?.FindAncestorOfType<DataGridRow>(true);
            return gridRow?.DataContext as ContainerRow;
        }

        private ContainerRow GetRowAt(Point gridPosition)
        {
            return GetRowAt(Grid.InputHitTest(gridPosition));
        }

        private PointerPressedEventArgs m_DragStartArgs;
        private Point m_DragStartPoint;

        private void Grid_PointerPressed(object sender, PointerPressedEventArgs e)
        {
            m_DragStartArgs = null;
            if (!e.GetCurrentPoint(Grid).Properties.IsLeftButtonPressed)
                return;
            Visual source = e.Source as Visual;
            if (source == null || source.FindAncestorOfType<DataGridColumnHeader>(true) != null)
                return;
            if (GetRowAt(e.Source) != null)
            {
                m_DragStartArgs = e;
                m_DragStartPoint = e.GetPosition(Grid);
            }
        }

        private async void Grid_PointerMoved(object sender, PointerEventArgs e)
        {
            if (m_DragStartArgs == null || !e.GetCurrentPoint(Grid).Properties.IsLeftButtonPressed)
                return;
            Point p = e.GetPosition(Grid);
            if (Math.Abs(p.X - m_DragStartPoint.X) < 4 && Math.Abs(p.Y - m_DragStartPoint.Y) < 4)
                return;
            PointerPressedEventArgs startArgs = m_DragStartArgs;
            m_DragStartArgs = null;
            if (Grid.SelectedItems.Count == 0)
                return;
            Grid.CommitEdit();
            GridDataExchangeData data = new GridDataExchangeData() { SelectedRows = SelectedRows.Select(r => r.Index).ToList(), SerializedData = SerializeSelectedRows() };
            DataTransfer transfer = new DataTransfer();
            transfer.Add(DataTransferItem.Create(GridDataFormat, data));
            dragStoppedHere = false;
            dragStartedHere = true;
            DragDropEffects dropEffect = await DragDrop.DoDragDropAsync(startArgs, transfer, DragDropEffects.Copy | DragDropEffects.Move);
            if (dropEffect == DragDropEffects.Move && !dragStoppedHere)
            {
                RemoveSelectedRows();
            }
            dragStartedHere = false;
        }

        private void Grid_PointerReleased(object sender, PointerReleasedEventArgs e)
        {
            m_DragStartArgs = null;
        }

        /// <summary>In-process format for rows dragged between container grids.</summary>
        internal static readonly DataFormat<GridDataExchangeData> GridDataFormat = DataFormat.CreateInProcessFormat<GridDataExchangeData>("Ares.GridData");

        /// <summary>Clipboard format for copied rows (the serialized elements).</summary>
        private static readonly DataFormat<String> ClipboardFormat = DataFormat.CreateStringApplicationFormat("Ares.GridDataExchange");

        public bool PerformDragEnter(DragEventArgs e)
        {
            acceptDrop = IsEnabled && e.DataTransfer.Contains(GridDataFormat);
            return acceptDrop;
        }

        private DragDropEffects GetDropEffect(DragEventArgs e)
        {
            // which effects the source allows comes in DragEffects
            DragDropEffects allowed = e.DragEffects;
            if ((e.KeyModifiers & KeyModifiers.Control) != 0 && (allowed & DragDropEffects.Copy) != 0)
                return DragDropEffects.Copy;
            else if ((allowed & DragDropEffects.Move) != 0)
                return DragDropEffects.Move;
            else
                return DragDropEffects.None;
        }

        public bool PerformDragOver(DragEventArgs e)
        {
            if (!acceptDrop)
                return false;
            DragDropEffects effect = GetDropEffect(e);
            if (effect == DragDropEffects.None)
                return false;
            e.DragEffects = effect;
            return true;
        }

        public void PerformDragLeave(RoutedEventArgs e)
        {
            acceptDrop = false;
        }

        public bool PerformDrop(DragEventArgs e, out int row)
        {
            ContainerRow targetRow = GetRowAt(e.GetPosition(Grid));
            int targetIndex = targetRow != null ? targetRow.Index : Rows.Count;
            row = targetIndex;
            if (!acceptDrop)
                return false;
            acceptDrop = false;
            GridDataExchangeData data = e.DataTransfer.TryGetValue(GridDataFormat);
            if (data == null)
                return false;
            DragDropEffects effect = GetDropEffect(e);
            e.DragEffects = effect;
            if (dragStartedHere)
            {
                if (effect == DragDropEffects.Move)
                {
                    bool c = CancelRefillTask();
                    MoveRows(data.SelectedRows, targetIndex);
                    dragStoppedHere = true;
                    if (c) StartRefillTask();
                    return true;
                }
                else
                {
                    return false;
                }
            }
            else
            {
                CancelRefillTask();
                FireElementsImported(data.SerializedData, targetIndex);
                StartRefillTask();
                return true;
            }
        }

        protected String SerializeSelectedRows()
        {
            if (Grid.SelectedItems.Count == 0)
                return String.Empty;
            WaitForRefillTask();
            List<IXmlWritable> elements = new List<IXmlWritable>();
            IList<IContainerElement> containerElements = ElementsContainer.GetGeneralElements();
            foreach (ContainerRow row in SelectedRows)
            {
                elements.Add(containerElements[row.Index]);
            }
            StringBuilder builder = new StringBuilder();
            Data.DataModule.ProjectManager.ExportElements(elements, builder);
            return builder.ToString();
        }

        protected void RemoveSelectedRows()
        {
            if (Grid.SelectedItems.Count == 0)
                return;
            WaitForRefillTask();
            bool oldListen = listen;
            listen = false;
            List<IElement> elements = new List<IElement>();
            IList<IContainerElement> containerElements = ElementsContainer.GetGeneralElements();
            List<ContainerRow> selectedRows = SelectedRows;
            int firstIndex = selectedRows[0].Index;
            foreach (ContainerRow row in selectedRows)
            {
                elements.Add(containerElements[row.Index]);
            }
            Grid.SelectedItems.Clear();
            Actions.Actions.Instance.AddNew(new Actions.RemoveContainerElementsAction(mMassOperationControl, ElementsContainer, elements), m_Project);
            RefillGrid();
            // select the row that took the place of the first removed one, so Delete can be pressed again
            if (Rows.Count > 0)
                SelectRows(new int[] { Math.Min(firstIndex, Rows.Count - 1) });
            listen = oldListen;
        }

        private void MoveRows(List<int> rows, int targetIndex)
        {
            bool oldListen = listen;
            listen = false;
            WaitForRefillTask();
            rows.Sort();
            Actions.Actions.Instance.AddNew(new Actions.ReorderContainerElementsAction(ElementsContainer, rows, targetIndex), m_Project);
            RefillGrid();
            listen = oldListen;
        }

        public bool BeginMassAction()
        {
            bool oldVal = listen;
            listen = false;
            return oldVal;
        }

        public void EndMassAction(bool oldVal)
        {
            listen = oldVal;
        }

        private void Update(int elementID, Actions.ElementChanges.ChangeType changeType)
        {
            if (!listen)
                return;
            if (elementID == ElementsContainer.Id && changeType == Actions.ElementChanges.ChangeType.PreRemoved)
            {
                listen = false;
                return;
            }
            else if (elementID == ElementsContainer.Id && changeType == Actions.ElementChanges.ChangeType.Removed)
            {
                listen = true;
                return;
            }
            listen = false;
            CancelRefillTask();
            if (elementID == ElementsContainer.Id && changeType == Actions.ElementChanges.ChangeType.Changed)
            {
                RefillGrid();
            }
            else if (m_ElementsToRows.ContainsKey(elementID))
            {
                if (changeType == Actions.ElementChanges.ChangeType.Removed)
                {
                    RefillGrid();
                }
                else if (changeType == Actions.ElementChanges.ChangeType.Renamed)
                {
                    foreach (int row in m_ElementsToRows[elementID])
                    {
                        ChangeElementDataInGrid(elementID, row);
                    }
                }
                else if (changeType == Actions.ElementChanges.ChangeType.Changed)
                {
                    foreach (int row in m_ElementsToRows[elementID])
                    {
                        ChangeElementDataInGrid(elementID, row);
                        SetElementAttributes(ElementsContainer.GetGeneralElements()[row], row);
                    }
                }
            }
            listen = true;
        }

        private void editMenuItem_Click(object sender, RoutedEventArgs e)
        {
            WaitForRefillTask();
            List<ContainerRow> rows = SelectedRows;
            if (rows.Count > 0)
            {
                FireElementDoubleClick(ElementsContainer.GetGeneralElements()[rows[0].Index]);
            }
        }

        private void deleteMenuItem_Click(object sender, RoutedEventArgs e)
        {
            WaitForRefillTask();
            RemoveSelectedRows();
        }

        private async void pasteMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (!Grid.IsEnabled)
                return;
            String serializedData = await GetClipboardDataAsync();
            if (String.IsNullOrEmpty(serializedData))
                return;
            bool c = CancelRefillTask();
            FireElementsImported(serializedData, Rows.Count);
            if (c) StartRefillTask();
        }

        private async void cutMenuItem_Click(object sender, RoutedEventArgs e)
        {
            WaitForRefillTask();
            await CopyRowsToClipboard();
            RemoveSelectedRows();
        }

        private async void copyMenuItem_Click(object sender, RoutedEventArgs e)
        {
            WaitForRefillTask();
            await CopyRowsToClipboard();
        }

        private async void gridContextMenu_Opening(object sender, CancelEventArgs e)
        {
            bool enable = Grid.IsEnabled && Grid.SelectedItems.Count > 0;
            m_CopyMenuItem.IsEnabled = enable;
            m_CutMenuItem.IsEnabled = enable;
            m_DeleteMenuItem.IsEnabled = enable;
            m_EditMenuItem.IsEnabled = enable;
            m_EffectsMenuItem.IsEnabled = enable;
            m_PasteMenuItem.IsEnabled = false;
            if (Grid.IsEnabled)
            {
                m_PasteMenuItem.IsEnabled = !String.IsNullOrEmpty(await GetClipboardDataAsync());
            }
        }

        private async Task<String> GetClipboardDataAsync()
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard == null)
                return null;
            using (var data = await clipboard.TryGetDataAsync())
            {
                if (data == null)
                    return null;
                return await data.TryGetValueAsync(ClipboardFormat);
            }
        }

        private async Task CopyRowsToClipboard()
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard == null)
                return;
            String serializedData = SerializeSelectedRows();
            DataTransfer data = new DataTransfer();
            data.Add(DataTransferItem.Create(ClipboardFormat, serializedData));
            await clipboard.SetDataAsync(data);
        }

        protected virtual DataGrid Grid { get { return null; } }
        protected virtual Ares.Data.IGeneralElementContainer ElementsContainer { get { return null; } }

        /// <summary>Fills the row's columns (besides the title) from the element.</summary>
        protected virtual void FillRow(ContainerRow row, IContainerElement element)
        {
        }

        protected virtual bool HasAdditionalElementData()
        {
            return false;
        }

        protected virtual void SetAdditionalElementData(int row, Object data)
        {
        }

        protected virtual object GetElementData(IContainerElement element)
        {
            return null;
        }

        protected virtual void ChangeElementDataInGrid(int elementID, int row)
        {
        }

        private Dictionary<int, List<int>> m_ElementsToRows = new Dictionary<int, List<int>>();

        private bool dragStartedHere = false;
        private bool acceptDrop = false;
        private bool dragStoppedHere = false;

        private IList<IFileElement> GetAllSelectedFileElements()
        {
            List<IXmlWritable> elements = new List<IXmlWritable>();
            IList<IContainerElement> containerElements = ElementsContainer.GetGeneralElements();
            foreach (ContainerRow row in SelectedRows)
            {
                elements.Add(containerElements[row.Index]);
            }
            Ares.ModelInfo.FileLists fileLists = new ModelInfo.FileLists(ModelInfo.DuplicateRemoval.None);
            return fileLists.GetAllFiles(elements);
        }

        private async void volumeToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var list = GetAllSelectedFileElements();
            if (list.Count == 0) return;
            var convertedList = new List<IEffectsElement>();
            convertedList.AddRange(list);
            FileVolumeDialog dialog = new FileVolumeDialog(convertedList, m_Project);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                dialog.UpdateAction();
                Actions.Actions.Instance.AddNew(dialog.Action, m_Project);
            }
        }

        private async void balanceToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var list = GetAllSelectedFileElements();
            if (list.Count == 0) return;
            BalanceDialog dialog = new BalanceDialog(list, m_Project);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                dialog.UpdateAction();
                Actions.Actions.Instance.AddNew(dialog.Action, m_Project);
            }
        }

        private async void pitchToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var list = GetAllSelectedFileElements();
            if (list.Count == 0) return;
            PitchDialog dialog = new PitchDialog(list, m_Project);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                dialog.UpdateAction();
                Actions.Actions.Instance.AddNew(dialog.Action, m_Project);
            }
        }

        private async void volumedBToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var list = GetAllSelectedFileElements();
            if (list.Count == 0) return;
            VolumeDBDialog dialog = new VolumeDBDialog(list, m_Project);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                dialog.UpdateAction();
                Actions.Actions.Instance.AddNew(dialog.Action, m_Project);
            }
        }

        private async void reverbToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var list = GetAllSelectedFileElements();
            if (list.Count == 0) return;
            ReverbDialog dialog = new ReverbDialog(list, m_Project);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                dialog.UpdateAction();
                Actions.Actions.Instance.AddNew(dialog.Action, m_Project);
            }
        }

        private async void speakersToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var list = GetAllSelectedFileElements();
            if (list.Count == 0) return;
            SpeakersDialog dialog = new SpeakersDialog(list, m_Project);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                dialog.UpdateAction();
                Actions.Actions.Instance.AddNew(dialog.Action, m_Project);
            }
        }

        private async void tempoToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var list = GetAllSelectedFileElements();
            if (list.Count == 0) return;
            TempoDialog dialog = new TempoDialog(list, m_Project);
            if (await dialog.ShowModal(this) == DialogResult.OK)
            {
                dialog.UpdateAction();
                Actions.Actions.Instance.AddNew(dialog.Action, m_Project);
            }
        }

    }

    public class ElementDoubleClickEventArgs : EventArgs
    {
        public Ares.Data.IContainerElement Element { get; private set; }

        public ElementDoubleClickEventArgs(Ares.Data.IContainerElement element)
        {
            Element = element;
        }
    }

    public class ElementImportEventArgs : EventArgs
    {
        public String SerializedData { get; private set; }
        public int InsertionRow { get; private set; }

        public ElementImportEventArgs(String data, int row)
        {
            SerializedData = data;
            InsertionRow = row;
        }
    }

    class GridDataExchangeData
    {
        public List<int> SelectedRows { get; set; }
        public String SerializedData { get; set; }
    }

}
