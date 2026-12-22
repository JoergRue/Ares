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
using Avalonia;
using Avalonia.Controls;

namespace Ares.Player
{
    /// <summary>
    /// Lays its children out in rows, left to right, all as wide and as high as
    /// the largest child (the element and tag buttons of the player).
    /// </summary>
    public class UniformWrapPanel : Panel
    {
        public static readonly StyledProperty<double> SpacingProperty =
            AvaloniaProperty.Register<UniformWrapPanel, double>(nameof(Spacing), 4.0);

        static UniformWrapPanel()
        {
            AffectsMeasure<UniformWrapPanel>(SpacingProperty);
        }

        public double Spacing
        {
            get { return GetValue(SpacingProperty); }
            set { SetValue(SpacingProperty, value); }
        }

        private Size m_CellSize;
        private int m_Columns = 1;

        protected override Size MeasureOverride(Size availableSize)
        {
            double width = 0, height = 0;
            int count = 0;
            foreach (Control child in Children)
            {
                if (!child.IsVisible)
                    continue;
                child.Measure(Size.Infinity);
                width = Math.Max(width, child.DesiredSize.Width);
                height = Math.Max(height, child.DesiredSize.Height);
                ++count;
            }
            if (count == 0)
                return default;
            if (!double.IsInfinity(availableSize.Width))
                width = Math.Min(width, availableSize.Width);
            m_CellSize = new Size(width, height);
            m_Columns = double.IsInfinity(availableSize.Width)
                ? count
                : Math.Max(1, (int)((availableSize.Width + Spacing) / (width + Spacing)));
            int rows = (count + m_Columns - 1) / m_Columns;
            int columns = Math.Min(count, m_Columns);
            return new Size(columns * width + (columns - 1) * Spacing, rows * height + (rows - 1) * Spacing);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            int index = 0;
            foreach (Control child in Children)
            {
                if (!child.IsVisible)
                    continue;
                int row = index / m_Columns;
                int column = index % m_Columns;
                child.Arrange(new Rect(column * (m_CellSize.Width + Spacing), row * (m_CellSize.Height + Spacing), m_CellSize.Width, m_CellSize.Height));
                ++index;
            }
            return finalSize;
        }
    }
}
