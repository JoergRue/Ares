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
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Ares.Editor
{
    /// <summary>
    /// The Editor's images (Assets folder), loaded on first use.
    /// </summary>
    static class ImageResources
    {
        private static readonly Dictionary<String, Bitmap> sCache = new Dictionary<String, Bitmap>();

        public static Bitmap Get(String fileName)
        {
            if (!sCache.TryGetValue(fileName, out Bitmap bitmap))
            {
                using (var stream = AssetLoader.Open(new Uri("avares://Ares.Editor/Assets/" + fileName)))
                {
                    bitmap = new Bitmap(stream);
                }
                sCache[fileName] = bitmap;
            }
            return bitmap;
        }

        public static Bitmap aressmall => Get("aressmall.png");
        public static Bitmap AudioSourceSearchIcon => Get("AudioSourceSearchIcon.png");
        public static Bitmap base_cog_32 => Get("base_cog_32.png");
        public static Bitmap base_cog_32_ref => Get("base_cog_32_ref.png");
        public static Bitmap error => Get("error.png");
        public static Bitmap eventlogError => Get("eventlogError.png");
        public static Bitmap eventlogWarn => Get("eventlogWarn.png");
        public static Bitmap Folder => Get("Folder.png");
        public static Bitmap Information => Get("Information.gif");
        public static Bitmap interrogation => Get("interrogation.png");
        public static Bitmap Multiple_Selection => Get("Multiple_Selection.png");
        public static Bitmap music1 => Get("music1.png");
        public static Bitmap musicbytags => Get("musicbytags.png");
        public static Bitmap musicbytags_ref => Get("musicbytags_ref.png");
        public static Bitmap musicIcon => Get("musicIcon.png");
        public static Bitmap parallel => Get("parallel.png");
        public static Bitmap parallel_ref => Get("parallel_ref.png");
        public static Bitmap parallelsounds => Get("parallelsounds.png");
        public static Bitmap parallelsounds_ref => Get("parallelsounds_ref.png");
        public static Bitmap project_filter => Get("project_filter.png");
        public static Bitmap random => Get("random.png");
        public static Bitmap random_music_list => Get("random_music_list.png");
        public static Bitmap random_music_list_ref => Get("random_music_list_ref.png");
        public static Bitmap random_ref => Get("random_ref.png");
        public static Bitmap randomsounds => Get("randomsounds.png");
        public static Bitmap randomsounds_ref => Get("randomsounds_ref.png");
        public static Bitmap redo => Get("redo.png");
        public static Bitmap RunSmall => Get("RunSmall.png");
        public static Bitmap sequential => Get("rightarrow.png");
        public static Bitmap sequential_music_list => Get("sequential_music_list.png");
        public static Bitmap sequential_music_list_ref => Get("sequential_music_list_ref.png");
        public static Bitmap sequential_ref => Get("sequential_ref.png");
        public static Bitmap SeriousWarning => Get("SeriousWarning.png");
        public static Bitmap SeriousWarning_ref => Get("SeriousWarning_ref.png");
        public static Bitmap sounds => Get("sounds.png");
        public static Bitmap sounds1 => Get("sounds1.png");
        public static Bitmap StopSmall => Get("StopSmall.png");
        public static Bitmap undo => Get("undo.png");
        public static Bitmap vierge => Get("vierge.png");
        public static Bitmap volumes => Get("volumes.png");
        public static Bitmap WebRadio => Get("WebRadio.png");
        public static Bitmap WebRadio_Ref => Get("WebRadio_Ref.png");
    }
}
