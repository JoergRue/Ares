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
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Ares.AudioSource;
using Ares.ModelInfo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.AudioSource
{
    /// <summary>
    /// Downloading a file found by an audio source plugin (e.g. Freesound), through a
    /// fake HTTP handler.
    /// </summary>
    [TestClass]
    public class UrlFileSearchResultTests
    {
        // .invalid never resolves: no test reaches the network
        private const String Url = "http://freesound.invalid/sounds/door.wav";

        private String m_Root;
        private String m_Target;
        private HttpClient m_OldClient;

        [TestInitialize]
        public void SetUp()
        {
            m_Root = Path.Combine(Path.GetTempPath(), "AresTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_Root);
            m_Target = Path.Combine(m_Root, "Sounds", "door.wav");
            m_OldClient = UrlFileSearchResult.HttpClient;
        }

        [TestCleanup]
        public void TearDown()
        {
            UrlFileSearchResult.HttpClient = m_OldClient;
            if (Directory.Exists(m_Root))
                Directory.Delete(m_Root, true);
        }

        [TestMethod]
        public void Download_WritesTheContentIntoTheTargetFile()
        {
            UseHandler(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Encoding.ASCII.GetBytes("sound")) });

            Download();

            Assert.AreEqual("sound", File.ReadAllText(m_Target));
        }

        [TestMethod]
        public void Download_FailedRequest_ThrowsAndLeavesNoFile()
        {
            UseHandler(() => new HttpResponseMessage(HttpStatusCode.NotFound));

            Assert.ThrowsExactly<HttpRequestException>(() => Download());

            Assert.AreEqual(0, Directory.GetFiles(Path.GetDirectoryName(m_Target)).Length, "file left");
        }

        [TestMethod]
        public void Download_BrokenOffTransfer_LeavesNoFile()
        {
            // a stub file (empty) would count as missing, a partial one as downloaded
            UseHandler(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new BreakingStream()) });

            Assert.ThrowsExactly<IOException>(() => Download());

            Assert.AreEqual(0, Directory.GetFiles(Path.GetDirectoryName(m_Target)).Length, "file left");
        }

        [TestMethod]
        public void HttpClient_WaitsThreeMinutes()
        {
            // Freesound is slow at times
            Assert.AreEqual(TimeSpan.FromSeconds(180), m_OldClient.Timeout);
        }

        private void UseHandler(Func<HttpResponseMessage> respond)
        {
            UrlFileSearchResult.HttpClient = new HttpClient(new FakeHandler(respond));
        }

        private void Download()
        {
            UrlFileSearchResult result = new UrlFileSearchResult(null, Ares.Data.SoundFileType.SoundEffect, Url, "door.wav");
            result.Download(new NoMonitor(), new FixedTarget(m_Target));
        }

        private class FakeHandler : HttpMessageHandler
        {
            private readonly Func<HttpResponseMessage> m_Respond;

            public FakeHandler(Func<HttpResponseMessage> respond)
            {
                m_Respond = respond;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                return Task.FromResult(m_Respond());
            }
        }

        /// <summary>Delivers some bytes, then fails as a broken connection does.</summary>
        private class BreakingStream : Stream
        {
            private bool m_Delivered;

            public override int Read(byte[] buffer, int offset, int count)
            {
                if (m_Delivered)
                    throw new IOException("connection lost");
                m_Delivered = true;
                buffer[offset] = (byte)'s';
                return 1;
            }

            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }

        private class FixedTarget : ITargetDirectoryProvider
        {
            private readonly String m_Path;

            public FixedTarget(String path)
            {
                m_Path = path;
            }

            public String GetFullPath(IDeployableAudioFile audioFile) => m_Path;
            public String GetFolderWithinLibrary(IDeployableAudioFile audioFile) => throw new NotSupportedException();
            public String GetPathWithinLibrary(IDeployableAudioFile audioFile) => throw new NotSupportedException();
            public void SetBaseTargetDirectory(String directory) => throw new NotSupportedException();
        }

        private class NoMonitor : IAbsoluteProgressMonitor
        {
            public double TaskSize { get; set; }
            public bool Canceled => false;
            public void SetProgress(double amount) { }
            public void SetProgress(double amount, String text) { }
            public void SetIndeterminate() { }
            public void ThrowIfCancellationRequested() { }
            public void IncreaseProgress(double percent) { }
            public void IncreaseProgress(double percent, String text) { }
            public void SetProgress(int percent, String text) { }
            public void SetIndeterminate(String text) { }
        }
    }
}
