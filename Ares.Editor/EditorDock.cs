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
            m_Left = new ToolDock { Id = "Left", Alignment = Alignment.Left, Proportion = 0.20 };
            m_Right = new ToolDock { Id = "Right", Alignment = Alignment.Right, Proportion = 0.30 };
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
                // Dock's Tool implements IDocument too
                return m_Contents.Where(entry => entry.Key is IDocument && !(entry.Key is ITool)).Select(entry => entry.Value).ToList();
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
            IToolDock toolDock = GetDefaultToolDock(content);
            if (toolDock == null)
                return m_Documents;
            if (saved != null)
            {
                // a document area (also one the user split off) or a tool area of the restored layout
                IDock documentDock = GetDocumentDock(saved.Dock);
                if (documentDock != null)
                    return documentDock;
                toolDock = GetToolDock(saved.Dock) ?? toolDock;
            }
            return AttachToolDock(toolDock) ? toolDock : m_Documents;
        }

        private ToolDock GetDefaultToolDock(DockContent content)
        {
            return content.ShowHint switch
            {
                DockState.DockLeft => m_Left,
                DockState.DockRight => m_Right,
                DockState.DockBottom => m_Bottom,
                _ => null
            };
        }

        /// <summary>
        /// Puts a tool area back into the main window's layout if it was removed (when the user moved
        /// all its windows away) or floats in its own window.
        /// </summary>
        private bool AttachToolDock(IToolDock toolDock)
        {
            if (IsInLayout(toolDock))
            {
                if (!IsFloating(toolDock))
                    return true;
                // Dock moves the whole area into a floating window when its last window is floated
                m_Factory.RemoveDockable(toolDock, false);
                toolDock.Owner = null;
            }
            if (toolDock != m_Left && toolDock != m_Right && toolDock != m_Bottom)
                return false;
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

        private const String DocumentsId = "Documents";
        private const String MainId = "Main";
        private const String CenterId = "Center";

        /// <summary>
        /// A tool area by its id: one of the three standard areas, or one the user created
        /// by splitting (only while it is in the main window's layout).
        /// </summary>
        private IToolDock GetToolDock(String id)
        {
            switch (id)
            {
                case "Left": return m_Left;
                case "Right": return m_Right;
                case "Bottom": return m_Bottom;
            }
            if (String.IsNullOrEmpty(id))
                return null;
            return FindInLayout(m_Main, d => d is IToolDock && d.Id == id) as IToolDock;
        }

        /// <summary>A document area by its id (the standard one, or one the user split off), if it is in the layout.</summary>
        private IDock GetDocumentDock(String id)
        {
            if (id == DocumentsId)
                return m_Documents;
            if (String.IsNullOrEmpty(id))
                return null;
            return FindInLayout(m_Main, d => d is IDocumentDock && d.Id == id) as IDock;
        }

        private static IDockable FindInLayout(IDockable dockable, Func<IDockable, bool> match)
        {
            if (match(dockable))
                return dockable;
            if (dockable is IDock dock && dock.VisibleDockables != null)
            {
                foreach (IDockable child in dock.VisibleDockables)
                {
                    IDockable found = FindInLayout(child, match);
                    if (found != null)
                        return found;
                }
            }
            return null;
        }

        private static IEnumerable<IDock> AllDocks(IDockable dockable)
        {
            if (dockable is IDock dock)
            {
                yield return dock;
                if (dock.VisibleDockables != null)
                {
                    foreach (IDockable child in dock.VisibleDockables.ToList())
                    {
                        foreach (IDock inner in AllDocks(child))
                            yield return inner;
                    }
                }
            }
        }

        /// <summary>
        /// Gives the areas that Dock created when the user split an area (they have no or
        /// duplicate ids) unique ids, so that the windows' places can refer to them.
        /// </summary>
        private void EnsureUniqueDockIds()
        {
            HashSet<String> used = new HashSet<String> { "Left", "Right", "Bottom", DocumentsId, MainId, CenterId };
            int counter = 0;
            foreach (IDock dock in AllDocks(m_Main))
            {
                if (dock == m_Left || dock == m_Right || dock == m_Bottom || dock == m_Documents || dock == m_Main || dock == m_Center)
                    continue;
                if (!(dock is IToolDock) && !(dock is IDocumentDock))
                    continue;
                if (String.IsNullOrEmpty(dock.Id) || used.Contains(dock.Id))
                {
                    String prefix = dock is IToolDock ? "Tools_" : "Documents_";
                    do
                    {
                        ++counter;
                    } while (used.Contains(prefix + counter));
                    dock.Id = prefix + counter;
                }
                used.Add(dock.Id);
            }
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
            if (owner == null)
                return null;
            if (owner == m_Left || owner == m_Right || owner == m_Bottom)
                return owner.Id;
            if (owner == m_Documents)
                return DocumentsId;
            if ((owner is IToolDock || owner is IDocumentDock) && FindInLayout(m_Main, d => d == owner) != null)
            {
                // an area the user created by splitting, or a document area
                return owner.Id;
            }
            if (owner is IToolDock toolDock)
            {
                // a floating window: back to the side it came from
                return toolDock.Alignment switch
                {
                    Alignment.Left => "Left",
                    Alignment.Right => "Right",
                    Alignment.Bottom => "Bottom",
                    Alignment.Top => "Bottom",
                    _ => null
                };
            }
            return null;
        }

        private static String ToInvariant(double value)
        {
            return value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static double? ParseProportion(XElement element)
        {
            String text = (String)element.Attribute("Proportion");
            if (text == "NaN")
                return Double.NaN;
            if (Double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double value)
                && value > 0.02 && value < 0.98)
            {
                return value;
            }
            return null;
        }

        /// <summary>
        /// Writes the main window's dock tree: splits (orientation, sizes), tool areas
        /// (id, side, active window) and document areas. Windows refer to their area by id.
        /// </summary>
        private XElement SaveNode(IDockable dockable)
        {
            XElement element;
            if (dockable is IToolDock toolDock)
            {
                element = new XElement("Tools", new XAttribute("Id", toolDock.Id), new XAttribute("Alignment", toolDock.Alignment.ToString()));
                if (toolDock.ActiveDockable != null && m_Contents.TryGetValue(toolDock.ActiveDockable, out DockContent active))
                {
                    element.Add(new XAttribute("Active", active.PersistString));
                }
            }
            else if (dockable is IDocumentDock)
            {
                element = new XElement("Documents", new XAttribute("Id", dockable == m_Documents ? DocumentsId : dockable.Id));
            }
            else if (dockable is IProportionalDock split && split.VisibleDockables != null)
            {
                String id = dockable == m_Main ? MainId : (dockable == m_Center ? CenterId : null);
                element = new XElement("Split", new XAttribute("Orientation", split.Orientation.ToString()));
                if (id != null)
                    element.Add(new XAttribute("Id", id));
                foreach (IDockable child in split.VisibleDockables)
                {
                    XElement childElement = SaveNode(child);
                    if (childElement != null)
                        element.Add(childElement);
                }
                if (!element.HasElements)
                    return null;
            }
            else
            {
                return null;
            }
            element.Add(new XAttribute("Proportion", ToInvariant(dockable.Proportion)));
            return element;
        }

        /// <summary>
        /// Returns the layout of the tool windows (the dock tree with splits and sizes, where each
        /// window is docked, hidden or pinned, the active tabs) as an XML fragment.
        /// Open documents and floating windows are not stored.
        /// </summary>
        public String SaveLayout()
        {
            EnsureUniqueDockIds();
            XElement root = new XElement("AresDockLayout", new XAttribute("Version", 2));
            if (m_Root.VisibleDockables != null && m_Root.VisibleDockables.Contains(m_Main))
            {
                XElement tree = SaveNode(m_Main);
                if (tree != null)
                    root.Add(new XElement("Layout", tree));
            }
            int order = 0;
            foreach (var entry in m_Contents)
            {
                if (!(entry.Key is ITool))
                    continue;
                String dockId = GetDockId(entry.Key);
                if (dockId == null)
                {
                    // keep at least whether it is hidden; it goes back to its default place
                    dockId = GetDefaultToolDock(entry.Value)?.Id;
                    if (dockId == null)
                        continue;
                }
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

        /// <summary>Checks a saved dock tree before anything of the current layout is changed.</summary>
        private static bool IsValidTree(XElement main)
        {
            if (main == null || main.Name != "Split" || (String)main.Attribute("Id") != MainId)
                return false;
            List<XElement> all = main.DescendantsAndSelf().ToList();
            if (all.Any(e => e.Name != "Split" && e.Name != "Tools" && e.Name != "Documents"))
                return false;
            if (all.Count(e => e.Name == "Documents" && (String)e.Attribute("Id") == DocumentsId) != 1)
                return false;
            if (all.Count(e => e.Name == "Split" && (String)e.Attribute("Id") == CenterId) > 1)
                return false;
            List<String> ids = all.Where(e => e.Name != "Split").Select(e => (String)e.Attribute("Id")).ToList();
            return ids.All(id => !String.IsNullOrEmpty(id)) && ids.Distinct().Count() == ids.Count;
        }

        private IDockable BuildNode(XElement element)
        {
            String id = (String)element.Attribute("Id");
            IDockable result;
            if (element.Name == "Tools")
            {
                IToolDock toolDock = id switch
                {
                    "Left" => m_Left,
                    "Right" => m_Right,
                    "Bottom" => m_Bottom,
                    _ => null
                };
                if (toolDock == null)
                {
                    toolDock = new ToolDock
                    {
                        Id = id,
                        Alignment = Enum.TryParse((String)element.Attribute("Alignment"), out Alignment alignment) ? alignment : Alignment.Unset,
                        VisibleDockables = m_Factory.CreateList<IDockable>()
                    };
                }
                String active = (String)element.Attribute("Active");
                if (!String.IsNullOrEmpty(active))
                    m_SavedActiveWindows[id] = active;
                result = toolDock;
            }
            else if (element.Name == "Documents")
            {
                result = id == DocumentsId ? m_Documents : new DocumentDock
                {
                    Id = id,
                    CanCreateDocument = false,
                    EmptyContent = m_Documents.EmptyContent,
                    VisibleDockables = m_Factory.CreateList<IDockable>()
                };
            }
            else
            {
                List<IDockable> children = new List<IDockable>();
                foreach (XElement childElement in element.Elements())
                {
                    IDockable child = BuildNode(childElement);
                    if (child == null)
                        continue;
                    if (children.Count > 0)
                        children.Add(new ProportionalDockSplitter());
                    children.Add(child);
                }
                if (children.Count == 0)
                    return null;
                ProportionalDock split = id == MainId ? m_Main : (id == CenterId ? m_Center : new ProportionalDock());
                split.Orientation = Enum.TryParse((String)element.Attribute("Orientation"), out Orientation orientation) ? orientation : Orientation.Horizontal;
                split.VisibleDockables = m_Factory.CreateList<IDockable>(children.ToArray());
                result = split;
            }
            double? proportion = ParseProportion(element);
            if (proportion.HasValue && result != m_Main)
                result.Proportion = proportion.Value;
            return result;
        }

        /// <summary>Rebuilds the main window's dock tree as saved, with all areas still empty.</summary>
        private bool RestoreTree(XElement main)
        {
            if (!IsValidTree(main))
                return false;
            BuildNode(main);
            m_Root.ActiveDockable = m_Main;
            m_Factory.InitDockable(m_Main, m_Root);
            return true;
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
            XElement tree = root.Element("Layout")?.Elements().FirstOrDefault();
            if (tree == null || !RestoreTree(tree))
            {
                // version 1: only the sizes and active windows of the three standard areas
                foreach (XElement dockElement in root.Elements("Dock"))
                {
                    IToolDock dock = GetToolDock((String)dockElement.Attribute("Id"));
                    if (dock == null)
                        continue;
                    double? proportion = ParseProportion(dockElement);
                    if (proportion.HasValue && !Double.IsNaN(proportion.Value))
                        dock.Proportion = proportion.Value;
                    String active = (String)dockElement.Attribute("Active");
                    if (!String.IsNullOrEmpty(active))
                        m_SavedActiveWindows[dock.Id] = active;
                }
            }
            foreach (XElement windowElement in root.Elements("Window"))
            {
                String id = (String)windowElement.Attribute("Id");
                String dockId = (String)windowElement.Attribute("Dock");
                if (String.IsNullOrEmpty(id) || (GetToolDock(dockId) == null && GetDocumentDock(dockId) == null))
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
                IToolDock dock = GetToolDock(entry.Key);
                IDockable dockable = dock?.VisibleDockables?.FirstOrDefault(d => m_Contents.TryGetValue(d, out DockContent content) && content.PersistString == entry.Value);
                if (dockable != null)
                    m_Factory.SetActiveDockable(dockable);
            }
            // areas whose windows were all hidden, pinned or not created
            foreach (IDock dock in AllDocks(m_Main).ToList())
            {
                if (dock == m_Documents || !(dock is IToolDock || dock is IDocumentDock))
                    continue;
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
