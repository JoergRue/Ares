using Ares.AudioSource;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Ares.ModelInfo;
using Ares.Data;
using System.Net;
using System.Threading.Tasks;

namespace Ares.AudioSource.Freesound
{
    public class FreesoundAudioSource : IAudioSource
    {
        public const string AUDIO_SOURCE_ID = "freesound";

        private FreesoundClient m_Client = new FreesoundClient(Settings.Default.FreesoundApiBase);

        #region IAudioSource interface implementation

        public byte[] Icon
        {
            get
            {
                using (var stream = GetType().Assembly.GetManifestResourceStream("Ares.AudioSource.Freesound.Resources.freesound-icon.png"))
                using (var memory = new System.IO.MemoryStream())
                {
                    stream.CopyTo(memory);
                    return memory.ToArray();
                }
            }
        }
        public string Id { get { return AUDIO_SOURCE_ID; } }
        public string Name { get { return StringResources.FreesoundAudioSourceName; } }

        public Task<IEnumerable<ISearchResult>> Search(string query, int pageSize, int pageIndex, IAbsoluteProgressMonitor monitor, out int? totalNumberOfResults)
        {
            IEnumerable<ISearchResult> results = new List<ISearchResult>();

            // Perform the search
            results = new FreesoundApiSearch(this, this.m_Client, monitor)
                        .GetSearchResults(query, pageSize, pageIndex, out totalNumberOfResults);

            var completionSource = new TaskCompletionSource<IEnumerable<ISearchResult>>();
            completionSource.SetResult((ICollection<ISearchResult>)results);
            return completionSource.Task;
        }

        public Task<IEnumerable<ISearchResult>> SearchSimilar(string id, int pageSize, int pageIndex, IAbsoluteProgressMonitor monitor, out int? totalNumberOfResults)
        {
            IEnumerable<ISearchResult> results = new List<ISearchResult>();

            // Perform the search
            results = new FreesoundApiSearch(this, this.m_Client, monitor)
                        .GetSimilarSearchResults(id, pageSize, pageIndex, out totalNumberOfResults);

            var completionSource = new TaskCompletionSource<IEnumerable<ISearchResult>>();
            completionSource.SetResult((ICollection<ISearchResult>)results);
            return completionSource.Task;
        }
        #endregion
    }
}
