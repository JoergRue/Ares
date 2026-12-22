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

namespace Ares.Data
{
    /// <summary>
    /// Display names of the key codes that projects store (Windows virtual-key codes),
    /// as the former WinForms KeysConverter gave them.
    /// </summary>
    public static class KeyNames
    {
        public static String GetName(int keyCode)
        {
            if (keyCode >= 65 && keyCode <= 90)
                return ((char)keyCode).ToString();
            if (keyCode >= 48 && keyCode <= 57)
                return ((char)keyCode).ToString();
            if (keyCode >= 96 && keyCode <= 105)
                return "NumPad" + (keyCode - 96);
            if (keyCode >= 112 && keyCode <= 135)
                return "F" + (keyCode - 111);
            switch (keyCode)
            {
                case 0: return String.Empty;
                case 8: return "Backspace";
                case 9: return "Tab";
                case 12: return "Clear";
                case 13: return "Enter";
                case 19: return "Pause";
                case 20: return "CapsLock";
                case 27: return "Esc";
                case 32: return "Space";
                case 33: return "PgUp";
                case 34: return "PgDn";
                case 35: return "End";
                case 36: return "Home";
                case 37: return "Left";
                case 38: return "Up";
                case 39: return "Right";
                case 40: return "Down";
                case 44: return "PrintScreen";
                case 45: return "Ins";
                case 46: return "Del";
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
