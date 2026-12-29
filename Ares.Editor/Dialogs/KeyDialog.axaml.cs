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
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Input;
using Avalonia.Interactivity;
using Ares.CommonGUI;

namespace Ares.Editor.Dialogs
{
    public partial class KeyDialog : DialogWindow
    {
        public KeyDialog()
        {
            InitializeComponent();
            AddHandler(KeyDownEvent, KeyDialog_KeyDown, RoutingStrategies.Tunnel);
            Opened += (s, e) => Focus();
        }

        private void KeyDialog_KeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;
            if (e.Key == Key.Escape)
            {
                Close(DialogResult.Cancel);
                return;
            }
            int code = KeyCodes.FromKeyEvent(e);
            if (code == 0)
            {
                // modifier alone or a key without a code: wait for the next one
                return;
            }
            keyCode = code;
            Close(DialogResult.OK);
        }

        /// <summary>
        /// Lets the user press a key. Returns OK and the key code (Windows virtual key code,
        /// as stored in projects; Delete means "remove the key") or Cancel.
        /// </summary>
        public static async Task<(DialogResult Result, int KeyCode)> Show(Visual parent)
        {
            KeyDialog dialog = new KeyDialog();
            DialogResult result = await dialog.ShowModal(parent);
            return (result, dialog.keyCode);
        }

        private int keyCode;
    }
}
