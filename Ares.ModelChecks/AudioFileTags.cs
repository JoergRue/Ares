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

namespace Ares.ModelInfo
{
    /// <summary>
    /// Title, artist, album, genre, mood and duration of an audio file, read through BASS.
    /// Replaces Bass.Net's TAG_INFO / BassTags.BASS_TAG_GetFromFile.
    /// </summary>
    public class AudioFileTags
    {
        public String Title { get; private set; }
        public String Artist { get; private set; }
        public String Album { get; private set; }
        public String Genre { get; private set; }
        public String Mood { get; private set; }

        /// <summary>Duration in seconds.</summary>
        public double Duration { get; private set; }

        /// <summary>
        /// Reads the tags of a file. Returns null if BASS cannot open the file.
        /// BASS must have been initialized.
        /// </summary>
        /// <param name="path">Full path of the file.</param>
        /// <param name="useFileNameAsDefaultTitle">Use the file name as title if the file has none.</param>
        /// <param name="exactDuration">Scan the whole file for an exact duration (slower).</param>
        public static AudioFileTags Read(String path, bool useFileNameAsDefaultTitle, bool exactDuration)
        {
            ManagedBass.BassFlags flags = ManagedBass.BassFlags.Decode;
            if (exactDuration)
                flags |= ManagedBass.BassFlags.Prescan;
            int channel = ManagedBass.Bass.CreateStream(path, 0, 0, flags);
            if (channel == 0)
                return null;
            try
            {
                ManagedBass.TagReader reader = ManagedBass.TagReader.Read(channel);
                AudioFileTags result = new AudioFileTags();
                if (reader != null)
                {
                    result.Title = reader.Title;
                    result.Artist = reader.Artist;
                    result.Album = reader.Album;
                    result.Genre = reader.Genre;
                    result.Mood = reader.Mood;
                }
                if (String.IsNullOrEmpty(result.Title) && useFileNameAsDefaultTitle)
                    result.Title = System.IO.Path.GetFileNameWithoutExtension(path);
                long length = ManagedBass.Bass.ChannelGetLength(channel);
                result.Duration = length >= 0 ? ManagedBass.Bass.ChannelBytes2Seconds(channel, length) : 0.0;
                return result;
            }
            finally
            {
                ManagedBass.Bass.StreamFree(channel);
            }
        }
    }
}
