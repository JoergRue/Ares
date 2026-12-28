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
using System.Threading;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests
{
    /// <summary>
    /// The application of the control tests: Semi theme and DataGrid styles, as in the Editor.
    /// </summary>
    public class TestApp : Application
    {
        public override void Initialize()
        {
            RequestedThemeVariant = ThemeVariant.Light;
            Styles.Add(new Semi.Avalonia.SemiTheme());
            Styles.Add(new Semi.Avalonia.DataGrid.DataGridSemiTheme());
        }

        public static AppBuilder BuildAvaloniaApp()
        {
            return AppBuilder.Configure<TestApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
        }
    }

    /// <summary>
    /// Runs test code on the UI thread of one headless Avalonia application for all tests.
    /// </summary>
    public static class UiTest
    {
        private static HeadlessUnitTestSession s_Session;
        private static readonly object s_Lock = new object();

        private static HeadlessUnitTestSession Session
        {
            get
            {
                lock (s_Lock)
                {
                    if (s_Session == null)
                        s_Session = HeadlessUnitTestSession.StartNew(typeof(TestApp), AvaloniaTestIsolationLevel.PerAssembly);
                    return s_Session;
                }
            }
        }

        /// <summary>Runs the action on the UI thread and waits for it; exceptions (also failed asserts) are passed on.</summary>
        public static void Run(Action action)
        {
            Session.Dispatch(action, CancellationToken.None).GetAwaiter().GetResult();
        }
    }
}
