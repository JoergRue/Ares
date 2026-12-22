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
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Avalonia.Threading;
using Dock.Avalonia.Controls;
using Dock.Model.Avalonia;
using Dock.Model.Avalonia.Controls;
using Dock.Model.Controls;
using Dock.Model.Core;

namespace Ares.Editor
{
    /// <summary>
    /// The Editor's docking area (Dock.Avalonia): tool windows left, right and at the bottom,
    /// element editors as documents in the middle. Replaces DockPanelSuite's DockPanel.
    /// </summary>
    public class EditorDock
    {
        private readonly Factory m_Factory;
        private readonly IRootDock m_Root;
        private readonly DocumentDock m_Documents;
        private readonly ToolDock m_Left;
        private readonly ToolDock m_Right;
        private readonly ToolDock m_Bottom;
        private readonly ProportionalDock m_Main;
        private readonly ProportionalDock m_Center;
        private readonly Dictionary<IDockable, DockContent> m_Contents = new Dictionary<IDockable, DockContent>();

        public EditorDock(DockControl control, String emptyDocumentsText)
        {
            m_Factory = new Factory();
            // without this, a window dropped outside a dock area floats in a window that is never shown
            m_Factory.DefaultHostWindowLocator = () => new Dock.Avalonia.Controls.HostWindow();
            m_Left = new ToolDock { Id = "Left", Alignment = Alignment.Left, Proportion = 0.22 };
            m_Right = new ToolDock { Id = "Right", Alignment = Alignment.Right, Proportion = 0.28 };
            m_Bottom = new ToolDock { Id = "Bottom", Alignment = Alignment.Bottom, Proportion = 0.25 };
            m_Documents = new DocumentDock { Id = "Documents", IsCollapsable = false, CanCreateDocument = false, EmptyContent = emptyDocumentsText };
            m_Left.VisibleDockables = m_Factory.CreateList<IDockable>();
            m_Right.VisibleDockables = m_Factory.CreateList<IDockable>();
            m_Bottom.VisibleDockables = m_Factory.CreateList<IDockable>();
            m_Documents.VisibleDockables = m_Factory.CreateList<IDockable>();
            var center = m_Center = new ProportionalDock
            {
                Id = "Center",
                Orientation = Orientation.Vertical,
                IsCollapsable = false,
                VisibleDockables = m_Factory.CreateList<IDockable>(m_Documents, new ProportionalDockSplitter(), m_Bottom)
            };
            var main = m_Main = new ProportionalDock
            {
                Id = "Main",
                Orientation = Orientation.Horizontal,
                IsCollapsable = false,
                VisibleDockables = m_Factory.CreateList<IDockable>(m_Left, new ProportionalDockSplitter(), center, new ProportionalDockSplitter(), m_Right)
            };
            m_Root = m_Factory.CreateRootDock();
            m_Root.Id = "Root";
            m_Root.VisibleDockables = m_Factory.CreateList<IDockable>(main);
            m_Root.ActiveDockable = main;
            m_Root.DefaultDockable = main;
            m_Factory.InitLayout(m_Root);
            m_Factory.DockableClosing += Factory_DockableClosing;
            m_Factory.DockableClosed += Factory_DockableClosed;
            control.Factory = m_Factory;
            control.Layout = m_Root;
        }

        /// <summary>All open documents (element editors, tag editors), including floating ones.</summary>
        public IList<DockContent> Documents
        {
            get
            {
                return m_Contents.Where(entry => entry.Key is IDocument).Select(entry => entry.Value).ToList();
            }
        }

        public void Show(DockContent content)
        {
            if (content.Dockable == null)
            {
                IDockable dockable;
                if (content.ShowHint == DockState.Document)
                {
                    dockable = new Document { Id = content.PersistString, Title = content.Text, Content = content, CanFloat = true };
                }
                else
                {
                    dockable = new Tool { Id = content.PersistString, Title = content.Text, Content = content, CanFloat = true, CanPin = true };
                }
                content.Dockable = dockable;
                content.DockPanel = this;
                m_Contents[dockable] = content;
                SavedWindow saved = null;
                if (content.ShowHint != DockState.Document)
                    m_SavedWindows.TryGetValue(content.PersistString, out saved);
                IDock target = GetTargetDock(content, saved);
                if (saved != null && target.VisibleDockables != null)
                {
                    // keep the saved order of the tabs, whatever order the windows are created in
                    int index = target.VisibleDockables.Count(d => m_Contents.TryGetValue(d, out DockContent other)
                        && m_SavedWindows.TryGetValue(other.PersistString, out SavedWindow otherSaved) && otherSaved.Order < saved.Order);
                    m_Factory.InsertDockable(target, dockable, index);
                }
                else
                {
                    m_Factory.AddDockable(target, dockable);
                }
            }
            else if (IsHidden(content))
            {
                Reattach(content);
            }
            Activate(content);
        }

