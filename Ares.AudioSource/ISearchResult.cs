using Ares.AudioSource;
using Ares.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Ares.ModelInfo;
using System.Threading;

namespace Ares.AudioSource
{
    /// <summary>
    /// Available types of search results
    /// </summary>
    public enum AudioSearchResultType
    {
        /// <summary>
        /// Audio files containing music
        /// </summary>
        MusicFile,
        /// <summary>
        /// Audio files containing sound effects
        /// </summary>
        SoundFile,
        /// <summary>
        /// Complete arrangements of audio files (IModeElements)
        /// </summary>
        ModeElement
    }

    /// <summary>
    /// Generic search result interface
    /// </summary>
    public interface ISearchResult
    {
        /// <summary>
        /// Identifier of this search result entry (unique within the IAudioSource)
        /// </summary>
        string Id { get; }
        /// <summary>
        /// Title of this search result entry
        /// </summary>
        string Title { get; }
        /// <summary>
        /// Author of the search result entry
        /// </summary>
        string Author { get; }
        /// <summary>
        /// Licensing information for this search result entry
        /// </summary>
        string License { get; }
        /// <summary>
        /// Duration of this search result entry, if available
        /// </summary>
        TimeSpan Duration { get; }
        /// <summary>
        /// More elaborate description of this search result entry
        /// </summary>
        string Description { get; }

        /// <summary>
        /// Average rating of this search result entry - may be absent if it hasn't been rated yet.
        /// </summary>
        double? AverageRating { get; }
        /// <summary>
        /// Average rating of this search result entry
        /// </summary>
        int NumberOfRatings { get; }

        /// <summary>
        /// List of tags associated with this search result entry
        /// </summary>
        List<String> Tags { get; }

        /// <summary>
        /// The IAudioSource that returned this search result
        /// </summary>
        IAudioSource AudioSource { get; }

        /// <summary>
        /// The AudioSearchResultType of the search result
        /// </summary>
        AudioSearchResultType ResultType { get; }

        /// <summary>
        /// List of actual audio files required by this search result.
        /// Normally this might contain only one entry (the file itself), but results of 
        /// type ModeElement may require multiple files.
        /// </summary>
        IEnumerable<IDeployableAudioFile> RequiredFiles { get; }
    }

    /// <summary>
    /// An ISearchResult comprised of just a single file which can be added to file containers
    /// within the project
    /// </summary>
    public interface IFileSearchResult : ISearchResult, IDeployableAudioFile
    {

    }

    /// <summary>
    /// An ISearchResult that can be added as a child to a ModeElement
    /// </summary>
    public interface IModeElementSearchResult : ISearchResult
    {
        /// <summary>
        /// Returns the IModeElement definition of this search result.
        /// The ITargetDirectoryProvider is responsible for providing the paths within the ARES library where downloaded audio files
        /// will be placed.
        /// </summary>
        /// <param name="targetDirectoryProvider"></param>
        /// <returns></returns>
        IModeElement GetModeElementDefinition(ITargetDirectoryProvider targetDirectoryProvider);
    }

    /// <summary>
    /// A specific version of the IModeElementSearchResult that can, in addition to a "normal" IModeElement definition
    /// return an IModeElement definition which uses only content streamed directly from the internet.
    /// 
    /// This is relevant for preview/pre-listen mode, where streaming is required so we don't have to download
    /// all files in advance.
    /// </summary>
    public interface IStreamingModeElementSearchResult : IModeElementSearchResult
    {
        /// <summary>
        /// Returns the IModeElement definition of this search result.
        /// The ITargetDirectoryProvider is responsible for providing the paths within the ARES library where downloaded audio files
        /// will be placed.
        /// </summary>
        /// <returns></returns>
        IModeElement GetStreamingModeElementDefinition();
    }

    //#####################################################################################################
    //#
    //# Basic implementations of the above interfaces
    //#
    //#####################################################################################################

    /// <summary>
    /// Basic implementation of ISearchResult
    /// </summary>
    public class BaseSearchResult : ISearchResult
    {
        protected BaseSearchResult(IAudioSource audioSource, AudioSearchResultType resultType)
        {
            this.ResultType = resultType;
            this.AudioSource = audioSource;
            this.FilesToBeDownloaded = new List<IDeployableAudioFile>();
        }

        public virtual IAudioSource AudioSource { get; internal set; }

