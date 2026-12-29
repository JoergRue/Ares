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
using Avalonia;
using Avalonia.Media;
using Material.Icons;

namespace Ares.CommonGUI
{
    /// <summary>
    /// Coloured vector icons (Material Design Icons) for trees and lists, as images.
    /// The colours are chosen to be readable on light and dark backgrounds.
    /// Icons in buttons, toolbars and menus are MaterialIcon controls instead (see IconStyles.axaml).
    /// </summary>
    public static class AresIcons
    {
        public static readonly Color MusicColor = Color.Parse("#3B82F6");
        public static readonly Color SoundColor = Color.Parse("#0EA5A0");
        public static readonly Color ContainerColor = Color.Parse("#8B5CF6");
        public static readonly Color MacroColor = Color.Parse("#7C8594");
        public static readonly Color ModeColor = Color.Parse("#F59E0B");
        public static readonly Color FolderColor = Color.Parse("#E3A33B");
        public static readonly Color ErrorColor = Color.Parse("#E5484D");
        public static readonly Color WarningColor = Color.Parse("#F59E0B");
        public static readonly Color InfoColor = Color.Parse("#3B82F6");
        public static readonly Color DebugColor = Color.Parse("#7C8594");

        private static readonly Dictionary<(MaterialIconKind, Color, bool), IImage> sCache = new Dictionary<(MaterialIconKind, Color, bool), IImage>();

        /// <summary>
        /// The icon in the given colour. A reference icon gets a small arrow badge
        /// in its lower right corner, like a shortcut.
        /// </summary>
        public static IImage Get(MaterialIconKind kind, Color color, bool reference = false)
        {
            var key = (kind, color, reference);
            if (sCache.TryGetValue(key, out IImage image))
                return image;
            var group = new DrawingGroup();
            // keeps the image at the full 24x24 icon box, whatever the glyph covers
            group.Children.Add(new GeometryDrawing { Geometry = new RectangleGeometry(new Rect(0, 0, 24, 24)), Brush = Brushes.Transparent });
            group.Children.Add(new GeometryDrawing { Geometry = Glyph(kind), Brush = new SolidColorBrush(color) });
            if (reference)
            {
                var badgeColor = Color.FromRgb((byte)(color.R * 0.7), (byte)(color.G * 0.7), (byte)(color.B * 0.7));
                group.Children.Add(new GeometryDrawing { Geometry = new RectangleGeometry(new Rect(11, 11, 13, 13), 3, 3), Brush = new SolidColorBrush(badgeColor) });
                var arrow = Glyph(MaterialIconKind.ArrowTopRight);
                arrow.Transform = new MatrixTransform(Matrix.CreateScale(0.5, 0.5) * Matrix.CreateTranslation(11.5, 11.5));
                group.Children.Add(new GeometryDrawing { Geometry = arrow, Brush = Brushes.White });
            }
            image = new DrawingImage(group);
            sCache[key] = image;
            return image;
        }

        private static Geometry Glyph(MaterialIconKind kind)
        {
            return StreamGeometry.Parse(MaterialIconDataProvider.GetData(kind));
        }
    }
}