        /// <summary>The dock a window goes to: its saved place, else the place its ShowHint says.</summary>
        private IDock GetTargetDock(DockContent content, SavedWindow saved)
        {
            ToolDock toolDock = content.ShowHint switch
            {
                DockState.DockLeft => m_Left,
                DockState.DockRight => m_Right,
                DockState.DockBottom => m_Bottom,
                _ => null
            };
            if (toolDock == null)
                return m_Documents;
            if (saved != null)
                toolDock = GetToolDock(saved.Dock) ?? toolDock;
            return AttachToolDock(toolDock) ? toolDock : m_Documents;
        }

        /// <summary>
        /// Puts a tool area back into the main window's layout if it was removed (when the user moved
        /// all its windows away) or floats in its own window.
        /// </summary>
        private bool AttachToolDock(ToolDock toolDock)
        {
            if (IsInLayout(toolDock))
            {
                if (!IsFloating(toolDock))
                    return true;
                // Dock moves the whole area into a floating window when its last window is floated
                m_Factory.RemoveDockable(toolDock, false);
                toolDock.Owner = null;
            }
            ProportionalDock parent = toolDock == m_Bottom ? m_Center : m_Main;
            if (!IsInLayout(parent) || parent.VisibleDockables == null)
                return false;
            if (toolDock == m_Left)
            {
                m_Factory.InsertDockable(parent, toolDock, 0);
                m_Factory.InsertDockable(parent, new ProportionalDockSplitter(), 1);
            }
            else
            {
                m_Factory.AddDockable(parent, new ProportionalDockSplitter());
                m_Factory.AddDockable(parent, toolDock);
            }
            return true;
        }

        /// <summary>
        /// Whether the dockable can be seen: in the main window's layout (also pinned) or in an open floating window.
        /// </summary>
        private bool IsInLayout(IDockable dockable)
        {
            if (m_Factory.IsDockablePinned(dockable, m_Root))
                return true;
            IDockable current = dockable;
            while (current.Owner is IDock owner)
            {
                if (owner.VisibleDockables == null || !owner.VisibleDockables.Contains(current))
                    return false;
                current = owner;
            }
            return current == m_Root || (current is IRootDock && m_Root.Windows != null && m_Root.Windows.Any(w => w.Layout == current));
        }

        /// <summary>
        /// Brings a window that can't be seen (hidden, or left in a floating window that was closed)
        /// back to its dock area.
        /// </summary>
        private void Reattach(DockContent content)
        {
            IDockable dockable = content.Dockable;
            if (m_Root.HiddenDockables != null && m_Root.HiddenDockables.Contains(dockable))
            {
                m_Factory.RestoreDockable(dockable);
                if (IsInLayout(dockable))
                    return;
            }
            // Hidden in another (floating) layout, or its dock is gone: move it to the main window
            foreach (IRootDock root in GetRoots(dockable))
            {
                root.HiddenDockables?.Remove(dockable);
            }
            if (dockable.Owner is IDock owner && owner.VisibleDockables != null && owner.VisibleDockables.Contains(dockable))
            {
                m_Factory.RemoveDockable(dockable, false);
            }
            dockable.Owner = null;
            dockable.OriginalOwner = null;
            m_SavedWindows.TryGetValue(content.PersistString, out SavedWindow saved);
            m_Factory.AddDockable(GetTargetDock(content, saved), dockable);
        }

        private IEnumerable<IRootDock> GetRoots(IDockable dockable)
        {
            foreach (IDockable start in new[] { dockable.Owner, dockable.OriginalOwner })
            {
                IDockable current = start;
                while (current != null && !(current is IRootDock))
                    current = current.Owner;
                if (current is IRootDock root)
                    yield return root;
            }
        }

        public bool IsHidden(DockContent content)
        {
            IDockable dockable = content.Dockable;
            if (dockable == null || !m_Contents.ContainsKey(dockable))
                return true;
            return !IsInLayout(dockable);
        }

        /// <summary>Shows a hidden tool window, hides a visible one.</summary>
        public void ToggleVisible(DockContent content)
        {
            if (IsHidden(content))
                Show(content);
            else
                Hide(content);
        }

