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
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Ares.CommonGUI;
using Ares.Editor.Controls;

namespace Ares.Editor.ElementEditors
{
    class EditorBase : DockContent
    {
        protected int ElementId 
        {
            get
            {
                return m_ElementId;
            }
            set
            {
                if (m_ElementId != -1)
                {
                    EditorRegistry.Instance.UnregisterEditor(m_ElementId);
                }
                m_ElementId = value;
                if (m_ElementId != -1)
                {
                    EditorRegistry.Instance.RegisterEditor(m_ElementId, this);
                }
            }
        }

        protected EditorBase() 
        { 
            m_ElementId = -1;
            ShowHint = DockState.Document;
        }

        public override string PersistString
        {
            get
            {
                return GetType().Name + "_" + (m_ElementId != -1 ? m_ElementId.ToString(System.Globalization.CultureInfo.InvariantCulture) : GetHashCode().ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        protected override void OnClosed()
        {
            if (ElementId != -1)
            {
                EditorRegistry.Instance.UnregisterEditor(ElementId);
            }
            base.OnClosed();
        }

        private int m_ElementId;
    }

    class ContainerEditorBase : EditorBase
    {
        protected virtual Ares.Editor.Controls.ContainerControl ContainerControl
        {
            get
            {
                return null;
            }
        }

        protected virtual Control BigLabel
        {
            get
            {
                return null;
            }
        }

        protected virtual void DisableControls(bool allowStop)
        {
        }

        protected virtual void EnableControls()
        {
        }

        protected Ares.Data.IProject Project { get; set; }

        protected ContainerEditorBase()
            : base()
        {
            AttachDragDropEvents(this);
        }

        private void AttachDragDropEvents(Control control)
        {
            DragDrop.SetAllowDrop(control, true);
            control.AddHandler(DragDrop.DropEvent, Ares.CommonGUI.Ui.Guarded<DragEventArgs>(Editor_DragDrop));
            control.AddHandler(DragDrop.DragEnterEvent, Ares.CommonGUI.Ui.Guarded<DragEventArgs>(Editor_DragEnter));
            control.AddHandler(DragDrop.DragOverEvent, Ares.CommonGUI.Ui.Guarded<DragEventArgs>(Editor_DragOver));
            control.AddHandler(DragDrop.DragLeaveEvent, Editor_DragLeave);
        }

        protected void AttachOtherEvents(Button playButton, Button stopButton)
        {
            ContainerControl.ElementDoubleClick += new System.EventHandler<Ares.Editor.Controls.ElementDoubleClickEventArgs>(this.ContainerControl_ElementDoubleClick);
            ContainerControl.ElementsImported += new EventHandler<ElementImportEventArgs>(ContainerControl_ElementsImported);
            stopButton.Click += this.stopButton_Click;
            playButton.Click += this.playButton_Click;
        }

        private void ContainerControl_ElementsImported(object sender, ElementImportEventArgs e)
        {
            if (String.IsNullOrEmpty(e.SerializedData))
                return;
            Ares.ModelInfo.ModelChecks.Instance.CancelChecks();
            IList<Ares.Data.IXmlWritable> elements = Ares.Data.DataModule.ProjectManager.ImportElementsFromString(e.SerializedData);
            ContainerControl.AddImportedElements(elements, e.InsertionRow);
        }

        protected void ElementSet(Ares.Data.IProject project)
        {
            Project = project;
            Update(m_Element.Id, Actions.ElementChanges.ChangeType.Renamed);
            Actions.ElementChanges.Instance.AddListener(m_Element.Id, Update);
            if (Actions.Playing.Instance.IsElementPlaying(m_Element))
            {
                DisableControls(true);
            }
            else if (Actions.Playing.Instance.IsElementOrSubElementPlaying(m_Element))
            {
                DisableControls(false);
            }
        }

        protected override void OnClosed()
        {
            if (m_Element != null)
            {
                Actions.ElementChanges.Instance.RemoveListener(m_Element.Id, Update);
                Actions.ElementChanges.Instance.RemoveListener(-1, Update);
            }
            base.OnClosed();
        }

        protected void Update(int elementId, Actions.ElementChanges.ChangeType changeType)
        {
            if (!listen)
                return;
            if (elementId == m_Element.Id)
            {
                if (changeType == Actions.ElementChanges.ChangeType.Renamed)
                {
                    this.Text = m_Element.Title;
                }
                else if (changeType == Actions.ElementChanges.ChangeType.Removed)
                {
                    Close();
                }
                else if (changeType == Actions.ElementChanges.ChangeType.Played)
                {
                    DisableControls(false);
                }
                else if (changeType == Actions.ElementChanges.ChangeType.Stopped)
                {
                    EnableControls();
                }
            }
        }

        private void ContainerControl_ElementDoubleClick(object sender, Controls.ElementDoubleClickEventArgs e)
        {
            Editors.ShowEditor(e.Element.InnerElement, m_Element as Ares.Data.IGeneralElementContainer, Project, this.DockPanel);
        }

        protected bool listen = true;
        protected Ares.Data.IElement m_Element;

        private void playButton_Click(object sender, RoutedEventArgs e)
        {
            if (m_Element != null)
            {
                listen = false;
                DisableControls(true);
                Actions.Playing.Instance.PlayElement(m_Element, () => { });
                listen = true;
            }
        }

        private void stopButton_Click(object sender, RoutedEventArgs e)
        {
            Actions.Playing.Instance.StopElement(m_Element);
        }

        private bool m_AcceptDrop;

        // files from a File Explorer, or from the system's file manager
        private bool CanAcceptFiles(DragEventArgs e)
        {
            return ContainerControl.IsEnabled && (e.DataTransfer.Contains(DragAndDrop.FileDragFormat) || e.DataTransfer.Contains(DataFormat.File));
        }

        private void Editor_DragEnter(object sender, DragEventArgs e)
        {
            if (ContainerControl.PerformDragEnter(e))
                return;
            m_AcceptDrop = CanAcceptFiles(e);
        }

        private void Editor_DragLeave(object sender, RoutedEventArgs e)
        {
            ContainerControl.PerformDragLeave(e);
            m_AcceptDrop = false;
        }

        private void Editor_DragOver(object sender, DragEventArgs e)
        {
            if (ContainerControl.PerformDragOver(e))
                return;
            if (!m_AcceptDrop)
                m_AcceptDrop = CanAcceptFiles(e);
            if (m_AcceptDrop)
                e.DragEffects = e.DragEffects & DragDropEffects.Copy;
            else
                e.DragEffects = DragDropEffects.None;
            e.Handled = true;
        }

        private void Editor_DragDrop(object sender, DragEventArgs e)
        {
            int row = 0;
            if (ContainerControl.PerformDrop(e, out row))
            {
                return;
            }
            e.Handled = true;
            m_AcceptDrop = false;
            if (!CanAcceptFiles(e))
            {
                e.DragEffects = DragDropEffects.None;
                return;
            }
            // only copy: the source (e.g. Windows Explorer) must never delete the dropped files
            e.DragEffects = DragDropEffects.Copy;
            List<String> unusableFiles = new List<String>();
            FileDragInfo info = DragAndDrop.GetFileDragInfo(e.DataTransfer, unusableFiles);
            if (unusableFiles.Count > 0)
            {
                // files outside the libraries can't be referenced by the project
                const int maxListed = 10;
                String list = String.Join(Environment.NewLine, unusableFiles.GetRange(0, Math.Min(maxListed, unusableFiles.Count)));
                if (unusableFiles.Count > maxListed)
                    list += Environment.NewLine + "...";
                _ = MessageBoxes.Show(this, String.Format(StringResources.DroppedFilesNotInLibrary, Environment.NewLine, list), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            if (info != null && info.DraggedItems != null && info.DraggedItems.Count > 0)
            {
                if (info.DraggedItems.Count > 1 || info.DraggedItems[0].NodeType == DraggedItemType.Directory)
                {
                    System.Threading.CancellationTokenSource tokenSource = new System.Threading.CancellationTokenSource();
                    TaskProgressMonitor monitor = new TaskProgressMonitor(this, StringResources.AddingFiles, tokenSource);
                    monitor.IncreaseProgress(0.1, StringResources.GettingTitles);
                    var task = DragAndDrop.GetElementsFromDroppedItemsAsync(info, tokenSource.Token, monitor);
                    task.ContinueWith((t) =>
                    {
                        monitor.Close();
                        try
                        {
                            var result = task.Result;
                            if (result != null)
                                ContainerControl.AddElements(result, row);
                        }
                        catch (AggregateException)
                        {
                        }
                    }, tokenSource.Token, System.Threading.Tasks.TaskContinuationOptions.OnlyOnRanToCompletion, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
                    task.ContinueWith((t) =>
                    {
                        monitor.Close();
                    }, tokenSource.Token, System.Threading.Tasks.TaskContinuationOptions.NotOnRanToCompletion, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
                }
                else
                {
                    List<Ares.Data.IElement> elements = new List<Ares.Data.IElement>(DragAndDrop.GetElementsFromDroppedItems(info));
                    ContainerControl.AddElements(elements, row);
                }
            }
        }
    }
}
