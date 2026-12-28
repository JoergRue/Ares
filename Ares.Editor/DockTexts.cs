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
using System.Globalization;
using Avalonia.Controls;

namespace Ares.Editor
{
    /// <summary>
    /// Texts of the docking windows' menus (Dock.Avalonia's resource keys).
    /// </summary>
    /// <remarks>
    /// The Semi Dock theme brings only Chinese, English and Russian texts and falls back to
    /// Chinese for any other language. App.axaml sets it to English; for German, these
    /// texts override its English ones (application resources come before the styles').
    /// </remarks>
    static class DockTexts
    {
        private static readonly Dictionary<String, String> s_German = new Dictionary<String, String>()
        {
            { "DragPreviewControlDockString", "Andocken" },
            { "DragPreviewControlFloatString", "Schweben" },
            { "DragPreviewControlNoneString", "Keine" },
            { "DocumentTabStripItemFloatString", "_Schweben" },
            { "DocumentTabStripItemFloatAllString", "Alle schweben" },
            { "DocumentTabStripItemCloseString", "_Schließen" },
            { "DocumentTabStripItemCloseOtherTabsString", "Andere Tabs schließen" },
            { "DocumentTabStripItemCloseAllTabsString", "Alle Tabs schließen" },
            { "DocumentTabStripItemCloseTabsLeftString", "Tabs _links schließen" },
            { "DocumentTabStripItemCloseTabsRightString", "Tabs _rechts schließen" },
            { "DocumentTabStripItemCloseTabsAboveString", "Alle Tabs _oberhalb schließen" },
            { "DocumentTabStripItemCloseTabsBelowString", "Alle Tabs _unterhalb schließen" },
            { "DocumentTabStripItemNewHorizontalDockString", "Neuer horizontaler Dokumentbereich" },
            { "DocumentTabStripItemNewVerticalDockString", "Neuer vertikaler Dokumentbereich" },
            { "DocumentTabStripItemTabLayoutString", "Tab-Anordnung" },
            { "DocumentTabStripItemTabLayoutLeftString", "Tabs _links" },
            { "DocumentTabStripItemTabLayoutTopString", "Tabs _oben" },
            { "DocumentTabStripItemTabLayoutRightString", "Tabs _rechts" },
            { "DocumentTabStripItemLayoutModeString", "Layout" },
            { "DocumentTabStripItemLayoutModeTabbedString", "Tabs" },
            { "DocumentTabStripItemLayoutModeMdiString", "MDI" },
            { "ToolPinItemControlFloatString", "_Schweben" },
            { "ToolPinItemControlShowString", "_Anzeigen" },
            { "ToolPinItemControlDockAsDocumentString", "Als Dokument andocken" },
            { "ToolPinItemControlCloseString", "_Schließen" },
            { "ToolChromeControlFloatString", "_Schweben" },
            { "ToolChromeControlDockString", "_Andocken" },
            { "ToolChromeControlAutoHideString", "Automatisch _ausblenden" },
            { "ToolChromeControlDockAsDocumentString", "Als Dokument andocken" },
            { "ToolChromeControlCloseString", "_Schließen" },
            { "ToolTabStripItemFloatString", "_Schweben" },
            { "ToolTabStripItemFloatAllString", "Alle schweben" },
            { "ToolTabStripItemDockString", "_Andocken" },
            { "ToolTabStripItemAutoHideString", "Automatisch _ausblenden" },
            { "ToolTabStripItemDockAsDocumentString", "Als Dokument andocken" },
            { "ToolTabStripItemCloseString", "_Schließen" },
            { "MdiDocumentControlCascadeString", "Überlappend" },
            { "MdiDocumentControlTileHorizontalString", "Untereinander" },
            { "MdiDocumentControlTileVerticalString", "Nebeneinander" },
            { "MdiDocumentControlRestoreString", "Wiederherstellen" },
        };

        /// <summary>
        /// Adds the texts for the current UI language to the resources (nothing for English).
        /// </summary>
        public static void AddTo(IResourceDictionary resources)
        {
            if (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "de")
                return;
            ResourceDictionary texts = new ResourceDictionary();
            foreach (KeyValuePair<String, String> text in s_German)
            {
                texts[text.Key] = text.Value;
            }
            resources.MergedDictionaries.Add(texts);
        }
    }
}
