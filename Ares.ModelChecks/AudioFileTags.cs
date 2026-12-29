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
                    result.Title = Clean(reader.Title);
                    result.Artist = Clean(reader.Artist);
                    result.Album = Clean(reader.Album);
                    result.Genre = Clean(reader.Genre);
                    result.Mood = Clean(reader.Mood);
                }
                // TagReader garbles UTF-16 ID3v2 frames: read them directly where they exist
                System.Collections.Generic.Dictionary<String, String> id3 = Id3v2Text.Read(channel);
                if (id3 != null)
                {
                    result.Title = Frame(id3, "TIT2") ?? result.Title;
                    result.Artist = Frame(id3, "TPE1") ?? result.Artist;
                    result.Album = Frame(id3, "TALB") ?? result.Album;
                    result.Genre = MergeGenre(Frame(id3, "TCON"), result.Genre);
                    result.Mood = Frame(id3, "TMOO") ?? Frame(id3, "TXXX:MOOD") ?? result.Mood;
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

        private static String Frame(System.Collections.Generic.Dictionary<String, String> frames, String id)
        {
            return frames.TryGetValue(id, out String value) ? Clean(value) : null;
        }

        // the genres of ID3v1 (0 to 79)
        private static readonly String[] s_Id3v1Genres =
        {
            "Blues", "Classic Rock", "Country", "Dance", "Disco", "Funk", "Grunge", "Hip-Hop",
            "Jazz", "Metal", "New Age", "Oldies", "Other", "Pop", "R&B", "Rap", "Reggae", "Rock",
            "Techno", "Industrial", "Alternative", "Ska", "Death Metal", "Pranks", "Soundtrack",
            "Euro-Techno", "Ambient", "Trip-Hop", "Vocal", "Jazz+Funk", "Fusion", "Trance",
            "Classical", "Instrumental", "Acid", "House", "Game", "Sound Clip", "Gospel", "Noise",
            "AlternRock", "Bass", "Soul", "Punk", "Space", "Meditative", "Instrumental Pop",
            "Instrumental Rock", "Ethnic", "Gothic", "Darkwave", "Techno-Industrial", "Electronic",
            "Pop-Folk", "Eurodance", "Dream", "Southern Rock", "Comedy", "Cult", "Gangsta",
            "Top 40", "Christian Rap", "Pop/Funk", "Jungle", "Native American", "Cabaret",
            "New Wave", "Psychadelic", "Rave", "Showtunes", "Trailer", "Lo-Fi", "Tribal",
            "Acid Punk", "Acid Jazz", "Polka", "Retro", "Musical", "Rock & Roll", "Hard Rock",
        };

        // ID3v2 genres may be references to the ID3v1 list: "(17)", "17" or "(17)Rock";
        // 2.4 tags may have several genres (joined with "; " by Id3v2Text).
        private static String MergeGenre(String id3Genre, String readerGenre)
        {
            if (id3Genre == null)
                return readerGenre;
            String[] parts = id3Genre.Split("; ");
            System.Collections.Generic.List<String> genres = new System.Collections.Generic.List<String>();
            foreach (String part in parts)
            {
                // an unknown number stays as it is in a list, a single one gives way to the reader's genre
                String genre = GenreName(part) ?? (parts.Length > 1 ? part.Trim() : null);
                if (!String.IsNullOrEmpty(genre) && !genres.Contains(genre))
                    genres.Add(genre);
            }
            return genres.Count > 0 ? String.Join("; ", genres) : (readerGenre ?? id3Genre);
        }

        // The name of one genre; null for an unknown number or an empty text.
        private static String GenreName(String genre)
        {
            String text = genre;
            String reference = null;
            while (text.StartsWith("(") && text.IndexOf(')') > 1 && !text.StartsWith("(("))
            {
                reference ??= text.Substring(1, text.IndexOf(')') - 1);
                text = text.Substring(text.IndexOf(')') + 1);
            }
            if (text.Length == 0)
                text = reference ?? String.Empty;
            if (int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int number))
                return number < s_Id3v1Genres.Length ? s_Id3v1Genres[number] : null;
            return text.Length > 0 ? text : null;
        }

        // Removes byte order marks and terminating zeros that some readers leave in the text.
        private static String Clean(String text)
        {
            if (text == null)
                return null;
            text = text.Replace("\uFEFF", String.Empty).Replace("\uFFFE", String.Empty).TrimEnd('\0', ' ').TrimStart();
            return text.Length > 0 ? text.Replace('\0', '/') : null;
        }
    }
}
