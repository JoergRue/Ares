/*
 Copyright (c) 2015  [Joerg Ruedenauer]
 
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
using Avalonia.Controls;

namespace Ares.Editor.Controls
{
    enum TimeUnit
    {
        Milliseconds = 0,
        Seconds,
        Minutes
    }

    class TimeConversion
    {
        public static int GetTimeInUnit(int milliseconds, TimeUnit unit)
        {
            switch (unit)
            {
                case TimeUnit.Milliseconds:
                    return milliseconds;
                case TimeUnit.Seconds:
                    return milliseconds / 1000;
                case TimeUnit.Minutes:
                    return milliseconds / 60000;
                default:
                    return milliseconds;
            }
        }

        public static int GetTimeInMillis(int time, TimeUnit unit)
        {
            long factor;
            switch (unit)
            {
                case TimeUnit.Seconds:
                    factor = 1000;
                    break;
                case TimeUnit.Minutes:
                    factor = 60000;
                    break;
                default:
                    factor = 1;
                    break;
            }
            return (int)Math.Clamp(time * factor, int.MinValue, int.MaxValue);
        }

        public static int GetTimeInMillis(NumericUpDown upDown, ComboBox combo)
        {
            return GetTimeInMillis((int)(upDown.Value ?? 0), GetUnit(combo));
        }

        /// <summary>
        /// The time shown in the up-down, or the stored time if the up-down still shows it: 
        /// a time shown in s or min is rounded down, and saving the shown value would change it 
        /// (1500 ms shown as 1 s would become 1000 ms when another field is edited).
        /// </summary>
        public static int GetTimeInMillis(NumericUpDown upDown, ComboBox combo, int storedMillis)
        {
            if ((int)(upDown.Value ?? 0) == GetTimeInUnit(storedMillis, combo))
                return storedMillis;
            return GetTimeInMillis(upDown, combo);
        }

        public static int GetTimeInMillis(NumericUpDown upDown, ComboBox combo, TimeSpan storedTime)
        {
            return GetTimeInMillis(upDown, combo, (int)Math.Min(storedTime.TotalMilliseconds, int.MaxValue));
        }

        public static int GetTimeInUnit(int milliseconds, ComboBox combo)
        {
            return GetTimeInUnit(milliseconds, GetUnit(combo));
        }

        public static int GetTimeInUnit(TimeSpan time, ComboBox combo)
        {
            return GetTimeInUnit(time, GetUnit(combo));
        }

        public static TimeUnit GetUnit(ComboBox combo)
        {
            return combo.SelectedIndex >= 0 ? (TimeUnit)combo.SelectedIndex : TimeUnit.Milliseconds;
        }

        public static int GetTimeInUnit(TimeSpan time, TimeUnit unit)
        {
            switch (unit)
            {
                case TimeUnit.Milliseconds:
                    return (int)time.TotalMilliseconds;
                case TimeUnit.Seconds:
                    return (int)time.TotalSeconds;
                case TimeUnit.Minutes:
                    return (int)time.TotalMinutes;
                default:
                    return (int)time.TotalMilliseconds;
            }
        }
         
    }
}
