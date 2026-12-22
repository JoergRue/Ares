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
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Ares.CommonGUI
{
    public enum MessageBoxButtons { OK, OKCancel, YesNo, YesNoCancel }

    public enum MessageBoxIcon { None, Information, Warning, Error, Question }

    /// <summary>
    /// Result of a dialog (the values of the former WinForms DialogResult that Ares uses).
    /// </summary>
    public enum DialogResult { None, OK, Cancel, Yes, No }

    /// <summary>
    /// Message boxes (Avalonia has none of its own). Modal to the owner window if one is given.
    /// </summary>
    public static class MessageBoxes
    {
        /// <summary>Message box modal to the window that contains the given control.</summary>
        public static Task<DialogResult> Show(Visual owner, String text)
        {
            return Show(Ui.GetWindow(owner), text);
        }

        public static Task<DialogResult> Show(Visual owner, String text, String caption)
        {
            return Show(Ui.GetWindow(owner), text, caption);
        }

        public static Task<DialogResult> Show(Visual owner, String text, String caption, MessageBoxButtons buttons)
        {
            return Show(Ui.GetWindow(owner), text, caption, buttons);
        }

        public static Task<DialogResult> Show(Visual owner, String text, String caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            return Show(Ui.GetWindow(owner), text, caption, buttons, icon);
        }

        public static Task<DialogResult> Show(Window owner, String text)
        {
            return Show(owner, text, "Ares", MessageBoxButtons.OK, MessageBoxIcon.None);
        }

        public static Task<DialogResult> Show(Window owner, String text, String caption)
        {
            return Show(owner, text, caption, MessageBoxButtons.OK, MessageBoxIcon.None);
        }

        public static Task<DialogResult> Show(Window owner, String text, String caption, MessageBoxButtons buttons)
        {
            return Show(owner, text, caption, buttons, MessageBoxIcon.None);
        }

        public static async Task<DialogResult> Show(Window owner, String text, String caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            var window = new Window
            {
                Title = caption,
                SizeToContent = SizeToContent.WidthAndHeight,
                CanResize = false,
                ShowInTaskbar = owner == null,
                WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
                MinWidth = 300,
                MaxWidth = 640,
            };
            DialogResult result = DialogResult.None;
            DialogResult cancelResult = DialogResult.Cancel;

            var buttonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Spacing = 8,
                Margin = new Thickness(0, 16, 0, 0),
            };
            void AddButton(String label, DialogResult value, bool isDefault, bool isCancel)
            {
                var button = new Button { Content = label, MinWidth = 80, IsDefault = isDefault, IsCancel = isCancel, HorizontalContentAlignment = HorizontalAlignment.Center };
                button.Click += (s, e) => { result = value; window.Close(value); };
                buttonPanel.Children.Add(button);
            }
            switch (buttons)
            {
                case MessageBoxButtons.OK:
                    AddButton(UIStrings.MessageBox_OK, DialogResult.OK, true, true);
                    cancelResult = DialogResult.OK;
                    break;
                case MessageBoxButtons.OKCancel:
                    AddButton(UIStrings.MessageBox_OK, DialogResult.OK, true, false);
                    AddButton(UIStrings.MessageBox_Cancel, DialogResult.Cancel, false, true);
                    break;
                case MessageBoxButtons.YesNo:
                    AddButton(UIStrings.MessageBox_Yes, DialogResult.Yes, true, false);
                    AddButton(UIStrings.MessageBox_No, DialogResult.No, false, true);
                    cancelResult = DialogResult.No;
                    break;
                case MessageBoxButtons.YesNoCancel:
                    AddButton(UIStrings.MessageBox_Yes, DialogResult.Yes, true, false);
                    AddButton(UIStrings.MessageBox_No, DialogResult.No, false, false);
                    AddButton(UIStrings.MessageBox_Cancel, DialogResult.Cancel, false, true);
                    break;
            }

            var content = new DockPanel { Margin = new Thickness(16) };
            DockPanel.SetDock(buttonPanel, Dock.Bottom);
            content.Children.Add(buttonPanel);
            Control iconControl = CreateIcon(icon);
            if (iconControl != null)
            {
                iconControl.Margin = new Thickness(0, 0, 12, 0);
                iconControl.VerticalAlignment = VerticalAlignment.Top;
                DockPanel.SetDock(iconControl, Dock.Left);
                content.Children.Add(iconControl);
            }
            content.Children.Add(new SelectableTextBlock { Text = text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
            window.Content = content;

            Window parent = owner ?? MainWindow;
            if (parent != null && parent.IsVisible)
            {
                await window.ShowDialog(parent);
            }
            else
            {
                var closed = new TaskCompletionSource<bool>();
                window.Closed += (s, e) => closed.TrySetResult(true);
                window.Show();
                await closed.Task;
            }
            return result == DialogResult.None ? cancelResult : result;
        }

        /// <summary>
        /// The application's main window, if there is one.
        /// </summary>
        public static Window MainWindow
        {
            get
            {
                return (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
            }
        }

        private static Control CreateIcon(MessageBoxIcon icon)
        {
            String symbol;
            Color color;
            switch (icon)
            {
                case MessageBoxIcon.Information: symbol = "i"; color = Color.FromRgb(0x1E, 0x6F, 0xD9); break;
                case MessageBoxIcon.Warning: symbol = "!"; color = Color.FromRgb(0xE0, 0x9A, 0x00); break;
                case MessageBoxIcon.Error: symbol = "✕"; color = Color.FromRgb(0xC4, 0x2B, 0x1C); break;
                case MessageBoxIcon.Question: symbol = "?"; color = Color.FromRgb(0x1E, 0x6F, 0xD9); break;
                default: return null;
            }
            return new Border
            {
                Width = 32,
                Height = 32,
                CornerRadius = new CornerRadius(16),
                Background = new SolidColorBrush(color),
                Child = new TextBlock
                {
                    Text = symbol,
                    Foreground = Brushes.White,
                    FontWeight = FontWeight.Bold,
                    FontSize = 18,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            };
        }
    }
}
