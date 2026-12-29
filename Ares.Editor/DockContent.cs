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
using System.ComponentModel;
using Avalonia.Controls;

namespace Ares.Editor
{
    /// <summary>
    /// Where a docked window is shown first.
    /// </summary>
    public enum DockState
    {
        Document,
        DockLeft,
        DockRight,
        DockBottom
    }

    /// <summary>
    /// Content of a docked window: a tool window (explorers, volumes, errors) or a document (editors).
    /// Replaces DockPanelSuite's DockContent. A tool window with HideOnClose is hidden when its
    /// tab is closed and keeps its state; other windows are closed and fire Closed.
    /// </summary>
    public class DockContent : UserControl
    {
        private String m_Text = String.Empty;

        public DockContent()
        {
            // a background makes the whole window hit-testable, e.g. as a drop target
            Background = Avalonia.Media.Brushes.Transparent;
        }

        /// <summary>The tab title.</summary>
        public String Text
        {
            get
            {
                return m_Text;
            }
            set
            {
                m_Text = value ?? String.Empty;
                if (Dockable != null)
                {
                    Dockable.Title = m_Text;
                }
            }
        }

        /// <summary>Hide instead of closing (tool windows).</summary>
        public bool HideOnClose { get; set; }

        /// <summary>Where the window is shown first.</summary>
        public DockState ShowHint { get; set; } = DockState.Document;

        /// <summary>The dock host, set when the window is shown.</summary>
        public EditorDock DockPanel { get; internal set; }

        /// <summary>The dock model element of this window.</summary>
        internal Dock.Model.Core.IDockable Dockable { get; set; }

        /// <summary>Id of the window in the layout; windows that exist once use a fixed id.</summary>
        public virtual String PersistString
        {
            get
            {
                return GetType().Name + "_" + GetHashCode();
            }
        }

        public bool IsHidden
        {
            get
            {
                return DockPanel == null || DockPanel.IsHidden(this);
            }
        }

        public void Show(EditorDock dock)
        {
            dock.Show(this);
        }

        public void Activate()
        {
            DockPanel?.Activate(this);
        }

        public void Close()
        {
            DockPanel?.Close(this);
        }

        /// <summary>Fired before the window closes; may be cancelled.</summary>
        public event EventHandler<CancelEventArgs> Closing;

        /// <summary>Fired after the window was closed (not when it is only hidden).</summary>
        public event EventHandler Closed;

        internal bool FireClosing()
        {
            CancelEventArgs args = new CancelEventArgs();
            OnClosing(args);
            return !args.Cancel;
        }

        internal void FireClosed()
        {
            OnClosed();
        }

        protected virtual void OnClosing(CancelEventArgs e)
        {
            Closing?.Invoke(this, e);
        }

        protected virtual void OnClosed()
        {
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }
}
