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

        // releases are published on GitHub, tagged v<version> (see .github/workflows/release.yml)
        private const String GitHubRepository = "JoergRue/Ares";
        private const String LatestReleaseApiUrl = "https://api.github.com/repos/" + GitHubRepository + "/releases/latest";
        private const String ReleasesUrl = "https://github.com/" + GitHubRepository + "/releases";
        private const String RawFilesUrl = "https://raw.githubusercontent.com/" + GitHubRepository + "/";

        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(30);
            // GitHub's API refuses requests without a user agent
            String version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0";
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Ares/" + version);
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
            _ = OpenUrl(owner, GetLocalizedUrlBase(), StringResources.OpenHomepageError);
        }

        public static void CheckForUpdate(Window parent, bool verbose)
        {
            DoCheckForUpdate(parent, verbose, false);
        }

        public static async void CheckForNews(Window parent, bool manual)
        {
            String url = GetLocalizedUrlBase() + "ares_news.html";
            DownloadResult result = await Download(parent, url, StringResources.SearchingNews, manual);
            NewsDownloaded(result, parent, manual);
        }

        private static async void DoCheckForUpdate(Window parent, bool verbose, bool directDownload)
        {
            DownloadResult result = await Download(parent, LatestReleaseApiUrl, StringResources.SearchingVersion, verbose);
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
            // Windows: the setup itself; elsewhere the release page, which lists the
            // packages (.deb, .rpm) and portable archives per architecture
            String url = OperatingSystem.IsWindows()
                ? ReleasesUrl + "/download/v" + version + "/Ares-" + version + "-Setup.exe"
                : ReleasesUrl + "/tag/v" + version;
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
                Version version = Version.Parse(ReleaseVersionText(result.Text));
                // the assemblies have four parts (3.4.0.0)
                return new Version(version.Major, version.Minor, Math.Max(version.Build, 0), Math.Max(version.Revision, 0));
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
            await DoDownloadSetup(parent, ReleaseVersionText(result.Text), false);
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

        // the homepage on GitHub Pages (docs/ on master): German at the root, English under en/
        private static String GetLocalizedUrlBase()
        {
            String url = "https://joergrue.github.io/Ares/";
            if (!System.Threading.Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName.StartsWith("de", StringComparison.InvariantCultureIgnoreCase))
            {
                url += "en/";
            }
            return url;
        }

        private static async Task VersionDownloaded(DownloadResult result, Window parent, bool verbose)
        {
            if (result.Cancelled)
                return;
            // no release published yet
            if (result.Error is HttpRequestException { StatusCode: System.Net.HttpStatusCode.NotFound })
            {
                if (verbose)
                    await MessageBoxes.Show(parent, StringResources.NoNewVersion, StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Version newVersion = ParseVersion(result, out Exception ex);
            // the automatic check at start-up stays quiet when offline or GitHub doesn't answer
            if (ex != null && verbose)
            {
                await MessageBoxes.Show(parent, String.Format(StringResources.DownloadError, ex.Message), StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (ex != null)
                return;
            String versionText = ReleaseVersionText(result.Text);
            Version currentVersion = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            if (currentVersion < newVersion)
            {
                NewVersionDialog dialog = new NewVersionDialog();
                DialogResult res = await dialog.ShowModal(parent);
                if (res != DialogResult.OK)
                    return;
                if (dialog.ShowChangeLog)
                {
                    // the change log of the release's tag; the German one is Latin-1
                    String url = RawFilesUrl + "v" + versionText + "/" + StringResources.ChangeLogFile;
                    System.Text.Encoding encoding = StringResources.ChangeLogFile.EndsWith("_de.txt", StringComparison.OrdinalIgnoreCase)
                        ? System.Text.Encoding.Latin1 : System.Text.Encoding.UTF8;
                    DownloadResult changeLog = await Download(parent, url, StringResources.GettingChangeLog, true, encoding);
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

        /// <summary>
        /// The version of the latest release from GitHub's answer (tag "v3.5.0" -> "3.5.0").
        /// </summary>
        private static String ReleaseVersionText(String releaseJson)
        {
            using (var document = System.Text.Json.JsonDocument.Parse(releaseJson))
            {
                String tag = document.RootElement.GetProperty("tag_name").GetString() ?? String.Empty;
                return tag.Trim().TrimStart('v', 'V');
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
        private static async Task<DownloadResult> Download(Window parent, String url, String text, bool showDialog, System.Text.Encoding encoding = null)
        {
            var result = new DownloadResult();
            using (var cancellation = new CancellationTokenSource())
            {
                DownloadMonitor monitor = showDialog ? new DownloadMonitor(parent, text, cancellation) : null;
                monitor?.SetIndeterminate(text);
                try
                {
                    if (encoding != null)
                        result.Text = encoding.GetString(await s_HttpClient.GetByteArrayAsync(url, cancellation.Token));
                    else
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
