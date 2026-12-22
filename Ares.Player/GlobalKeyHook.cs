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
using System.Threading.Tasks;
using SharpHook;
using SharpHook.Data;

namespace Ares.Player
{
    /// <summary>
    /// System-wide key capture through SharpHook (libuiohook), so the player reacts to
    /// keys while another window has the focus. Reports keys as the virtual-key codes
    /// that projects store. On Wayland this needs access to the input devices
    /// (libinput); if the hook cannot start, Start returns false and the player only
    /// reacts to keys in its own window.
    /// </summary>
    sealed class GlobalKeyHook : IDisposable
    {
        private SimpleGlobalHook m_Hook;
        private readonly Action<int> m_KeyHandler;

        public GlobalKeyHook(Action<int> keyHandler)
        {
            m_KeyHandler = keyHandler;
        }

        public bool IsRunning
        {
            get { return m_Hook != null && m_Hook.IsRunning; }
        }

        /// <summary>Starts the hook. Returns false (and logs why) if that is not possible.</summary>
        public bool Start()
        {
            if (IsRunning)
                return true;
            Stop();
            try
            {
                m_Hook = new SimpleGlobalHook();
                m_Hook.KeyPressed += Hook_KeyPressed;
                Task run = m_Hook.RunAsync(GlobalHookType.Keyboard, true);
                // Starting fails quickly (missing X server, no permission for libinput, ...).
                if (run.Wait(300))
                {
                    if (run.IsFaulted)
                        throw run.Exception.GetBaseException();
                    Stop();
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                Ares.Players.Messages.AddMessage(Ares.Players.MessageType.Warning, String.Format(StringResources.GlobalKeyHookError, ex.GetBaseException().Message));
                Stop();
                return false;
            }
        }

        public void Stop()
        {
            if (m_Hook != null)
            {
                m_Hook.KeyPressed -= Hook_KeyPressed;
                try
                {
                    m_Hook.Dispose();
                }
                catch (HookException)
                {
                }
                m_Hook = null;
            }
        }

        public void Dispose()
        {
            Stop();
        }

        private void Hook_KeyPressed(object sender, KeyboardHookEventArgs e)
        {
            // Keys with modifiers are no Ares keys (as before: the key data included the modifiers).
            if ((e.RawEvent.Mask & (EventMask.Shift | EventMask.Ctrl | EventMask.Alt | EventMask.Meta)) != 0)
                return;
            int keyCode = OperatingSystem.IsWindows() ? e.Data.RawCode : ToVirtualKey(e.Data.KeyCode);
            if (keyCode != 0)
            {
                m_KeyHandler(keyCode);
            }
        }

        /// <summary>
        /// The virtual-key code at the position of a SharpHook key (US layout).
        /// </summary>
        public static int ToVirtualKey(KeyCode key)
        {
            if (key >= KeyCode.VcA && key <= KeyCode.VcZ)
                return 'A' + (key - KeyCode.VcA);
            if (key >= KeyCode.Vc1 && key <= KeyCode.Vc9)
                return '1' + (key - KeyCode.Vc1);
            if (key >= KeyCode.VcNumPad1 && key <= KeyCode.VcNumPad9)
                return 97 + (key - KeyCode.VcNumPad1);
            if (key >= KeyCode.VcF1 && key <= KeyCode.VcF24)
                return 112 + (key - KeyCode.VcF1);
            switch (key)
            {
                case KeyCode.Vc0: return '0';
                case KeyCode.VcNumPad0: return 96;
                case KeyCode.VcBackspace: return 8;
                case KeyCode.VcTab: return 9;
                case KeyCode.VcNumPadClear: return 12;
                case KeyCode.VcEnter: return 13;
                case KeyCode.VcNumPadEnter: return 13;
                case KeyCode.VcPause: return 19;
                case KeyCode.VcCapsLock: return 20;
                case KeyCode.VcEscape: return 27;
                case KeyCode.VcSpace: return 32;
                case KeyCode.VcPageUp: return 33;
                case KeyCode.VcPageDown: return 34;
                case KeyCode.VcEnd: return 35;
                case KeyCode.VcHome: return 36;
                case KeyCode.VcLeft: return 37;
                case KeyCode.VcUp: return 38;
                case KeyCode.VcRight: return 39;
                case KeyCode.VcDown: return 40;
                case KeyCode.VcPrintScreen: return 44;
                case KeyCode.VcInsert: return 45;
                case KeyCode.VcDelete: return 46;
                case KeyCode.VcContextMenu: return 93;
                case KeyCode.VcNumPadMultiply: return 106;
                case KeyCode.VcNumPadAdd: return 107;
                case KeyCode.VcNumPadSeparator: return 108;
                case KeyCode.VcNumPadSubtract: return 109;
                case KeyCode.VcNumPadDecimal: return 110;
                case KeyCode.VcNumPadDivide: return 111;
                case KeyCode.VcNumLock: return 144;
                case KeyCode.VcScrollLock: return 145;
                case KeyCode.VcSemicolon: return 186;
                case KeyCode.VcEquals: return 187;
                case KeyCode.VcComma: return 188;
                case KeyCode.VcMinus: return 189;
                case KeyCode.VcPeriod: return 190;
                case KeyCode.VcSlash: return 191;
                case KeyCode.VcBackQuote: return 192;
                case KeyCode.VcOpenBracket: return 219;
                case KeyCode.VcBackslash: return 220;
                case KeyCode.VcCloseBracket: return 221;
                case KeyCode.VcQuote: return 222;
                default: return 0;
            }
        }
    }
}
