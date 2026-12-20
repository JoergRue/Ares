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
using System;
using System.Reflection;
using System.Windows.Forms;
using Ares.Data;
using Ares.Editor.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Controls
{
    /// <summary>
    /// Drives the effects control of a file element editor hosted in a form.
    /// </summary>
    [TestClass]
    public class FileEffectsControlTests
    {
        private Form m_Form;
        private FileEffectsControl m_Control;
        private IProject m_Project;
        private ISequentialContainer m_List;
        private IFileElement m_FileA;
        private IFileElement m_FileB;

        [TestInitialize]
        public void CreateListWithTwoFiles()
        {
            Ares.Editor.Actions.Actions.Instance.Clear();
            m_Project = DataModule.ProjectManager.CreateProject("Test");
            m_List = DataModule.ElementFactory.CreateSequentialContainer("L");
            m_FileA = DataModule.ElementFactory.CreateFileElement("A.mp3", SoundFileType.Music);
            m_FileB = DataModule.ElementFactory.CreateFileElement("B.mp3", SoundFileType.Music);
            m_List.AddElement(m_FileA);
            m_List.AddElement(m_FileB);
        }

        [TestCleanup]
        public void DisposeForm()
        {
            if (m_Form != null)
            {
                m_Form.Dispose();
            }
        }

        [TestMethod]
        public void ApplyTempoToAll_TempoOnPitchOff_EnablesTempoForEveryFile()
        {
            m_FileA.Effects.Tempo.Active = true;
            m_FileA.Effects.Pitch.Active = false;
            ShowEffectsOfFileA();

            ClickApplyTempoToAll();

            Assert.IsTrue(m_FileB.Effects.Tempo.Active, "B's tempo must follow the tempo checkbox");
            Assert.IsTrue(m_FileA.Effects.Tempo.Active, "A's tempo must follow the tempo checkbox");
        }

        [TestMethod]
        public void ApplyTempoToAll_TempoOffPitchOn_DisablesTempoForEveryFile()
        {
            m_FileA.Effects.Tempo.Active = false;
            m_FileA.Effects.Pitch.Active = true;
            m_FileB.Effects.Tempo.Active = true;
            ShowEffectsOfFileA();

            ClickApplyTempoToAll();

            Assert.IsFalse(m_FileB.Effects.Tempo.Active, "B's tempo must follow the tempo checkbox");
        }

        private void ShowEffectsOfFileA()
        {
            m_Form = new Form();
            m_Control = new FileEffectsControl();
            m_Form.Controls.Add(m_Control);
            m_Form.CreateControl();
            m_Control.SetContainer(m_List, m_Project);
            m_Control.SetEffects(m_FileA);
        }

        private void ClickApplyTempoToAll()
        {
            typeof(FileEffectsControl)
                .GetMethod("allTempoButton_Click", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(m_Control, new object[] { null, EventArgs.Empty });
        }
    }
}
