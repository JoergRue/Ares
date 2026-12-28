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
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Ares.ModelInfo
{
    /// <summary>
    /// Text frames of an ID3v2 tag (versions 2.2 to 2.4), from the raw tag BASS provides.
    /// </summary>
    /// <remarks>
    /// ManagedBass's TagReader decodes UTF-16 frames wrongly: it keeps the byte order mark and
    /// loses the last character when the frame has a terminator, as most taggers write it.
    /// </remarks>
    static class Id3v2Text
    {
        private const int MaxTagSize = 16 * 1024 * 1024;

        /// <summary>
        /// Frame id (as in ID3v2.3/2.4; "TXXX:DESCRIPTION" for user-defined frames) to text.
        /// Null if the channel has no (readable) ID3v2 tag.
        /// </summary>
        public static Dictionary<String, String> Read(int channel)
        {
            IntPtr pointer = ManagedBass.Bass.ChannelGetTags(channel, ManagedBass.TagType.ID3v2);
            if (pointer == IntPtr.Zero)
                return null;
            byte[] header = new byte[10];
            Marshal.Copy(pointer, header, 0, header.Length);
            if (header[0] != 'I' || header[1] != 'D' || header[2] != '3')
                return null;
            int version = header[3];
            int flags = header[5];
            int size = SyncSafe(header, 6);
            if (version < 2 || version > 4 || size <= 0 || size > MaxTagSize)
                return null;
            byte[] tag = new byte[size];
            Marshal.Copy(pointer + header.Length, tag, 0, size);
            if ((flags & 0x80) != 0 && version < 4)
                tag = RemoveUnsynchronisation(tag, 0, tag.Length);
            if (version == 2 && (flags & 0x40) != 0)
                return null; // compressed, never defined
            try
            {
                return ReadFrames(tag, version, flags);
            }
            catch (ArgumentException)
            {
                return null; // broken tag
            }
        }

        private static Dictionary<String, String> ReadFrames(byte[] tag, int version, int flags)
        {
            Dictionary<String, String> result = new Dictionary<String, String>(StringComparer.Ordinal);
            int pos = 0;
            if (version >= 3 && (flags & 0x40) != 0)
            {
                // extended header: its size doesn't include itself in 2.3, does in 2.4
                pos = version == 3 ? BigEndian(tag, 0, 4) + 4 : SyncSafe(tag, 0);
            }
            int idLength = version == 2 ? 3 : 4;
            int headerLength = version == 2 ? 6 : 10;
            while (pos >= 0 && pos + headerLength <= tag.Length)
            {
                if (tag[pos] == 0)
                    break; // padding
                String id = Encoding.ASCII.GetString(tag, pos, idLength);
                int frameSize = version == 2 ? BigEndian(tag, pos + 3, 3)
                    : version == 3 ? BigEndian(tag, pos + 4, 4)
                    : FrameSizeV24(tag, pos);
                int frameFlags = version == 2 ? 0 : tag[pos + 9];
                pos += headerLength;
                if (frameSize <= 0 || frameSize > tag.Length - pos)
                    break;
                if (id[0] == 'T')
                {
                    String key = ToV23Id(id);
                    // in 2.4, the tag's unsynchronisation flag means that all frames are unsynchronised
                    bool unsynchronised = version == 4 && ((frameFlags & 0x02) != 0 || (flags & 0x80) != 0);
                    String text = ReadTextFrame(tag, pos, frameSize, version, frameFlags, unsynchronised, key == "TXXX", out String description);
                    if (text != null)
                    {
                        if (key == "TXXX")
                            key = "TXXX:" + (description ?? String.Empty).ToUpperInvariant();
                        result.TryAdd(key, text);
                    }
                }
                pos += frameSize;
            }
            return result;
        }

        // Size of a 2.4 frame. Some taggers wrote it as a plain number, as in 2.3: use that where
        // the syncsafe size can't be right (a byte with its high bit, or no frame after it).
        private static int FrameSizeV24(byte[] tag, int pos)
        {
            int plain = BigEndian(tag, pos + 4, 4);
            if (((tag[pos + 4] | tag[pos + 5] | tag[pos + 6] | tag[pos + 7]) & 0x80) != 0)
                return plain;
            int syncSafe = SyncSafe(tag, pos + 4);
            if (syncSafe == plain || IsFrameStart(tag, pos + 10L + syncSafe))
                return syncSafe;
            return IsFrameStart(tag, pos + 10L + plain) ? plain : syncSafe;
        }

        // The end of the tag, padding (zeros up to the end) or a frame id (A-Z, 0-9).
        private static bool IsFrameStart(byte[] tag, long pos)
        {
            if (pos < 0 || pos > tag.Length)
                return false;
            if (pos == tag.Length)
                return true;
            if (tag[pos] == 0)
            {
                for (long i = pos; i < tag.Length; ++i)
                {
                    if (tag[i] != 0)
                        return false;
                }
                return true;
            }
            if (pos + 4 > tag.Length)
                return false;
            for (long i = pos; i < pos + 4; ++i)
            {
                byte c = tag[i];
                if (!((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')))
                    return false;
            }
            return true;
        }

        private static String ReadTextFrame(byte[] tag, int start, int length, int version, int frameFlags, bool unsynchronised, bool userDefined, out String description)
        {
            description = null;
            if (version == 3)
            {
                if ((frameFlags & 0xC0) != 0)
                    return null; // compressed or encrypted
                if ((frameFlags & 0x20) != 0)
                {
                    // group id
                    ++start;
                    --length;
                }
            }
            else if (version == 4)
            {
                if ((frameFlags & 0x0C) != 0)
                    return null; // compressed or encrypted
                if ((frameFlags & 0x40) != 0)
                {
                    // group id
                    ++start;
                    --length;
                }
                if ((frameFlags & 0x01) != 0)
                {
                    // data length indicator
                    start += 4;
                    length -= 4;
                }
            }
            if (length < 1)
                return null;
            byte[] data = new byte[length];
            Array.Copy(tag, start, data, 0, length);
            if (unsynchronised)
                data = RemoveUnsynchronisation(data, 0, data.Length);

            String[] values = DecodeStrings(data);
            int first = 0;
            if (userDefined)
            {
                // TXXX: description, then the value
                if (values.Length < 2)
                    return null;
                description = values[0];
                first = 1;
            }
            List<String> texts = new List<String>();
            for (int i = first; i < values.Length; ++i)
            {
                if (values[i].Length > 0)
                    texts.Add(values[i]);
            }
            return texts.Count > 0 ? String.Join("; ", texts) : null;
        }

        // The text of a frame: encoding byte, then strings separated (and maybe ended) by 0.
        private static String[] DecodeStrings(byte[] data)
        {
            int encoding = data[0];
            String text;
            switch (encoding)
            {
                case 0:
                    text = Encoding.Latin1.GetString(data, 1, data.Length - 1);
                    break;
                case 1:
                    text = DecodeUtf16(data, 1, data.Length - 1, false);
                    break;
                case 2:
                    text = DecodeUtf16(data, 1, data.Length - 1, true);
                    break;
                case 3:
                    text = Encoding.UTF8.GetString(data, 1, data.Length - 1);
                    break;
                default:
                    return Array.Empty<String>();
            }
            return text.Replace("\uFEFF", String.Empty).TrimEnd('\0').Split('\0');
        }

        // UTF-16; every string of the frame may start with its own byte order mark.
        private static String DecodeUtf16(byte[] data, int start, int length, bool bigEndian)
        {
            StringBuilder result = new StringBuilder(length / 2);
            int end = start + (length & ~1);
            for (int i = start; i + 1 < end; i += 2)
            {
                char c = bigEndian ? (char)((data[i] << 8) | data[i + 1]) : (char)(data[i] | (data[i + 1] << 8));
                if (c == '\uFEFF')
                    continue;
                if (c == '\uFFFE')
                {
                    // byte order mark of the other order
                    bigEndian = !bigEndian;
                    continue;
                }
                result.Append(c);
            }
            return result.ToString();
        }

        private static String ToV23Id(String id)
        {
            switch (id)
            {
                case "TT2": return "TIT2";
                case "TP1": return "TPE1";
                case "TAL": return "TALB";
                case "TCO": return "TCON";
                case "TXX": return "TXXX";
                default: return id;
            }
        }

        private static byte[] RemoveUnsynchronisation(byte[] data, int start, int length)
        {
            List<byte> result = new List<byte>(length);
            for (int i = start; i < start + length; ++i)
            {
                result.Add(data[i]);
                if (data[i] == 0xFF && i + 1 < start + length && data[i + 1] == 0)
                    ++i;
            }
            return result.ToArray();
        }

        private static int SyncSafe(byte[] data, int pos)
        {
            if (pos < 0 || pos + 4 > data.Length)
                throw new ArgumentException("size outside the tag");
            return ((data[pos] & 0x7F) << 21) | ((data[pos + 1] & 0x7F) << 14) | ((data[pos + 2] & 0x7F) << 7) | (data[pos + 3] & 0x7F);
        }

        private static int BigEndian(byte[] data, int pos, int count)
        {
            if (pos < 0 || pos + count > data.Length)
                throw new ArgumentException("size outside the tag");
            long value = 0;
            for (int i = 0; i < count; ++i)
                value = (value << 8) | data[pos + i];
            return value > int.MaxValue ? -1 : (int)value;
        }
    }
}
