/*
    Copyright (c) 2015  [Joerg Ruedenauer]
  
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
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;

using Ares.CommonGUI;

namespace Ares.Online
{
    public class OnlineOperations
    {
        private static readonly HttpClient s_HttpClient = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(30);
            return client;
        }

        /// <summary>
        /// Opens a URL in the default browser. Returns false (after a message) if that failed.
        /// </summary>
        public static async Task<bool> OpenUrl(Window owner, String url, String errorFormat = null)
        {
            try
            {
                var launcher = owner != null ? TopLevel.GetTopLevel(owner)?.Launcher : null;
                if (launcher != null && await launcher.LaunchUriAsync(new Uri(url)))
                    return true;
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
                return true;
            }
            catch (Exception ex)
            {
                await MessageBoxes.Show(owner, String.Format(errorFormat ?? StringResources.OpenHelpError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        public static void ShowHelppage(String url, Window owner)
        {
            _ = OpenUrl(owner, url, StringResources.OpenHelpError);
        }

        public static void ShowHomepage(Window owner)
        {
            _ = OpenUrl(owner, GetUrlBase(), StringResources.OpenHomepageError);
        }

        public static void CheckForUpdate(Window parent, bool verbose)
        {
            DoCheckForUpdate(parent, verbose, false);
        }

        public static async void CheckForNews(Window parent, bool manual)
        {
            String url = GetUrlBase();
            if (!System.Threading.Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName.StartsWith("de", StringComparison.InvariantCultureIgnoreCase))
            {
                url += "en/";
            }
            url += "ares_news.html";
            DownloadResult result = await Download(parent, url, StringResources.SearchingNews, manual);
            NewsDownloaded(result, parent, manual);
        }

        private static async void DoCheckForUpdate(Window parent, bool verbose, bool directDownload)
        {
            String url = GetUrlBase() + "ares_version.txt";
            DownloadResult result = await Download(parent, url, StringResources.SearchingVersion, verbose);
            if (directDownload)
                await DownloadSetupDirectly(result, parent);
            else
                await VersionDownloaded(result, parent, verbose);
        }

        public static void DownloadLatestSetup(Window parent)
        {
            DoCheckForUpdate(parent, true, true);
        }

        public static void DownloadSetup(Window parent, String version)
        {
            _ = DoDownloadSetup(parent, version, true);
        }

        private static async Task DoDownloadSetup(Window parent, String version, bool askForClose)
        {
            String urlBase = "http://sourceforge.net/projects/aresrpg/files/";
            String urlAppendix = "/download";
            String windowsPart = "-Setup.exe";
            String url = urlBase + version;
            if (OperatingSystem.IsWindows())
            {
                url += "/Ares-" + version + windowsPart + urlAppendix;
            }
            else
            {
                url += "/Ares_Portable_Linux_x" + (Environment.Is64BitOperatingSystem ? "64_" : "86_") + version + ".zip" + urlAppendix;
            }
            if (await OpenUrl(parent, url, StringResources.DownloadError))
            {
                if (askForClose && parent != null && await MessageBoxes.Show(parent, StringResources.CloseAres, StringResources.Ares, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    parent.Close();
                }
            }
        }

        private static Version ParseVersion(DownloadResult result, out Exception error)
        {
            error = result.Error;
            if (error != null)
                return null;
            try
            {
                return new Version(result.Text.Trim() + ".0");
            }
            catch (Exception e)
            {
                error = e;
                return null;
            }
        }

        private static async Task DownloadSetupDirectly(DownloadResult result, Window parent)
        {
            if (result.Cancelled)
                return;
            ParseVersion(result, out Exception ex);
            if (ex != null)
            {
                await MessageBoxes.Show(parent, String.Format(StringResources.DownloadError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            await DoDownloadSetup(parent, result.Text.Trim(), false);
        }

        private static async void NewsDownloaded(DownloadResult result, Window parent, bool manual)
        {
            if (result.Cancelled)
                return;
            if (result.Error != null)
            {
                // only a check the user asked for reports errors
                if (manual)
                    await MessageBoxes.Show(parent, String.Format(StringResources.NewsError, result.Error.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (String.IsNullOrEmpty(result.Text))
                return;
            bool hasNews = false;
            bool showDialog = false;
            String fileName = System.IO.Path.Combine(System.Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create), "Ares");
            fileName = System.IO.Path.Combine(fileName, "ares_news.html");
            if (!manual && System.IO.File.Exists(fileName))
            {
                try
                {
                    String fileContent = System.IO.File.ReadAllText(fileName);
                    hasNews = fileContent != result.Text;
                    showDialog = hasNews;
                }
                catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException)
                {
                    hasNews = true;
                    showDialog = true;
                }
            }
            else if (!manual)
            {
                hasNews = true;
                showDialog = false;
            }
            else
            {
                hasNews = true;
                showDialog = true;
            }
            if (hasNews)
            {
                try
                {
                    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(fileName));
                    System.IO.File.WriteAllText(fileName, result.Text);
                }
                catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException)
                {
                }
                if (showDialog)
                {
                    NewsDialog dialog = new NewsDialog();
                    dialog.SetNews(result.Text);
                    await dialog.ShowModal(parent);
                }
            }
        }

        private static async Task ChangeLogDownloaded(DownloadResult result, Window parent, String version)
        {
            if (result.Cancelled)
                return;
            String text = result.Error != null ? String.Format(StringResources.ChangeLogError, result.Error.Message) : result.Text;
            ChangeLogDialog dialog = new ChangeLogDialog(text);
            DialogResult res = await dialog.ShowModal(parent);
            if (res == DialogResult.OK)
            {
                DownloadSetup(parent, version);
            }
        }

        private static String GetUrlBase()
        {
            return "http://aresrpg.sourceforge.net/";
        }

        private static async Task VersionDownloaded(DownloadResult result, Window parent, bool verbose)
        {
            if (result.Cancelled)
                return;
            Version newVersion = ParseVersion(result, out Exception ex);
            if (ex != null)
            {
                await MessageBoxes.Show(parent, String.Format(StringResources.DownloadError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            String versionText = result.Text.Trim();
            Version currentVersion = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            if (currentVersion < newVersion)
            {
                NewVersionDialog dialog = new NewVersionDialog();
                DialogResult res = await dialog.ShowModal(parent);
                if (res != DialogResult.OK)
                    return;
                if (dialog.ShowChangeLog)
                {
                    String url = GetUrlBase() + StringResources.ChangeLogFile;
                    DownloadResult changeLog = await Download(parent, url, StringResources.GettingChangeLog, true);
                    await ChangeLogDownloaded(changeLog, parent, versionText);
                }
                else
                {
                    DownloadSetup(parent, versionText);
                }
            }
            else if (verbose)
            {
                await MessageBoxes.Show(parent, StringResources.NoNewVersion, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private class DownloadResult
        {
            public String Text { get; set; }
            public Exception Error { get; set; }
            public bool Cancelled { get; set; }
        }

        /// <summary>
        /// Downloads a text file. With showDialog, a cancelable progress dialog opens
        /// if the download takes longer than half a second.
        /// </summary>
        private static async Task<DownloadResult> Download(Window parent, String url, String text, bool showDialog)
        {
            var result = new DownloadResult();
            using (var cancellation = new CancellationTokenSource())
            {
                DownloadMonitor monitor = showDialog ? new DownloadMonitor(parent, text, cancellation) : null;
                monitor?.SetIndeterminate(text);
                try
                {
                    result.Text = await s_HttpClient.GetStringAsync(url, cancellation.Token);
                }
                catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
                {
                    result.Cancelled = true;
                }
                catch (Exception ex)
                {
                    result.Error = ex;
                }
                finally
                {
                    monitor?.Close();
                }
            }
            return result;
        }

        private class DownloadMonitor : ProgressMonitorBase
        {
            private readonly CancellationTokenSource m_Cancellation;
            private bool m_Canceled;

            public DownloadMonitor(Window parent, String text, CancellationTokenSource cancellation)
                : base(parent, text)
            {
                m_Cancellation = cancellation;
            }

            protected override void DoCancel()
            {
                m_Canceled = true;
                try
                {
                    m_Cancellation.Cancel();
                }
                catch (ObjectDisposedException)
                {
                }
            }

            public override bool Canceled
            {
                get
                {
                    lock (syncObject)
                    {
                        return m_Canceled;
                    }
                }
            }
        }
    }
}
