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
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Material.Icons;
using Ares.CommonGUI;

namespace Ares.Editor
{
    /// <summary>
    /// The Editor's tree and list icons: vector icons (see AresIcons), plus the Ares logo
    /// from the Assets folder for the project node.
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

        public static Bitmap AresSmall => Get("aressmall.png");

        public static IImage Folder => AresIcons.Get(MaterialIconKind.Folder, AresIcons.FolderColor);
        public static IImage MusicFile => AresIcons.Get(MaterialIconKind.MusicNote, AresIcons.MusicColor);
        public static IImage SoundFile => AresIcons.Get(MaterialIconKind.Waveform, AresIcons.SoundColor);
        public static IImage ModeElement => AresIcons.Get(MaterialIconKind.ViewParallel, AresIcons.ContainerColor);
        public static IImage Error => AresIcons.Get(MaterialIconKind.AlertCircle, AresIcons.ErrorColor);
        public static IImage Warning => AresIcons.Get(MaterialIconKind.Alert, AresIcons.WarningColor);

        /// <summary>
        /// The project tree's icons, by image index: random music list, sequential music list,
        /// background sound choice, background sounds, project, choice container, sequential container,
        /// parallel container, mode, macro, broken reference, music by tags, web radio;
        /// then the same again for references.
        /// </summary>
        public static List<IImage> CreateProjectTreeIcons()
        {
            var icons = new (MaterialIconKind Kind, Color Color)[]
            {
                (MaterialIconKind.ShuffleVariant, AresIcons.MusicColor),
                (MaterialIconKind.PlaylistMusic, AresIcons.MusicColor),
                (MaterialIconKind.Dice5, AresIcons.SoundColor),
                (MaterialIconKind.SpeakerMultiple, AresIcons.SoundColor),
                (MaterialIconKind.Folder, AresIcons.FolderColor), // project: replaced by the logo below
                (MaterialIconKind.ArrowDecision, AresIcons.ContainerColor),
                (MaterialIconKind.FormatListNumbered, AresIcons.ContainerColor),
                (MaterialIconKind.ViewParallel, AresIcons.ContainerColor),
                (MaterialIconKind.Theater, AresIcons.ModeColor),
                (MaterialIconKind.Cog, AresIcons.MacroColor),
                (MaterialIconKind.AlertCircle, AresIcons.ErrorColor),
                (MaterialIconKind.TagMultiple, AresIcons.MusicColor),
                (MaterialIconKind.Radio, AresIcons.MusicColor),
            };
            var list = new List<IImage>();
            foreach (bool reference in new[] { false, true })
            {
                for (int i = 0; i < icons.Length; ++i)
                {
                    list.Add(i == 4 ? AresSmall : AresIcons.Get(icons[i].Kind, icons[i].Color, reference && i != 10));
                }
            }
            return list;
        }
    }
}
