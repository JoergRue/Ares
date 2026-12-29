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
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace Ares.CommonGUI
{
    /// <summary>
    /// Helpers replacing WinForms idioms: running code on the GUI thread
    /// (Invoke / BeginInvoke) and the common file and folder dialogs.
    /// </summary>
    public static class Ui
    {
        /// <summary>
        /// Applies the Appearance setting (0 light, 1 dark, 2 as the system) to the running application.
        /// </summary>
        public static void ApplyAppearance(int appearance)
        {
            if (Avalonia.Application.Current == null)
                return;
            Avalonia.Application.Current.RequestedThemeVariant = appearance switch
            {
                1 => Avalonia.Styling.ThemeVariant.Dark,
                2 => Avalonia.Styling.ThemeVariant.Default,
                _ => Avalonia.Styling.ThemeVariant.Light
            };
        }

        /// <summary>True if the caller is not on the GUI thread (WinForms: InvokeRequired).</summary>
        public static bool InvokeRequired
        {
            get { return !Dispatcher.UIThread.CheckAccess(); }
        }

        /// <summary>Runs the action on the GUI thread and waits for it (WinForms: Invoke).</summary>
        public static void Invoke(Action action)
        {
            if (Dispatcher.UIThread.CheckAccess())
                action();
            else
                Dispatcher.UIThread.Invoke(action);
        }

        /// <summary>Runs the function on the GUI thread and waits for its result.</summary>
        public static T Invoke<T>(Func<T> func)
        {
            if (Dispatcher.UIThread.CheckAccess())
                return func();
            else
                return Dispatcher.UIThread.Invoke(func);
        }

        /// <summary>The window that contains the control, or null.</summary>
        public static Window GetWindow(Avalonia.Visual control)
        {
            return control != null ? TopLevel.GetTopLevel(control) as Window : null;
        }

        /// <summary>Queues the action for the GUI thread (WinForms: BeginInvoke).</summary>
        public static void Post(Action action)
        {
            Dispatcher.UIThread.Post(action);
        }

        /// <summary>
        /// Wraps an event handler that the platform calls outside the dispatcher (e.g. drag &amp; drop
        /// events during a system drag on X11): an exception in it would end the program without
        /// the error dialog. The exception is thrown again in a dispatcher job instead, where
        /// Dispatcher.UIThread.UnhandledException handles it.
        /// </summary>
        public static EventHandler<T> Guarded<T>(EventHandler<T> handler) where T : EventArgs
        {
            return (sender, e) =>
            {
                try
                {
                    handler(sender, e);
                }
                catch (Exception ex)
                {
                    var info = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex);
                    Dispatcher.UIThread.Post(() => info.Throw());
                }
            };
        }

        /// <summary>Runs the action directly on the GUI thread, else queues it.</summary>
        public static void InvokeOrPost(Action action)
        {
            if (Dispatcher.UIThread.CheckAccess())
                action();
            else
                Dispatcher.UIThread.Post(action);
        }

        /// <summary>
        /// Opens a local file with the application the system associates with it. Returns false if that failed.
        /// </summary>
        public static async Task<bool> LaunchFile(Avalonia.Visual parent, String path)
        {
            TopLevel topLevel = TopLevel.GetTopLevel(parent);
            if (topLevel == null)
                return false;
            IStorageFile file = await topLevel.StorageProvider.TryGetFileFromPathAsync(path);
            if (file == null)
                return false;
            return await topLevel.Launcher.LaunchFileAsync(file);
        }

        /// <summary>
        /// Lets the user choose a folder. Returns the local path, or null if canceled.
        /// </summary>
        public static async Task<String> SelectFolder(Control parent, String title, String startPath)
        {
            IStorageProvider storage = TopLevel.GetTopLevel(parent)?.StorageProvider;
            if (storage == null)
                return null;
            var options = new FolderPickerOpenOptions { Title = title, AllowMultiple = false };
            if (!String.IsNullOrEmpty(startPath) && System.IO.Directory.Exists(startPath))
                options.SuggestedStartLocation = await storage.TryGetFolderFromPathAsync(startPath);
            IReadOnlyList<IStorageFolder> folders = await storage.OpenFolderPickerAsync(options);
            return folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
        }

        /// <summary>
        /// A file type filter, from a WinForms filter part such as "Ares Projects|*.ares".
        /// </summary>
        public static List<FilePickerFileType> ParseFilter(String winFormsFilter)
        {
            var result = new List<FilePickerFileType>();
            if (String.IsNullOrEmpty(winFormsFilter))
                return result;
            String[] parts = winFormsFilter.Split('|');
            for (int i = 0; i + 1 < parts.Length; i += 2)
            {
                result.Add(new FilePickerFileType(parts[i]) { Patterns = parts[i + 1].Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) });
            }
            return result;
        }

        /// <summary>
        /// Lets the user choose files to open. Returns the local paths (empty if canceled).
        /// The filter uses the WinForms syntax ("Name|*.ext|Other|*.a;*.b").
        /// </summary>
        public static async Task<List<String>> OpenFiles(Control parent, String title, String filter, String startPath, bool allowMultiple)
        {
            var result = new List<String>();
            IStorageProvider storage = TopLevel.GetTopLevel(parent)?.StorageProvider;
            if (storage == null)
                return result;
            var options = new FilePickerOpenOptions { Title = title, AllowMultiple = allowMultiple, FileTypeFilter = ParseFilter(filter) };
            String startDir = GetStartDirectory(startPath);
            if (startDir != null)
                options.SuggestedStartLocation = await storage.TryGetFolderFromPathAsync(startDir);
            foreach (IStorageFile file in await storage.OpenFilePickerAsync(options))
            {
                String path = file.TryGetLocalPath();
                if (path != null)
                    result.Add(path);
            }
            return result;
        }

        /// <summary>
        /// Lets the user choose one file to open. Returns its local path, or null if canceled.
        /// </summary>
        public static async Task<String> OpenFile(Control parent, String title, String filter, String startPath)
        {
            List<String> files = await OpenFiles(parent, title, filter, startPath, false);
            return files.Count > 0 ? files[0] : null;
        }

        /// <summary>
        /// Lets the user choose a file to save. Returns its local path, or null if canceled.
        /// </summary>
        public static async Task<String> SaveFile(Control parent, String title, String filter, String defaultExtension, String suggestedPath)
        {
            IStorageProvider storage = TopLevel.GetTopLevel(parent)?.StorageProvider;
            if (storage == null)
                return null;
            var options = new FilePickerSaveOptions
            {
                Title = title,
                FileTypeChoices = ParseFilter(filter),
                DefaultExtension = defaultExtension,
                ShowOverwritePrompt = true,
            };
            if (!String.IsNullOrEmpty(suggestedPath))
            {
                options.SuggestedFileName = System.IO.Path.GetFileName(suggestedPath);
                String startDir = GetStartDirectory(suggestedPath);
                if (startDir != null)
                    options.SuggestedStartLocation = await storage.TryGetFolderFromPathAsync(startDir);
            }
            IStorageFile file = await storage.SaveFilePickerAsync(options);
            return file?.TryGetLocalPath();
        }

        private static String GetStartDirectory(String path)
        {
            if (String.IsNullOrEmpty(path))
                return null;
            if (System.IO.Directory.Exists(path))
                return path;
            String dir = System.IO.Path.GetDirectoryName(path);
            return !String.IsNullOrEmpty(dir) && System.IO.Directory.Exists(dir) ? dir : null;
        }
    }

    /// <summary>
    /// Base class for modal dialogs that end with a <see cref="DialogResult"/>.
    /// Show them with <c>await dialog.ShowDialog&lt;DialogResult&gt;(owner)</c>
    /// or <see cref="ShowModal"/>.
    /// </summary>
    public class DialogWindow : Window
    {
        public DialogWindow()
        {
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
        }

        /// <summary>The result the dialog closed with (None if closed through the title bar).</summary>
        public DialogResult DialogResult { get; private set; } = DialogResult.None;

        /// <summary>Closes the dialog with the result.</summary>
        public void Close(DialogResult result)
        {
            DialogResult = result;
            base.Close(result);
        }

        /// <summary>Shows the dialog modally; returns Cancel if it was closed without a result.</summary>
        public async Task<DialogResult> ShowModal(Window owner)
        {
            if (owner == null)
                owner = MessageBoxes.MainWindow;
            if (owner != null && owner.IsVisible)
            {
                await ShowDialog(owner);
            }
            else
            {
                var closed = new TaskCompletionSource<bool>();
                Closed += (s, e) => closed.TrySetResult(true);
                Show();
                await closed.Task;
            }
            return DialogResult == DialogResult.None ? DialogResult.Cancel : DialogResult;
        }

        /// <summary>Shows the dialog modally over the window that contains the control.</summary>
        public Task<DialogResult> ShowModal(Avalonia.Visual ownerControl)
        {
            return ShowModal(Ui.GetWindow(ownerControl));
        }
    }
}
