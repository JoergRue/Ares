/*
 Copyright (c) 2026  [Norbert Langermann]
 Ares is (c) Joerg Ruedenauer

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
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Ares.Data;
using Ares.Playing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Playing
{
    /// <summary>
    /// Repeats without an intermediate delay. Content that takes no time (empty containers,
    /// links the player skips) used to be repeated on the same stack until it overflowed and
    /// ended the program. The player is a process-wide singleton: every test stops everything.
    /// </summary>
    [TestClass]
    public class RepeatTests
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

        private FinishRecorder m_Callbacks;

        [TestInitialize]
        public void SetUp()
        {
            m_Callbacks = new FinishRecorder();
            PlayingModule.SetCallbacks(m_Callbacks);
        }

        [TestCleanup]
        public void TearDown()
        {
            PlayingModule.ElementPlayer.StopAll();
            PlayingModule.SetCallbacks(null);
        }

        [TestMethod]
        public void EndlessRepeatOfAnEmptyContainer_Finishes()
        {
            IElementContainer<IParallelElement> scene = DataModule.ElementFactory.CreateParallelContainer("Scene");
            scene.AddElement(DataModule.ElementFactory.CreateSequentialContainer("Empty")).RepeatCount = -1;

            PlayingModule.ElementPlayer.PlayElement(scene);

            Assert.IsTrue(m_Callbacks.WaitUntilFinished(scene.Id, Timeout), "element did not finish");
        }

        [TestMethod]
        public void EndlessRepeatOfALinkToADeletedElement_Finishes()
        {
            ISequentialContainer deleted = DataModule.ElementFactory.CreateSequentialContainer("Deleted");
            IReferenceElement link = DataModule.ElementFactory.CreateReferenceElement(deleted.Id);
            DataModule.ElementRepository.DeleteElement(deleted.Id);
            IElementContainer<IParallelElement> scene = DataModule.ElementFactory.CreateParallelContainer("Scene");
            scene.AddElement(link).RepeatCount = -1;

            PlayingModule.ElementPlayer.PlayElement(scene);

            Assert.IsTrue(m_Callbacks.WaitUntilFinished(scene.Id, Timeout), "element did not finish");
        }

        [TestMethod]
        public void EndlessRepeatOfALinkInACycle_Finishes()
        {
            IElementContainer<IParallelElement> scene = DataModule.ElementFactory.CreateParallelContainer("Scene");
            scene.AddElement(DataModule.ElementFactory.CreateReferenceElement(scene.Id)).RepeatCount = -1;

            PlayingModule.ElementPlayer.PlayElement(scene);

            Assert.IsTrue(m_Callbacks.WaitUntilFinished(scene.Id, Timeout), "element did not finish");
        }

        [TestMethod]
        public void EndlessRepeatOfAMacroWithoutWaits_Finishes()
        {
            // the macro ends at once while playing (like missing files or a failing web radio):
            // the project data doesn't show that
            IModeElement notRunning = DataModule.ElementFactory.CreateModeElement("Not running", DataModule.ElementFactory.CreateSequentialContainer("Empty"));
            IMacro macro = DataModule.MacroFactory.CreateMacro("Macro");
            macro.AddElement(DataModule.MacroFactory.CreateStopCommand(notRunning, MacroConditionType.None, null));
            IElementContainer<IParallelElement> scene = DataModule.ElementFactory.CreateParallelContainer("Scene");
            scene.AddElement(macro).RepeatCount = -1;

            PlayingModule.ElementPlayer.PlayElement(scene);

            Assert.IsTrue(m_Callbacks.WaitUntilFinished(scene.Id, Timeout), "element did not finish");
        }

        [TestMethod]
        public void EndlessRepeatOfAMacroWithAWait_KeepsRunning()
        {
            // a macro's waits block the thread it runs on, so each pass nests one more level
            // although it takes time: such a loop must go on
            IMacro macro = DataModule.MacroFactory.CreateMacro("Loop");
            macro.AddElement(DataModule.MacroFactory.CreateWaitTime(10, MacroConditionType.None, null));
            IElementContainer<IParallelElement> scene = DataModule.ElementFactory.CreateParallelContainer("Scene");
            scene.AddElement(macro).RepeatCount = -1;

            PlayingModule.ElementPlayer.PlayElement(scene);

            // at least 100 passes of 10 ms (more with the timer resolution)
            Assert.IsFalse(m_Callbacks.WaitUntilFinished(scene.Id, TimeSpan.FromSeconds(2)), "the loop ended");
        }

        [TestMethod]
        public void RepeatOfContentWithADelay_IsStillRepeated()
        {
            ISequentialContainer content = DataModule.ElementFactory.CreateSequentialContainer("Content");
            content.AddElement(DataModule.ElementFactory.CreateSequentialContainer("Empty")).FixedStartDelay = TimeSpan.FromMilliseconds(100);
            IElementContainer<IParallelElement> scene = DataModule.ElementFactory.CreateParallelContainer("Scene");
            scene.AddElement(content).RepeatCount = 3;
            var watch = Stopwatch.StartNew();

            PlayingModule.ElementPlayer.PlayElement(scene);

            Assert.IsTrue(m_Callbacks.WaitUntilFinished(scene.Id, Timeout), "element did not finish");
            Assert.IsTrue(watch.Elapsed >= TimeSpan.FromMilliseconds(280), "repeated less often: " + watch.Elapsed);
        }

        private class FinishRecorder : IElementPlayingCallbacks
        {
            private readonly object m_Lock = new object();
            private readonly HashSet<int> m_Finished = new HashSet<int>();

            public void ElementFinished(int elementId)
            {
                lock (m_Lock)
                {
                    m_Finished.Add(elementId);
                    Monitor.PulseAll(m_Lock);
                }
            }

            public bool WaitUntilFinished(int elementId, TimeSpan timeout)
            {
                var watch = Stopwatch.StartNew();
                lock (m_Lock)
                {
                    while (!m_Finished.Contains(elementId))
                    {
                        TimeSpan left = timeout - watch.Elapsed;
                        if (left <= TimeSpan.Zero)
                            return false;
                        Monitor.Wait(m_Lock, left);
                    }
                    return true;
                }
            }

            public void ErrorOccurred(int elementId, String errorMessage) { }
            public void AddMessage(MessageType messageType, String message) { }
        }
    }
}
