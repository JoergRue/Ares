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
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using Ares.Data;
using Ares.Editor.Actions;
using Ares.Editor.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Controls
{
    /// <summary>
    /// Drives the volume / fading control of a file element editor hosted in a form.
    /// </summary>
    [TestClass]
    public class FileVolumeControlTests
    {
        private Form m_Form;
        private FileVolumeControl m_Control;
        private IProject m_Project;
        private IFileElement m_FileA;
        private IFileElement m_FileB;

        [TestInitialize]
        public void CreateControlForFileA()
        {
            Ares.Editor.Actions.Actions.Instance.Clear();
            m_Project = DataModule.ProjectManager.CreateProject("Test");
            m_FileA = DataModule.ElementFactory.CreateFileElement("A.mp3", SoundFileType.Music);
            m_FileB = DataModule.ElementFactory.CreateFileElement("B.mp3", SoundFileType.Music);

            m_Form = new Form();
            m_Control = new FileVolumeControl();
            m_Form.Controls.Add(m_Control);
            m_Form.CreateControl();
            m_Control.SetContainer(null, m_Project);
            m_Control.SetEffects(m_FileA);
        }

        [TestCleanup]
        public void DisposeForm()
        {
            m_Control.SetEffects(null);
            m_Form.Dispose();
        }

        [TestMethod]
        public void FadeInEdit_AfterVolumeDialogForSeveralFiles_DoesNotChangeTheOtherFiles()
        {
            // Effects > Volume on rows A and B: one action for both files
            Ares.Editor.Actions.Actions.Instance.AddNew(new ElementVolumeEffectsChangeAction(
                new List<IEffectsElement> { m_FileA, m_FileB }, false, 70, 0, 100, 0, 0, false), m_Project);

            SetFadeIn(5);

            Assert.AreEqual(0, m_FileB.Effects.FadeInTime, "B's fade-in must not change");
            Assert.AreEqual(70, m_FileB.Effects.Volume, "B keeps the dialog's volume");
            Assert.AreNotEqual(0, m_FileA.Effects.FadeInTime, "A's fade-in is changed");
        }

        [TestMethod]
        public void FadeInEdit_AfterVolumeDialogForSeveralFiles_IsItsOwnUndoStep()
        {
            Ares.Editor.Actions.Actions.Instance.AddNew(new ElementVolumeEffectsChangeAction(
                new List<IEffectsElement> { m_FileA, m_FileB }, false, 70, 0, 100, 0, 0, false), m_Project);

            SetFadeIn(5);
            Ares.Editor.Actions.Actions.Instance.Undo(m_Project);

            Assert.AreEqual(0, m_FileA.Effects.FadeInTime, "Undo reverts the fade-in edit");
            Assert.AreEqual(70, m_FileA.Effects.Volume, "the dialog's change stays");
            Assert.AreEqual(70, m_FileB.Effects.Volume, "the dialog's change stays");
        }

        [TestMethod]
        public void RepeatedFadeInEdits_OnTheSameFile_AreOneUndoStep()
        {
            SetFadeIn(5);
            SetFadeIn(6);

            Ares.Editor.Actions.Actions.Instance.Undo(m_Project);

            Assert.AreEqual(0, m_FileA.Effects.FadeInTime);
            Assert.IsFalse(Ares.Editor.Actions.Actions.Instance.CanUndo);
        }

        private void SetFadeIn(int value)
        {
            NumericUpDown fadeIn = (NumericUpDown)typeof(FileVolumeControl)
                .GetField("fadeInUpDown", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(m_Control);
            fadeIn.Value = value;
        }
    }
}