        public void Hide(DockContent content)
        {
            if (content.Dockable != null && !IsHidden(content))
            {
                if (IsFloating(content.Dockable))
                {
                    // hide it in the main window, so that showing it again puts it back there
                    Reattach(content);
                    CloseEmptyWindows();
                }
                m_Factory.HideDockable(content.Dockable);
            }
        }

        private bool IsFloating(IDockable dockable)
        {
            IDockable current = dockable;
            while (current.Owner != null)
                current = current.Owner;
            return current != m_Root;
        }

        /// <summary>Closes floating windows that no longer hold any tool window or document.</summary>
        private void CloseEmptyWindows()
        {
            if (m_Root.Windows == null)
                return;
            foreach (IDockWindow window in m_Root.Windows.ToList())
            {
                if (!HasContent(window.Layout))
                    m_Factory.RemoveWindow(window);
            }
        }

        private bool HasContent(IDockable dockable)
        {
            if (dockable == null)
                return false;
            if (m_Contents.ContainsKey(dockable))
                return true;
            return dockable is IDock dock && dock.VisibleDockables != null && dock.VisibleDockables.Any(HasContent);
        }

        public void Activate(DockContent content)
        {
            IDockable dockable = content.Dockable;
            if (dockable == null || IsHidden(content))
                return;
            if (m_Factory.IsDockablePinned(dockable, m_Root))
            {
                m_Factory.PreviewPinnedDockable(dockable);
            }
            else
            {
                m_Factory.SetActiveDockable(dockable);
                if (dockable.Owner is IDock owner)
                {
                    m_Factory.SetFocusedDockable(owner, dockable);
                }
            }
            if (IsFloating(dockable) && m_Root.Windows != null)
            {
                IDockable top = dockable;
                while (top.Owner != null)
                    top = top.Owner;
                IDockWindow window = m_Root.Windows.FirstOrDefault(w => w.Layout == top);
                (window?.Host as Avalonia.Controls.Window)?.Activate();
            }
            Dispatcher.UIThread.Post(() => content.Focus());
        }

        public void Close(DockContent content)
        {
            if (content.Dockable != null)
            {
                m_Factory.CloseDockable(content.Dockable);
            }
        }

        private class SavedWindow
        {
            public String Dock;
            public int Order;
            public bool Hidden;
            public bool Pinned;
        }

        private readonly Dictionary<String, SavedWindow> m_SavedWindows = new Dictionary<String, SavedWindow>();
        private readonly Dictionary<String, String> m_SavedActiveWindows = new Dictionary<String, String>();

        private ToolDock GetToolDock(String id)
        {
            return id switch
            {
                "Left" => m_Left,
                "Right" => m_Right,
                "Bottom" => m_Bottom,
                _ => null
            };
        }

        private String GetDockId(IDockable dockable)
        {
            if (m_Root.LeftPinnedDockables != null && m_Root.LeftPinnedDockables.Contains(dockable))
                return "Left";
            if (m_Root.RightPinnedDockables != null && m_Root.RightPinnedDockables.Contains(dockable))
                return "Right";
            if ((m_Root.BottomPinnedDockables != null && m_Root.BottomPinnedDockables.Contains(dockable))
                || (m_Root.TopPinnedDockables != null && m_Root.TopPinnedDockables.Contains(dockable)))
                return "Bottom";
            IDock owner = (dockable.OriginalOwner ?? dockable.Owner) as IDock;
            if (owner == m_Left || owner == m_Right || owner == m_Bottom)
                return owner.Id;
            if (owner is IToolDock toolDock)
            {
                // a tool area the user created by splitting, or a floating window
                return toolDock.Alignment switch
                {
                    Alignment.Left => "Left",
                    Alignment.Right => "Right",
                    _ => "Bottom"
                };
            }
            return null;
        }

