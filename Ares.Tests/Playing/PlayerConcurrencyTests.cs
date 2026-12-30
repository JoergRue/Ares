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
    /// The player's list of running elements changes on other threads whenever an
    /// element ends. Stopping everything or changing the volume must not trip over it.
    /// Empty containers end at once and need no sound device.
    /// </summary>
    [TestClass]
    public class PlayerConcurrencyTests
    {
        private static readonly TimeSpan RaceDuration = TimeSpan.FromSeconds(1);
        private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(3);

        [TestCleanup]
        public void TearDown()
        {
            // the player is a process-wide singleton
            Assert.IsTrue(StopAllReturnsWithin(StopTimeout), "StopAll did not return");
        }

        /// <summary>
        /// Runs StopAll on a background thread, so a StopAll that waits forever fails the
        /// test instead of blocking the test run.
        /// </summary>
        private static bool StopAllReturnsWithin(TimeSpan timeout)
        {
            Exception error = null;
            var thread = new Thread(() =>
            {
                try
                {
                    PlayingModule.ElementPlayer.StopAll();
                }
                catch (Exception ex)
                {
                    error = ex;
                }
            });
            thread.IsBackground = true;
            thread.Start();
            bool returned = thread.Join(timeout);
            if (error != null)
                throw new AssertFailedException("StopAll: " + error);
            return returned;
        }

        [TestMethod]
        public void StopAll_WhileElementsStartOnAnotherThread_Returns()
        {
            // a player that StopAll stops after it was registered but before it started
            // must still count as ended, or StopAll waits for it forever
            var elements = new List<IElement>();
            for (int i = 0; i < 50; ++i)
            {
                elements.Add(DataModule.ElementFactory.CreateSequentialContainer("Empty " + i));
            }
            bool done = false;
            var worker = new Thread(() =>
            {
                int i = 0;
                while (!Volatile.Read(ref done))
                {
                    PlayingModule.ElementPlayer.PlayElement(elements[i]);
                    i = (i + 1) % elements.Count;
                }
            });
            worker.IsBackground = true;
            worker.Start();
            var stopper = new Thread(() =>
            {
                var watch = Stopwatch.StartNew();
                while (watch.Elapsed < RaceDuration)
                {
                    PlayingModule.ElementPlayer.StopAll();
                }
            });
            stopper.IsBackground = true;
            bool returned;
            try
            {
                stopper.Start();
                returned = stopper.Join(RaceDuration + StopTimeout);
            }
            finally
            {
                Volatile.Write(ref done, true);
                worker.Join();
            }
            Assert.IsTrue(returned, "StopAll did not return");
        }

        [TestMethod]
        public void SetSoundVolume_WhileElementsEnd_DoesNotThrow()
        {
            AssertNoExceptionWhileElementsEnd(() => PlayingModule.ElementPlayer.SetVolume(VolumeTarget.Sounds, 100));
        }

        [TestMethod]
        public void StopAll_WhileElementsEnd_DoesNotThrow()
        {
            // Starts and StopAll come from one thread, as in the programs (UI thread);
            // the elements end on the thread pool after their start delay.
            var elements = new List<IElement>();
            for (int i = 0; i < 200; ++i)
            {
                ISequentialContainer container = DataModule.ElementFactory.CreateSequentialContainer("Delayed " + i);
                container.AddElement(DataModule.ElementFactory.CreateSequentialContainer("Empty " + i)).FixedStartDelay = TimeSpan.FromMilliseconds(i % 3);
                elements.Add(container);
            }
            Exception error = null;
            var watch = Stopwatch.StartNew();
            while (watch.Elapsed < RaceDuration && error == null)
            {
                elements.ForEach(element => PlayingModule.ElementPlayer.PlayElement(element));
                try
                {
                    Assert.IsTrue(StopAllReturnsWithin(StopTimeout), "StopAll did not return");
                }
                catch (AssertFailedException ex)
                {
                    error = ex;
                }
            }
            Assert.IsNull(error, error?.ToString());
        }

        private static void AssertNoExceptionWhileElementsEnd(System.Action action)
        {
            var elements = new List<IElement>();
            for (int i = 0; i < 50; ++i)
            {
                elements.Add(DataModule.ElementFactory.CreateSequentialContainer("Empty " + i));
            }
            Exception workerError = null;
            bool done = false;
            var worker = new Thread(() =>
            {
                try
                {
                    int i = 0;
                    while (!Volatile.Read(ref done))
                    {
                        PlayingModule.ElementPlayer.PlayElement(elements[i]);
                        i = (i + 1) % elements.Count;
                    }
                }
                catch (Exception ex)
                {
                    workerError = ex;
                }
            });
            worker.Start();
            Exception error = null;
            try
            {
                var watch = Stopwatch.StartNew();
                while (watch.Elapsed < RaceDuration && error == null)
                {
                    try
                    {
                        action();
                    }
                    catch (Exception ex)
                    {
                        error = ex;
                    }
                }
            }
            finally
            {
                Volatile.Write(ref done, true);
                worker.Join();
            }
            Assert.IsNull(workerError, "worker: " + workerError);
            Assert.IsNull(error, error?.ToString());
        }
    }
}
