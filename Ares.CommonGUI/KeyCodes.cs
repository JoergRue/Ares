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
using Avalonia.Input;

namespace Ares.CommonGUI
{
    /// <summary>
    /// Projects store keys as Windows virtual-key codes (the values of the former
    /// WinForms Keys enum, see also Ares.Data.Keys). This class converts Avalonia keys
    /// to these codes and gives display names for them.
    /// </summary>
    public static class KeyCodes
    {
        public const int Back = 8;
        public const int Tab = 9;
        public const int Return = 13;
        public const int Escape = 27;
        public const int Space = 32;
        public const int PageUp = 33;
        public const int PageDown = 34;
        public const int End = 35;
        public const int Home = 36;
        public const int Left = 37;
        public const int Up = 38;
        public const int Right = 39;
        public const int Down = 40;
        public const int Insert = 45;
        public const int Delete = 46;
        public const int D0 = 48;
        public const int A = 65;
        public const int NumPad0 = 96;
        public const int F1 = 112;

        /// <summary>
        /// The virtual-key code of a key event, or 0 if the key has none. Uses the
        /// physical key if the layout-dependent key is unknown (e.g. umlauts on Linux).
        /// </summary>
        public static int FromKeyEvent(KeyEventArgs e)
        {
            int code = FromKey(e.Key);
            if (code == 0)
                code = FromPhysicalKey(e.PhysicalKey);
            return code;
        }

        /// <summary>The virtual-key code of an Avalonia key, or 0 if it has none.</summary>
        public static int FromKey(Key key)
        {
            if (key >= Key.A && key <= Key.Z)
                return A + (key - Key.A);
            if (key >= Key.D0 && key <= Key.D9)
                return D0 + (key - Key.D0);
            if (key >= Key.NumPad0 && key <= Key.NumPad9)
                return NumPad0 + (key - Key.NumPad0);
            if (key >= Key.F1 && key <= Key.F24)
                return F1 + (key - Key.F1);
            switch (key)
            {
                case Key.Back: return Back;
                case Key.Tab: return Tab;
                case Key.Clear: return 12;
                case Key.Return: return Return;
                case Key.Pause: return 19;
                case Key.CapsLock: return 20;
                case Key.Escape: return Escape;
                case Key.Space: return Space;
                case Key.PageUp: return PageUp;
                case Key.PageDown: return PageDown;
                case Key.End: return End;
                case Key.Home: return Home;
                case Key.Left: return Left;
                case Key.Up: return Up;
                case Key.Right: return Right;
                case Key.Down: return Down;
                case Key.PrintScreen: return 44;
                case Key.Insert: return Insert;
                case Key.Delete: return Delete;
                case Key.Apps: return 93;
                case Key.Multiply: return 106;
                case Key.Add: return 107;
                case Key.Separator: return 108;
                case Key.Subtract: return 109;
                case Key.Decimal: return 110;
                case Key.Divide: return 111;
                case Key.NumLock: return 144;
                case Key.Scroll: return 145;
                case Key.OemSemicolon: return 186;
                case Key.OemPlus: return 187;
                case Key.OemComma: return 188;
                case Key.OemMinus: return 189;
                case Key.OemPeriod: return 190;
                case Key.OemQuestion: return 191;
                case Key.OemTilde: return 192;
                case Key.OemOpenBrackets: return 219;
                case Key.OemPipe: return 220;
                case Key.OemCloseBrackets: return 221;
                case Key.OemQuotes: return 222;
                case Key.Oem8: return 223;
                case Key.OemBackslash: return 226;
                default: return 0;
            }
        }