        /// <summary>
        /// Returns the layout of the tool windows (where they are docked, hidden or pinned,
        /// the size of the tool areas and the active tabs) as an XML fragment.
        /// Open documents and floating windows are not stored.
        /// </summary>
        public String SaveLayout()
        {
            XElement root = new XElement("AresDockLayout", new XAttribute("Version", 1));
            foreach (ToolDock dock in new[] { m_Left, m_Right, m_Bottom })
            {
                XElement dockElement = new XElement("Dock", new XAttribute("Id", dock.Id),
                    new XAttribute("Proportion", dock.Proportion.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                if (dock.ActiveDockable != null && m_Contents.TryGetValue(dock.ActiveDockable, out DockContent active))
                {
                    dockElement.Add(new XAttribute("Active", active.PersistString));
                }
                root.Add(dockElement);
            }
            int order = 0;
            foreach (var entry in m_Contents)
            {
                if (!(entry.Key is ITool))
                    continue;
                String dockId = GetDockId(entry.Key);
                if (dockId == null)
                    continue;
                IDock owner = entry.Key.Owner as IDock;
                int index = owner != null && owner.VisibleDockables != null ? owner.VisibleDockables.IndexOf(entry.Key) : -1;
                root.Add(new XElement("Window",
                    new XAttribute("Id", entry.Value.PersistString),
                    new XAttribute("Dock", dockId),
                    new XAttribute("Order", index >= 0 ? index : 100 + order),
                    new XAttribute("Hidden", IsHidden(entry.Value)),
                    new XAttribute("Pinned", m_Factory.IsDockablePinned(entry.Key, m_Root))));
                ++order;
            }
            return root.ToString(SaveOptions.DisableFormatting);
        }

        /// <summary>
        /// Reads a layout written by SaveLayout. Call it before the tool windows are shown;
        /// then call ApplyLoadedLayout. Layouts of older Ares versions are ignored.
        /// </summary>
        public bool LoadLayout(String layout)
        {
            if (String.IsNullOrEmpty(layout))
                return false;
            XElement root;
            try
            {
                root = XElement.Parse(layout);
            }
            catch (System.Xml.XmlException)
            {
                return false;
            }
            if (root.Name != "AresDockLayout")
                return false;
            foreach (XElement dockElement in root.Elements("Dock"))
            {
                ToolDock dock = GetToolDock((String)dockElement.Attribute("Id"));
                if (dock == null)
                    continue;
                if (Double.TryParse((String)dockElement.Attribute("Proportion"), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out double proportion) && proportion > 0.02 && proportion < 0.9)
                {
                    dock.Proportion = proportion;
                }
                String active = (String)dockElement.Attribute("Active");
                if (!String.IsNullOrEmpty(active))
                    m_SavedActiveWindows[dock.Id] = active;
            }
            foreach (XElement windowElement in root.Elements("Window"))
            {
                String id = (String)windowElement.Attribute("Id");
                String dockId = (String)windowElement.Attribute("Dock");
                if (String.IsNullOrEmpty(id) || GetToolDock(dockId) == null)
                    continue;
                m_SavedWindows[id] = new SavedWindow
                {
                    Dock = dockId,
                    Order = (int?)windowElement.Attribute("Order") ?? 0,
                    Hidden = (bool?)windowElement.Attribute("Hidden") ?? false,
                    Pinned = (bool?)windowElement.Attribute("Pinned") ?? false
                };
            }
            return true;
        }

        /// <summary>Hides, pins and activates the tool windows as the loaded layout says.</summary>
        public void ApplyLoadedLayout()
        {
            foreach (var entry in m_Contents.ToList())
            {
                if (!m_SavedWindows.TryGetValue(entry.Value.PersistString, out SavedWindow saved))
                    continue;
                if (saved.Hidden)
                    Hide(entry.Value);
                else if (saved.Pinned && !m_Factory.IsDockablePinned(entry.Key, m_Root))
                    m_Factory.PinDockable(entry.Key);
            }
            foreach (var entry in m_SavedActiveWindows)
            {
                ToolDock dock = GetToolDock(entry.Key);
                IDockable dockable = dock?.VisibleDockables?.FirstOrDefault(d => m_Contents.TryGetValue(d, out DockContent content) && content.PersistString == entry.Value);
                if (dockable != null)
                    m_Factory.SetActiveDockable(dockable);
            }
            foreach (ToolDock dock in new[] { m_Left, m_Right, m_Bottom })
            {
                if (IsInLayout(dock) && (dock.VisibleDockables == null || dock.VisibleDockables.Count == 0))
                    m_Factory.CollapseDock(dock);
            }
        }

        private void Factory_DockableClosing(object sender, Dock.Model.Core.Events.DockableClosingEventArgs e)
        {
            if (e.Dockable == null || !m_Contents.TryGetValue(e.Dockable, out DockContent content))
                return;
            if (content.HideOnClose)
            {
                e.Cancel = true;
                IDockable dockable = e.Dockable;
                Dispatcher.UIThread.Post(() => m_Factory.HideDockable(dockable));
            }
            else if (!content.FireClosing())
            {
                e.Cancel = true;
            }
        }

        private void Factory_DockableClosed(object sender, Dock.Model.Core.Events.DockableClosedEventArgs e)
        {
            if (e.Dockable == null || !m_Contents.TryGetValue(e.Dockable, out DockContent content))
                return;
            m_Contents.Remove(e.Dockable);
            content.Dockable = null;
            content.DockPanel = null;
            content.FireClosed();
        }
    }
}
