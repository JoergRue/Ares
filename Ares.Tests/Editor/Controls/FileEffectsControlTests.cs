/*
 Copyright (c) 2026  [Norbert Langermann]
 Ares is (c) Joerg Ruedenauer, tests added by Norbert Langermann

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
using System.Reflection;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Ares.Data;
using Ares.Editor.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Controls
{
    /// <summary>
    /// Drives the effects control of a file element editor hosted in a window.
    /// </summary>
    [TestClass]
    public class FileEffectsControlTests
    {
        private Window m_Window;
        private FileEffectsControl m_Control;
        private IProject m_Project;
        private ISequentialContainer m_List;
        private IFileElement m_FileA;
        private IFileElement m_FileB;

        [TestInitialize]
        public void CreateListWithTwoFiles()
        {
            UiTest.Run(() =>
            {
                Ares.Editor.Actions.Actions.Instance.Clear();
                m_Project = DataModule.ProjectManager.CreateProject("Test");
                m_List = DataModule.ElementFactory.CreateSequentialContainer("L");
                m_FileA = DataModule.ElementFactory.CreateFileElement("A.mp3", SoundFileType.Music);
                m_FileB = DataModule.ElementFactory.CreateFileElement("B.mp3", SoundFileType.Music);
                m_List.AddElement(m_FileA);
                m_List.AddElement(m_FileB);
            });
        }

        [TestCleanup]
        public void CloseWindow()
        {
            UiTest.Run(() =>
            {
                m_Window?.Close();
            });
        }

        [TestMethod]
        public void ApplyTempoToAll_TempoOnPitchOff_EnablesTempoForEveryFile()
        {
            UiTest.Run(() =>
            {
                m_FileA.Effects.Tempo.Active = true;
                m_FileA.Effects.Pitch.Active = false;
                ShowEffectsOfFileA();

                ClickApplyTempoToAll();

                Assert.IsTrue(m_FileB.Effects.Tempo.Active, "B's tempo must follow the tempo checkbox");
                Assert.IsTrue(m_FileA.Effects.Tempo.Active, "A's tempo must follow the tempo checkbox");
            });
        }

        [TestMethod]
        public void ApplyTempoToAll_TempoOffPitchOn_DisablesTempoForEveryFile()
        {
            UiTest.Run(() =>
            {
                m_FileA.Effects.Tempo.Active = false;
                m_FileA.Effects.Pitch.Active = true;
                m_FileB.Effects.Tempo.Active = true;
                ShowEffectsOfFileA();

                ClickApplyTempoToAll();

                Assert.IsFalse(m_FileB.Effects.Tempo.Active, "B's tempo must follow the tempo checkbox");
            });
        }

        private void ShowEffectsOfFileA()
        {
            m_Control = new FileEffectsControl();
            m_Window = new Window { Content = m_Control };
            m_Window.Show();
            m_Control.SetContainer(m_List, m_Project);
            m_Control.SetEffects(m_FileA);
        }

        private void ClickApplyTempoToAll()
        {
            Button button = (Button)typeof(FileEffectsControl)
                .GetField("allTempoButton", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .GetValue(m_Control);
            Assert.IsTrue(button.IsEffectivelyEnabled, "the button is disabled");
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
    }
}