        /// <summary>The virtual-key code at the US-layout position of a physical key.</summary>
        public static int FromPhysicalKey(PhysicalKey key)
        {
            if (key >= PhysicalKey.A && key <= PhysicalKey.Z)
                return A + (key - PhysicalKey.A);
            if (key >= PhysicalKey.Digit0 && key <= PhysicalKey.Digit9)
                return D0 + (key - PhysicalKey.Digit0);
            if (key >= PhysicalKey.NumPad0 && key <= PhysicalKey.NumPad9)
                return NumPad0 + (key - PhysicalKey.NumPad0);
            if (key >= PhysicalKey.F1 && key <= PhysicalKey.F24)
                return F1 + (key - PhysicalKey.F1);
            switch (key)
            {
                case PhysicalKey.Backspace: return Back;
                case PhysicalKey.Tab: return Tab;
                case PhysicalKey.Enter: return Return;
                case PhysicalKey.NumPadEnter: return Return;
                case PhysicalKey.Escape: return Escape;
                case PhysicalKey.Space: return Space;
                case PhysicalKey.PageUp: return PageUp;
                case PhysicalKey.PageDown: return PageDown;
                case PhysicalKey.End: return End;
                case PhysicalKey.Home: return Home;
                case PhysicalKey.ArrowLeft: return Left;
                case PhysicalKey.ArrowUp: return Up;
                case PhysicalKey.ArrowRight: return Right;
                case PhysicalKey.ArrowDown: return Down;
                case PhysicalKey.Insert: return Insert;
                case PhysicalKey.Delete: return Delete;
                case PhysicalKey.NumPadMultiply: return 106;
                case PhysicalKey.NumPadAdd: return 107;
                case PhysicalKey.NumPadSubtract: return 109;
                case PhysicalKey.NumPadDecimal: return 110;
                case PhysicalKey.NumPadDivide: return 111;
                case PhysicalKey.Semicolon: return 186;
                case PhysicalKey.Equal: return 187;
                case PhysicalKey.Comma: return 188;
                case PhysicalKey.Minus: return 189;
                case PhysicalKey.Period: return 190;
                case PhysicalKey.Slash: return 191;
                case PhysicalKey.Backquote: return 192;
                case PhysicalKey.BracketLeft: return 219;
                case PhysicalKey.Backslash: return 220;
                case PhysicalKey.BracketRight: return 221;
                case PhysicalKey.Quote: return 222;
                case PhysicalKey.IntlBackslash: return 226;
                default: return 0;
            }
        }

        /// <summary>
        /// Display name of a virtual-key code, as the former WinForms KeysConverter gave it.
        /// </summary>
        public static String GetName(int keyCode)
        {
            if (keyCode >= A && keyCode <= A + 25)
                return ((char)keyCode).ToString();
            if (keyCode >= D0 && keyCode <= D0 + 9)
                return ((char)keyCode).ToString();
            if (keyCode >= NumPad0 && keyCode <= NumPad0 + 9)
                return "NumPad" + (keyCode - NumPad0);
            if (keyCode >= F1 && keyCode <= F1 + 23)
                return "F" + (keyCode - F1 + 1);
            switch (keyCode)
            {
                case 0: return String.Empty;
                case Back: return "Backspace";
                case Tab: return "Tab";
                case 12: return "Clear";
                case Return: return "Enter";
                case 19: return "Pause";
                case 20: return "CapsLock";
                case Escape: return "Esc";
                case Space: return "Space";
                case PageUp: return "PgUp";
                case PageDown: return "PgDn";
                case End: return "End";
                case Home: return "Home";
                case Left: return "Left";
                case Up: return "Up";
                case Right: return "Right";
                case Down: return "Down";
                case 44: return "PrintScreen";
                case Insert: return "Ins";
                case Delete: return "Del";
                case 93: return "Apps";
                case 106: return "Multiply";
                case 107: return "Add";
                case 108: return "Separator";
                case 109: return "Subtract";
                case 110: return "Decimal";
                case 111: return "Divide";
                case 144: return "NumLock";
                case 145: return "Scroll";
                case 186: return "OemSemicolon";
                case 187: return "Oemplus";
                case 188: return "Oemcomma";
                case 189: return "OemMinus";
                case 190: return "OemPeriod";
                case 191: return "OemQuestion";
                case 192: return "Oemtilde";
                case 219: return "OemOpenBrackets";
                case 220: return "OemPipe";
                case 221: return "OemCloseBrackets";
                case 222: return "OemQuotes";
                case 223: return "Oem8";
                case 226: return "OemBackslash";
                default: return keyCode.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
        }
    }
}
