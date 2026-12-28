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
using System.Reflection;
using Avalonia.Controls;
using Ares.Data;
using Ares.Editor.ElementEditors;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Controls
{
    /// <summary>
    /// A time shown in seconds is rounded down; editing another field must not save the rounded value (V2).
    /// </summary>
    [TestClass]
    public class DelayableControlTests
    {
        private Window m_Window;
        private DelayableControl m_Control;
        private ISequentialElement m_Element;

        [TestInitialize]
        public void CreateControl()
        {
            UiTest.Run(() =>
            {
                Ares.Editor.Actions.Actions.Instance.Clear();
                IProject project = DataModule.ProjectManager.CreateProject("Test");
                ISequentialContainer container = DataModule.ElementFactory.CreateSequentialContainer("Sequence");
                m_Element = container.AddElement(DataModule.ElementFactory.CreateFileElement("a.wav", SoundFileType.SoundEffect));
                m_Element.FixedStartDelay = TimeSpan.Zero;
                m_Element.MaximumRandomStartDelay = TimeSpan.FromMilliseconds(1500);

                m_Control = new DelayableControl();
                m_Window = new Window { Content = m_Control };
                m_Window.Show();
                m_Control.SetElement(m_Element, project);
            });
        }

        [TestCleanup]
        public void CloseWindow()
        {
            UiTest.Run(() => m_Window.Close());
        }

        [TestMethod]
        public void EditOfTheFixedDelay_KeepsARandomDelayShownInSeconds()
        {
            UiTest.Run(() =>
            {
                Get<ComboBox>("randomUnitBox").SelectedIndex = 1; // seconds: shows 1

                Get<NumericUpDown>("fixedDelayUpDown").Value = 200;

                Assert.AreEqual(TimeSpan.FromMilliseconds(200), m_Element.FixedStartDelay);
                Assert.AreEqual(TimeSpan.FromMilliseconds(1500), m_Element.MaximumRandomStartDelay);
            });
        }

        [TestMethod]
        public void EditOfATimeShownInSeconds_StoresTheNewValue()
        {
            UiTest.Run(() =>
            {
                Get<ComboBox>("randomUnitBox").SelectedIndex = 1;

                Get<NumericUpDown>("maxDelayUpDown").Value = 3;

                Assert.AreEqual(TimeSpan.FromSeconds(3), m_Element.MaximumRandomStartDelay);
            });
        }

        private T Get<T>(string name)
        {
            return (T)typeof(DelayableControl).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(m_Control);
        }
    }
}
