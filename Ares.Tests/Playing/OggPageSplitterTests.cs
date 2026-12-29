/*
 Copyright (c) 2026  [Joerg Ruedenauer]
 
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
using System.Linq;
using Ares.Playing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Playing
{
    /// <summary>
    /// Splitting the encoder's Ogg output into pages for the web API's audio stream.
    /// </summary>
    [TestClass]
    public class OggPageSplitterTests
    {
        /// <summary>An Ogg page with the given granule position and a body of the given size.</summary>
        private static byte[] Page(long granule, int bodySize, byte fill)
        {
            var lacing = new List<byte>();
            int rest = bodySize;
            while (rest >= 255)
            {
                lacing.Add(255);
                rest -= 255;
            }
            lacing.Add((byte)rest);
            var page = new List<byte>();
            page.AddRange("OggS"u8.ToArray());
            page.Add(0); // version
            page.Add(granule == 0 ? (byte)2 : (byte)0); // header type
            page.AddRange(BitConverter.GetBytes(granule));
            page.AddRange(new byte[4 + 4 + 4]); // serial, sequence, checksum
            page.Add((byte)lacing.Count);
            page.AddRange(lacing);
            page.AddRange(Enumerable.Repeat(fill, bodySize));
            return page.ToArray();
        }

        [TestMethod]
        public void PagesInPieces_AreReportedWhole()
        {
            byte[] first = Page(0, 19, 1);
            byte[] second = Page(960, 600, 2);
            byte[] third = Page(1920, 255, 3);
            byte[] stream = first.Concat(second).Concat(third).ToArray();
            var splitter = new OggPageSplitter();
            var pages = new List<byte[]>();
            for (int pos = 0; pos < stream.Length; pos += 7)
                splitter.Append(stream.AsSpan(pos, Math.Min(7, stream.Length - pos)), pages.Add);
            Assert.HasCount(3, pages);
            CollectionAssert.AreEqual(first, pages[0]);
            CollectionAssert.AreEqual(second, pages[1]);
            CollectionAssert.AreEqual(third, pages[2]);
        }

        [TestMethod]
        public void IncompletePage_WaitsForTheRest()
        {
            byte[] page = Page(480, 100, 4);
            var splitter = new OggPageSplitter();
            var pages = new List<byte[]>();
            splitter.Append(page.AsSpan(0, page.Length - 1), pages.Add);
            Assert.IsEmpty(pages);
            splitter.Append(page.AsSpan(page.Length - 1), pages.Add);
            Assert.HasCount(1, pages);
        }

        [TestMethod]
        public void BytesBeforeAPage_AreSkipped()
        {
            byte[] page = Page(480, 30, 5);
            var splitter = new OggPageSplitter();
            var pages = new List<byte[]>();
            splitter.Append(new byte[] { 1, 2, (byte)'O', (byte)'g', 3 }.Concat(page).ToArray(), pages.Add);
            Assert.HasCount(1, pages);
            CollectionAssert.AreEqual(page, pages[0]);
        }

        [TestMethod]
        public void GranulePosition_IsRead()
        {
            Assert.AreEqual(0L, OggPageSplitter.GranulePosition(Page(0, 10, 0)));
            Assert.AreEqual(123456789012L, OggPageSplitter.GranulePosition(Page(123456789012L, 10, 0)));
        }
    }
}
