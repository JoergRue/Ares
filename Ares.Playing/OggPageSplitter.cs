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

namespace Ares.Playing
{
    /// <summary>
    /// Splits an Ogg stream (an encoder's output, in pieces of any size) into complete pages.
    /// </summary>
    public sealed class OggPageSplitter
    {
        private const int HeaderSize = 27;

        private byte[] m_Buffer = new byte[64 * 1024];
        private int m_Length;

        /// <summary>Adds data; calls pageReady for every page that is complete now.</summary>
        public void Append(ReadOnlySpan<byte> data, Action<byte[]> pageReady)
        {
            if (m_Length + data.Length > m_Buffer.Length)
                Array.Resize(ref m_Buffer, Math.Max(m_Buffer.Length * 2, m_Length + data.Length));
            data.CopyTo(m_Buffer.AsSpan(m_Length));
            m_Length += data.Length;

            int pos = 0;
            while (m_Length - pos >= HeaderSize)
            {
                if (!IsCapturePattern(pos))
                {
                    // not at a page start (shouldn't happen with an encoder's output): look for the next one
                    int next = m_Buffer.AsSpan(pos + 1, m_Length - pos - 1).IndexOf("OggS"u8);
                    pos = next >= 0 ? pos + 1 + next : m_Length - 3;
                    continue;
                }
                int segments = m_Buffer[pos + 26];
                if (m_Length - pos < HeaderSize + segments)
                    break;
                int size = HeaderSize + segments;
                for (int i = 0; i < segments; ++i)
                    size += m_Buffer[pos + HeaderSize + i];
                if (m_Length - pos < size)
                    break;
                pageReady(m_Buffer.AsSpan(pos, size).ToArray());
                pos += size;
            }
            if (pos > 0)
            {
                Array.Copy(m_Buffer, pos, m_Buffer, 0, m_Length - pos);
                m_Length -= pos;
            }
        }

        private bool IsCapturePattern(int pos)
        {
            return m_Buffer[pos] == (byte)'O' && m_Buffer[pos + 1] == (byte)'g' && m_Buffer[pos + 2] == (byte)'g' && m_Buffer[pos + 3] == (byte)'S';
        }

        /// <summary>The page's granule position (0 for the header pages of Opus and Vorbis).</summary>
        public static long GranulePosition(byte[] page)
        {
            return System.Buffers.Binary.BinaryPrimitives.ReadInt64LittleEndian(page.AsSpan(6, 8));
        }
    }
}