        public virtual string Author { get; set; }
        public virtual double? AverageRating { get; set; }
        public virtual string Description { get; set; }
        public virtual TimeSpan Duration { get; set; }
        public virtual string Id { get; set; }
        public virtual string License { get; set; }
        public virtual int NumberOfRatings { get; set; }
        public virtual AudioSearchResultType ResultType { get; set; }
        public virtual List<string> Tags { get; set; }
        public virtual string Title { get; set; }

        public virtual IList<IDeployableAudioFile> FilesToBeDownloaded { get; internal set; }

        IEnumerable<IDeployableAudioFile> ISearchResult.RequiredFiles
        {
            get
            {
                return FilesToBeDownloaded;
            }
        }
    }

    /// <summary>
    /// Basic implementation of an IFileSearchResult downloaded from the internet
    /// </summary>
    public class UrlFileSearchResult : BaseSearchResult, IFileSearchResult, IDownloadableAudioFile
    {
        // Freesound is slow at times; replaceable by tests
        internal static System.Net.Http.HttpClient HttpClient { get; set; } = new System.Net.Http.HttpClient() { Timeout = TimeSpan.FromSeconds(180) };

        public UrlFileSearchResult(IAudioSource audioSource, SoundFileType fileType, string url, string filename): 
            base(audioSource, fileType == SoundFileType.Music ? AudioSearchResultType.MusicFile : AudioSearchResultType.SoundFile)
        {
            this.FileType = fileType;
            this.SourceUrl = url;
            this.Filename = filename;
        }

        public virtual double? DownloadSize { get; set; }

        public virtual double? DeploymentCost { get { return DownloadSize; } }

        public virtual string Filename { get; set;  }

        public virtual SoundFileType FileType { get; internal set; }

        public virtual string SourceUrl { get; internal set; }

        public AudioDeploymentResult Deploy(IAbsoluteProgressMonitor monitor, ITargetDirectoryProvider targetDirectoryProvider)
        {
            return Download(monitor, targetDirectoryProvider);
        }

        public AudioDeploymentResult Download(IAbsoluteProgressMonitor monitor, ITargetDirectoryProvider targetDirectoryProvider)
        {
            string downloadTargetPath = targetDirectoryProvider.GetFullPath(this);

            // Make sure the target directory exists
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(downloadTargetPath));

            // Only download if the target file doesn't exist (or is empty, that is, a stub)
            if (!System.IO.File.Exists(downloadTargetPath) || new System.IO.FileInfo(downloadTargetPath).Length == 0)
            {
                // Download the file (synchronously)
                // into a temporary file first: a partial file would count as downloaded
                string partFilePath = downloadTargetPath + ".part";
                try
                {
                    DownloadTo(new Uri(SourceUrl), partFilePath);
                    System.IO.File.Move(partFilePath, downloadTargetPath, true);
                }
                catch
                {
                    try
                    {
                        System.IO.File.Delete(partFilePath);
                    }
                    catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException)
                    {
                        // the error of the download matters
                    }
                    throw;
                }

                // TODO: set additional ID3 information regarding source, author, license, tags etc. on the file
            }
            monitor.IncreaseProgress(DownloadSize.GetValueOrDefault(1));

            return AudioDeploymentResult.SUCCESS;
        }

        /// <summary>
        /// Downloads into the file. The client's time limit applies to the answer and to each
        /// stretch without data: a slow download goes on as long as data arrives.
        /// </summary>
        private static void DownloadTo(Uri uri, string path)
        {
            TimeSpan timeout = HttpClient.Timeout;
            using (var noData = new CancellationTokenSource(timeout))
            {
                try
                {
                    using (var response = HttpClient.GetAsync(uri, System.Net.Http.HttpCompletionOption.ResponseHeadersRead, noData.Token).GetAwaiter().GetResult())
                    {
                        response.EnsureSuccessStatusCode();
                        using (var source = response.Content.ReadAsStream(noData.Token))
                        using (var target = System.IO.File.Create(path))
                        {
                            byte[] buffer = new byte[81920];
                            noData.CancelAfter(timeout);
                            int read;
                            while ((read = source.ReadAsync(buffer, 0, buffer.Length, noData.Token).GetAwaiter().GetResult()) > 0)
                            {
                                target.Write(buffer, 0, read);
                                noData.CancelAfter(timeout);
                            }
                        }
                    }
                }
                catch (OperationCanceledException ex)
                {
                    // nothing else cancels the download; the Editor shows no message for a cancellation
                    throw new TimeoutException(new TimeoutException().Message, ex);
                }
            }
        }
    }

}
