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
using System.Linq;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ares.Data;

namespace Ares.Players.Web
{
    /// <summary>
    /// The web interface of the player (see WebApi.md): a Kestrel server with a REST API,
    /// a Server-Sent Events stream and the web controller's static files.
    /// Keeps the state that the API reports, updated by the host (Inform... methods)
    /// and by the playing engine (callbacks).
    /// </summary>
    public sealed class WebNetwork : INetwork, Ares.Playing.IProjectPlayingCallbacks
    {
        /// <summary>Folder of the web controller's files, next to the program.</summary>
        public const String WebRootFolder = "WebController";

        internal static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

        internal static JsonSerializerOptions CreateJsonOptions()
        {
            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
            return options;
        }

        private readonly INetworkClient m_Client;
        private readonly Object m_Sync = new Object();
        private readonly PlayerState m_State = new PlayerState();
        private readonly List<EventClient> m_EventClients = new List<EventClient>();
        private WebApplication m_App;
        private CancellationTokenSource m_StopSource;
        private ServiceAnnouncer m_Announcer;
        private bool m_CallbacksAdded;

        public WebNetwork(INetworkClient client)
        {
            m_Client = client;
            m_State.Player = new PlayerInfo { Name = Dns.GetHostName(), Version = Version };
            m_State.AudioStream = Settings.Settings.Instance.WebAudioStream;
        }

        private void OnWebAudioStreamToggled()
        {
            bool value = Settings.Settings.Instance.WebAudioStream;
            lock (m_Sync)
            {
                if (m_State.AudioStream == value)
                    return;
                m_State.AudioStream = value;
            }
            Send("audioStream", value);
        }

        public static String Version
        {
            get
            {
                var version = typeof(WebNetwork).Assembly.GetName().Version;
                return version != null ? version.ToString(3) : String.Empty;
            }
        }

        /// <summary>
        /// The address under which controllers reach the web controller.
        /// </summary>
        public static String GetControllerUrl()
        {
            String host = Settings.Settings.Instance.IPAddress;
            if (String.IsNullOrEmpty(host))
                host = Dns.GetHostName();
            else if (IPAddress.TryParse(host, out IPAddress address) && address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
            {
                int index = host.IndexOf('%');
                if (index != -1)
                    host = host.Substring(0, index);
                host = "[" + host + "]";
            }
            return "http://" + host + ":" + Settings.Settings.Instance.WebTcpPort + "/";
        }

        /// <summary>
        /// The controller address as QR code in PNG format (black on white).
        /// </summary>
        public static byte[] GetControllerQrPng(int pixelsPerModule)
        {
            using (var generator = new QRCoder.QRCodeGenerator())
            using (var data = generator.CreateQrCode(GetControllerUrl(), QRCoder.QRCodeGenerator.ECCLevel.M))
            {
                return new QRCoder.PngByteQRCode(data).GetGraphic(pixelsPerModule);
            }
        }

        /// <summary>
        /// The controller address as QR code for a console (half-block characters,
        /// meant for light text on a dark background).
        /// </summary>
        public static String GetControllerQrText()
        {
            using (var generator = new QRCoder.QRCodeGenerator())
            using (var data = generator.CreateQrCode(GetControllerUrl(), QRCoder.QRCodeGenerator.ECCLevel.M))
            {
                return new QRCoder.AsciiQRCode(data).GetGraphicSmall(true, false, Environment.NewLine);
            }
        }

        #region INetwork

        public bool ClientConnected
        {
            get { lock (m_Sync) { return m_EventClients.Count > 0; } }
        }

        public String ClientName
        {
            get
            {
                lock (m_Sync)
                {
                    if (m_EventClients.Count == 0)
                        return String.Empty;
                    return "Web: " + String.Join(", ", m_EventClients.Select(c => c.Address).Distinct());
                }
            }
        }

        public void ListenForClient()
        {
            lock (m_Sync)
            {
                if (m_App != null)
                    return;
            }
            if (!m_CallbacksAdded)
            {
                Ares.Playing.PlayingModule.AddCallbacks(this);
                PlayingControl.WebAudioStreamToggled += OnWebAudioStreamToggled;
                m_CallbacksAdded = true;
            }
            StartServer();
        }

        public void StopListenForClient()
        {
            StopServer();
        }

        public void DisconnectClient(bool listenAgain)
        {
            List<EventClient> clients;
            lock (m_Sync)
            {
                clients = new List<EventClient>(m_EventClients);
            }
            foreach (var client in clients)
                client.Close();
            if (!listenAgain)
                StopServer();
        }

        public void Shutdown()
        {
            StopServer();
            if (m_CallbacksAdded)
            {
                Ares.Playing.PlayingModule.RemoveCallbacks(this);
                PlayingControl.WebAudioStreamToggled -= OnWebAudioStreamToggled;
                m_CallbacksAdded = false;

            }
        }

        public void ErrorOccurred(int elementId, string errorMessage)
        {
            String text = errorMessage;
            if (elementId != -1)
            {
                IElement element = DataModule.ElementRepository.GetElement(elementId);
                if (element != null)
                    text = String.Format(StringResources.PlayError, element.Title, errorMessage);
            }
            Send("message", new MessageEvent { Type = "error", Text = text });
        }

        public void InformClientOfPossibleTags(int languageId, IProject project)
        {
            var categories = BuildTagCategories(languageId, project);
            lock (m_Sync)
            {
                m_State.TagCategories = categories;
            }
            Send("tagCategories", categories);
        }

        public void InformClientOfProject(IProject newProject)
        {
            lock (m_Sync)
            {
                SetProject(newProject);
                // the hosts report the new project's mode before the project itself: keep what fits
                if (!HasMode(m_State.ActiveMode))
                    m_State.ActiveMode = null;
                m_State.ActiveElements = m_State.ActiveElements.Where(HasModeElement).ToList();
                m_State.Music = null;
                m_State.MusicList = null;
                m_State.ImportProgress = null;
            }
            SendState();
        }

        public void InformClientOfEverything(int overallVolume, int musicVolume, int soundVolume, IMode mode, MusicInfo music,
            IList<IModeElement> elements, IProject project, int musicListId, bool musicRepeat,
            int tagLanguageId, IList<int> activeTags, TagCategoryCombination categoryCombination, int fadeTime, bool fadeOnlyOnChange,
            bool musicOnAllChannels, int fadeOnPreviousNextOption, int fadeOnPreviousNextTime)
        {
            var categories = BuildTagCategories(tagLanguageId, project);
            var musicList = BuildMusicList(musicListId);
            lock (m_Sync)
            {
                SetProject(project);
                m_State.Volume = new VolumeState { Overall = overallVolume, Music = musicVolume, Sounds = soundVolume };
                m_State.ActiveMode = mode != null ? mode.Title : null;
                m_State.ActiveElements = elements != null ? elements.Select(e => e.Id).ToList() : new List<int>();
                if (music == null || (String.IsNullOrEmpty(music.ShortTitle) && String.IsNullOrEmpty(music.LongTitle)))
                    m_State.Music = null;
                else
                    m_State.Music = new MusicState { Id = m_State.Music?.Id, Title = music.ShortTitle, LongTitle = music.LongTitle };
                m_State.MusicList = musicList;
                m_State.Repeat = musicRepeat;
                m_State.TagCategories = categories;
                m_State.Tags = new TagState
                {
                    Active = activeTags != null ? new List<int>(activeTags) : new List<int>(),
                    Combination = ToApi(categoryCombination),
                    FadeTime = fadeTime,
                    FadeOnlyOnChange = fadeOnlyOnChange
                };
                m_State.MusicOnAllSpeakers = musicOnAllChannels;
                m_State.PreviousNextFading = new FadingState { Mode = (FadingMode)Math.Clamp(fadeOnPreviousNextOption, 0, 2), Time = fadeOnPreviousNextTime };
            }
            SendState();
        }

        public void InformClientOfVolume(Ares.Playing.VolumeTarget target, int value)
        {
            VolumeState volume;
            lock (m_Sync)
            {
                volume = new VolumeState { Overall = m_State.Volume.Overall, Music = m_State.Volume.Music, Sounds = m_State.Volume.Sounds };
                switch (target)
                {
                    case Ares.Playing.VolumeTarget.Both:
                        volume.Overall = value;
                        break;
                    case Ares.Playing.VolumeTarget.Music:
                        volume.Music = value;
                        break;
                    case Ares.Playing.VolumeTarget.Sounds:
                        volume.Sounds = value;
                        break;
                }
                if (volume.Overall == m_State.Volume.Overall && volume.Music == m_State.Volume.Music && volume.Sounds == m_State.Volume.Sounds)
                    return;
                m_State.Volume = volume;
            }
            Send("volume", volume);
        }

        public void InformClientOfFading(int fadeTime, bool fadeOnlyOnChange)
        {
            UpdateTags(tags => { tags.FadeTime = fadeTime; tags.FadeOnlyOnChange = fadeOnlyOnChange; });
        }

        public void InformClientOfImportProgress(int percent, String additionalInfo)
        {
            ImportProgressState progress = percent >= 0 && percent < 100 ? new ImportProgressState { Percent = percent, Info = additionalInfo } : null;
            lock (m_Sync)
            {
                m_State.ImportProgress = progress;
            }
            Send("importProgress", progress);
        }

        #endregion

        #region Playing callbacks

        public void ModeChanged(IMode newMode)
        {
            String title = newMode != null ? newMode.Title : null;
            lock (m_Sync)
            {
                m_State.ActiveMode = title;
            }
            Send("activeMode", title);
        }

        public void ModeElementStarted(IModeElement element)
        {
            UpdateActiveElements(element.Id, true);
        }

        public void ModeElementFinished(IModeElement element)
        {
            UpdateActiveElements(element.Id, false);
        }

        public void SoundStarted(int elementId)
        {
        }

        public void SoundFinished(int elementId)
        {
        }

        public void MusicStarted(int elementId)
        {
            MusicInfo info = MusicInfo.GetInfo(elementId);
            var music = new MusicState { Id = elementId, Title = info.ShortTitle, LongTitle = info.LongTitle };
            lock (m_Sync)
            {
                m_State.Music = music;
            }
            Send("music", music);
        }

        public void MusicFinished(int elementId)
        {
            lock (m_Sync)
            {
                if (m_State.Music == null || m_State.Music.Id != elementId)
                    return;
                m_State.Music = null;
            }
            Send("music", null);
        }

        public void MusicPlaylistStarted(int elementId)
        {
            var musicList = BuildMusicList(elementId);
            lock (m_Sync)
            {
                m_State.MusicList = musicList;
            }
            Send("musicList", musicList);
        }

        public void MusicPlaylistFinished(int elementId)
        {
            lock (m_Sync)
            {
                if (m_State.MusicList == null || m_State.MusicList.Id != elementId)
                    return;
                m_State.MusicList = null;
            }
            Send("musicList", null);
        }

        public void MusicRepeatChanged(bool repeat)
        {
            lock (m_Sync)
            {
                m_State.Repeat = repeat;
            }
            Send("repeat", repeat);
        }

        public void MusicOnAllSpeakersChanged(bool onAllSpeakers)
        {
            lock (m_Sync)
            {
                m_State.MusicOnAllSpeakers = onAllSpeakers;
            }
            Send("musicOnAllSpeakers", onAllSpeakers);
        }

        public void PreviousNextFadingChanged(bool fade, bool crossFade, int fadeTime)
        {
            var fading = new FadingState { Mode = fade ? (crossFade ? FadingMode.CrossFade : FadingMode.Fade) : FadingMode.None, Time = fadeTime };
            lock (m_Sync)
            {
                m_State.PreviousNextFading = fading;
            }
            Send("previousNextFading", fading);
        }

        public void MusicTagAdded(int tagId)
        {
            UpdateTags(tags => { if (!tags.Active.Contains(tagId)) tags.Active.Add(tagId); });
        }

        public void MusicTagRemoved(int tagId)
        {
            UpdateTags(tags => tags.Active.Remove(tagId));
        }

        public void AllMusicTagsRemoved()
        {
            UpdateTags(tags => tags.Active.Clear());
        }

        public void MusicTagCategoriesCombinationChanged(TagCategoryCombination categoryCombination)
        {
            UpdateTags(tags => tags.Combination = ToApi(categoryCombination));
        }

        public void MusicTagsChanged(ICollection<int> newTags, TagCategoryCombination categoryCombination, int fadeTime)
        {
            UpdateTags(tags =>
            {
                tags.Active = new List<int>(newTags);
                tags.Combination = ToApi(categoryCombination);
                tags.FadeTime = fadeTime;
            });
        }

        public void MusicTagsFadingChanged(int fadeTime, bool fadeOnlyOnChange)
        {
            InformClientOfFading(fadeTime, fadeOnlyOnChange);
        }

        public void VolumeChanged(Ares.Playing.VolumeTarget target, int newValue)
        {
            // the host informs about volume changes (InformClientOfVolume)
        }

        public void AddMessage(Ares.Playing.MessageType messageType, String message)
        {
            if (messageType == Ares.Playing.MessageType.Error)
                ErrorOccurred(-1, message);
        }

        #endregion

        #region State

        internal INetworkClient Client { get { return m_Client; } }

        /// <summary>A copy of the current state, serialized.</summary>
        internal String GetStateJson()
        {
            lock (m_Sync)
            {
                return JsonSerializer.Serialize(m_State, JsonOptions);
            }
        }

        /// <summary>The category of a tag the controller may switch, or -1.</summary>
        internal int GetTagCategory(int tagId)
        {
            lock (m_Sync)
            {
                foreach (var category in m_State.TagCategories)
                    if (category.Tags.Any(t => t.Id == tagId))
                        return category.Id;
            }
            return -1;
        }

        internal bool HasMode(String title)
        {
            lock (m_Sync)
            {
                return m_State.Modes.Any(m => m.Title == title);
            }
        }

        internal bool HasModeElement(int id)
        {
            lock (m_Sync)
            {
                return m_State.Modes.Any(m => m.Elements.Any(e => e.Id == id));
            }
        }

        internal bool HasMusicTitle(int id)
        {
            lock (m_Sync)
            {
                return m_State.MusicList != null && m_State.MusicList.Titles.Any(t => t.Id == id);
            }
        }

        private void SetProject(IProject project)
        {
            if (project == null)
            {
                m_State.Project = null;
                m_State.Modes = new List<ModeInfo>();
                return;
            }
            m_State.Project = new ProjectInfo { Title = project.Title, FileName = System.IO.Path.GetFileName(project.FileName) };
            var modes = new List<ModeInfo>();
            foreach (IMode mode in project.GetModes())
            {
                var modeInfo = new ModeInfo { Title = mode.Title, Key = KeyOrNull(mode.KeyCode), KeyName = KeyNameOrNull(mode.KeyCode) };
                foreach (IModeElement element in mode.GetElements())
                {
                    if (!element.IsVisibleInPlayer)
                        continue;
                    int keyCode = element.Trigger != null && element.Trigger.TriggerType == TriggerType.Key ? ((IKeyTrigger)element.Trigger).KeyCode : 0;
                    modeInfo.Elements.Add(new ElementInfo { Id = element.Id, Title = element.Title, Key = KeyOrNull(keyCode), KeyName = KeyNameOrNull(keyCode) });
                }
                modes.Add(modeInfo);
            }
            m_State.Modes = modes;
        }

        private static int? KeyOrNull(int keyCode)
        {
            return keyCode != 0 ? keyCode : (int?)null;
        }

        private static String KeyNameOrNull(int keyCode)
        {
            return keyCode != 0 ? KeyNames.GetName(keyCode) : null;
        }

        private void UpdateActiveElements(int elementId, bool active)
        {
            List<int> elements;
            lock (m_Sync)
            {
                elements = new List<int>(m_State.ActiveElements);
                if (active && !elements.Contains(elementId))
                    elements.Add(elementId);
                else if (!active && !elements.Remove(elementId))
                    return;
                m_State.ActiveElements = elements;
            }
            Send("activeElements", elements);
        }

        private void UpdateTags(Action<TagState> change)
        {
            TagState tags;
            lock (m_Sync)
            {
                var old = m_State.Tags;
                tags = new TagState { Active = new List<int>(old.Active), Combination = old.Combination, FadeTime = old.FadeTime, FadeOnlyOnChange = old.FadeOnlyOnChange };
                change(tags);
                m_State.Tags = tags;
            }
            Send("tags", tags);
        }

        private static TagCombination ToApi(TagCategoryCombination combination)
        {
            switch (combination)
            {
                case TagCategoryCombination.UseOneTagOfEachCategory:
                    return TagCombination.OneOfEachCategory;
                case TagCategoryCombination.UseAllTags:
                    return TagCombination.All;
                default:
                    return TagCombination.Any;
            }
        }

        internal static TagCategoryCombination FromApi(TagCombination combination)
        {
            switch (combination)
            {
                case TagCombination.OneOfEachCategory:
                    return TagCategoryCombination.UseOneTagOfEachCategory;
                case TagCombination.All:
                    return TagCategoryCombination.UseAllTags;
                default:
                    return TagCategoryCombination.UseAnyTag;
            }
        }

        private static MusicListState BuildMusicList(int musicListId)
        {
            if (musicListId == -1)
                return null;
            var musicList = DataModule.ElementRepository.GetElement(musicListId) as IMusicList;
            if (musicList == null)
                return null;
            var result = new MusicListState { Id = musicListId };
            foreach (IFileElement fileElement in musicList.GetFileElements())
                result.Titles.Add(new TitleInfo { Id = fileElement.Id, Title = fileElement.Title });
            return result;
        }

        private static List<TagCategoryInfo> BuildTagCategories(int languageId, IProject project)
        {
            var result = new List<TagCategoryInfo>();
            try
            {
                var dbRead = Ares.Tags.TagsModule.GetTagsDB().GetReadInterfaceByLanguage(languageId);
                HashSet<int> hiddenCategories = project != null ? project.GetHiddenTagCategories() : new HashSet<int>();
                HashSet<int> hiddenTags = project != null ? project.GetHiddenTags() : new HashSet<int>();
                foreach (var category in dbRead.GetAllCategories())
                {
                    if (hiddenCategories.Contains(category.Id))
                        continue;
                    var categoryInfo = new TagCategoryInfo { Id = category.Id, Name = category.Name };
                    foreach (var tag in dbRead.GetAllTags(category.Id))
                    {
                        if (!hiddenTags.Contains(tag.Id))
                            categoryInfo.Tags.Add(new TagInfo { Id = tag.Id, Name = tag.Name });
                    }
                    result.Add(categoryInfo);
                }
            }
            catch (Ares.Tags.TagsDbException ex)
            {
                Messages.AddMessage(MessageType.Error, String.Format(StringResources.TagsDbError, ex.Message));
            }
            return result;
        }

        #endregion

        #region Server

        /// <summary>Origins of the Android app's web view (Capacitor), which may use the API.</summary>
        private static readonly String[] AppOrigins = { "http://localhost", "https://localhost", "capacitor://localhost" };

        /// <summary>
        /// Whether a web page of another origin may use the API: the Android app, and the origins
        /// in the setting WebAllowedOrigins (e.g. a Foundry VTT server; "*" = any). Read for each
        /// request, so a changed setting applies at once.
        /// </summary>
        internal static bool IsOriginAllowed(String origin)
        {
            if (String.IsNullOrEmpty(origin))
                return false;
            if (AppOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase))
                return true;
            String allowed = Settings.Settings.Instance.WebAllowedOrigins;
            if (String.IsNullOrWhiteSpace(allowed))
                return false;
            foreach (String entry in allowed.Split(new[] { ' ', ',', ';', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (entry == "*" || String.Equals(entry.TrimEnd('/'), origin, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private void StartServer()
        {
            int port = Settings.Settings.Instance.WebTcpPort;
            String webRoot = System.IO.Path.Combine(AppContext.BaseDirectory, WebRootFolder);
            bool hasWebRoot = System.IO.File.Exists(System.IO.Path.Combine(webRoot, "index.html"));
            try
            {
                var options = new WebApplicationOptions
                {
                    ContentRootPath = AppContext.BaseDirectory,
                    WebRootPath = hasWebRoot ? webRoot : null,
                    Args = Array.Empty<String>()
                };
                var builder = WebApplication.CreateSlimBuilder(options);
                builder.Logging.ClearProviders();
                // the server is part of the player: Ctrl+C and SIGTERM end the player, not only the server
                builder.Services.AddSingleton<Microsoft.Extensions.Hosting.IHostLifetime, PassiveLifetime>();
                builder.WebHost.ConfigureKestrel(kestrel => kestrel.ListenAnyIP(port));
                builder.Services.ConfigureHttpJsonOptions(json =>
                {
                    json.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
                });
                // the Android app bundles the web controller and calls the API from its own origin;
                // other pages (Foundry VTT) need their origin in the settings
                builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy =>
                    policy.SetIsOriginAllowed(IsOriginAllowed).AllowAnyHeader().AllowAnyMethod()));
                builder.Services.AddOpenApi(openApi => openApi.AddDocumentTransformer((document, context, cancellationToken) =>
                {
                    document.Info.Title = "Ares Player Web API";
                    document.Info.Version = Version;
                    return Task.CompletedTask;
                }));
                var app = builder.Build();
                // the server logs nothing itself: report failed requests as player messages
                app.Use(async (context, next) =>
                {
                    try
                    {
                        await next(context);
                    }
                    catch (Exception e) when (e is not OperationCanceledException)
                    {
                        Messages.AddMessage(MessageType.Error, context.Request.Method + " " + context.Request.Path + ": " + e.Message);
                        Messages.AddMessage(MessageType.Debug, e.ToString());
                        throw;
                    }
                });
                // Chrome's Private Network Access asked public pages' preflights for this header
                app.Use(async (context, next) =>
                {
                    var request = context.Request;
                    if (HttpMethods.IsOptions(request.Method) && request.Headers.ContainsKey("Access-Control-Request-Private-Network")
                        && IsOriginAllowed(request.Headers.Origin))
                    {
                        context.Response.Headers["Access-Control-Allow-Private-Network"] = "true";
                    }
                    await next(context);
                });
                app.UseCors();

                if (hasWebRoot)
                {
                    app.UseDefaultFiles();
                    app.UseStaticFiles(new StaticFileOptions
                    {
                        OnPrepareResponse = context =>
                        {
                            // Vite puts a hash into the asset names; index.html must be fetched again
                            // after an update, or browsers keep asking for assets that are gone
                            bool hashed = context.Context.Request.Path.StartsWithSegments("/assets");
                            context.Context.Response.Headers.CacheControl = hashed ? "public, max-age=31536000, immutable" : "no-cache";
                        }
                    });
                }
                else
                {
                    app.MapGet("/", () => Results.Content(StringResources.WebControllerMissing, "text/plain; charset=utf-8")).ExcludeFromDescription();
                }
                app.MapOpenApi();
                var stopSource = new CancellationTokenSource();
                WebApi.Map(app, this, stopSource.Token);
                // ASP.NET Core awaits without ConfigureAwait(false): wait on the thread pool,
                // or a GUI caller's synchronization context deadlocks
                Task.Run(() => app.StartAsync()).GetAwaiter().GetResult();
                lock (m_Sync)
                {
                    m_App = app;
                    m_StopSource = stopSource;
                }
                Messages.AddMessage(MessageType.Info, String.Format(StringResources.WebServerStarted, GetControllerUrl()));
                m_Announcer = new ServiceAnnouncer();
                m_Announcer.Start(Dns.GetHostName(), port, Version);
                // fill the state for requests that come before any event stream
                Task.Run(() =>
                {
                    try
                    {
                        m_Client.StateRequested();
                    }
                    catch (Exception e)
                    {
                        Messages.AddMessage(MessageType.Warning, e.Message);
                    }
                });
            }
            catch (Exception e)
            {
                Messages.AddMessage(MessageType.Error, StringResources.WebServerError + e.Message);
            }
        }

        private void StopServer()
        {
            WebApplication app;
            CancellationTokenSource stopSource;
            lock (m_Sync)
            {
                app = m_App;
                stopSource = m_StopSource;
                m_App = null;
                m_StopSource = null;
            }
            if (m_Announcer != null)
            {
                m_Announcer.Dispose();
                m_Announcer = null;
            }
            if (app == null)
                return;
            stopSource.Cancel();
            try
            {
                // on the thread pool, see StartServer; never wait long, the caller may be the UI thread
                Task stop = Task.Run(async () =>
                {
                    using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2)))
                    {
                        await app.StopAsync(timeout.Token).ConfigureAwait(false);
                    }
                    await app.DisposeAsync().ConfigureAwait(false);
                });
                stop.Wait(TimeSpan.FromSeconds(5));
            }
            catch (AggregateException e)
            {
                Messages.AddMessage(MessageType.Warning, e.InnerException?.Message ?? e.Message);
            }
            stopSource.Dispose();
        }

        #endregion

        /// <summary>
        /// Host lifetime that leaves the console signals alone (the default one would catch them).
        /// </summary>
        private sealed class PassiveLifetime : Microsoft.Extensions.Hosting.IHostLifetime
        {
            public Task WaitForStartAsync(CancellationToken cancellationToken) { return Task.CompletedTask; }
            public Task StopAsync(CancellationToken cancellationToken) { return Task.CompletedTask; }
        }

        #region Events

        /// <summary>One connection to /api/events.</summary>
        internal sealed class EventClient
        {
            public EventClient(String address)
            {
                Address = address;
            }

            public String Address { get; }

            public Channel<System.Net.ServerSentEvents.SseItem<String>> Events { get; } =
                Channel.CreateBounded<System.Net.ServerSentEvents.SseItem<String>>(new BoundedChannelOptions(500) { FullMode = BoundedChannelFullMode.DropOldest });

            private readonly CancellationTokenSource m_Close = new CancellationTokenSource();

            public CancellationToken Closed { get { return m_Close.Token; } }

            public void Close()
            {
                try { m_Close.Cancel(); } catch (ObjectDisposedException) { }
            }
        }

        internal async IAsyncEnumerable<System.Net.ServerSentEvents.SseItem<String>> Subscribe(HttpContext context, CancellationToken serverStopping,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var client = new EventClient(context.Connection.RemoteIpAddress?.ToString() ?? "?");
            using var cancel = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, context.RequestAborted, serverStopping, client.Closed);
            lock (m_Sync)
            {
                m_EventClients.Add(client);
            }
            // let the host update the status display and send everything
            NotifyClientsChanged();
            try
            {
                yield return new System.Net.ServerSentEvents.SseItem<String>(GetStateJson(), "state");
                // a read that is still pending after a ping is awaited again, not started anew
                Task<System.Net.ServerSentEvents.SseItem<String>> read = null;
                while (true)
                {
                    System.Net.ServerSentEvents.SseItem<String> item;
                    try
                    {
                        read ??= client.Events.Reader.ReadAsync(cancel.Token).AsTask();
                        var finished = await Task.WhenAny(read, Task.Delay(TimeSpan.FromSeconds(20), cancel.Token)).ConfigureAwait(false);
                        if (finished == read)
                        {
                            item = await read.ConfigureAwait(false);
                            read = null;
                        }
                        else
                        {
                            await finished.ConfigureAwait(false); // throws when cancelled
                            item = new System.Net.ServerSentEvents.SseItem<String>("{}", "ping");
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        yield break;
                    }
                    yield return item;
                }
            }
            finally
            {
                lock (m_Sync)
                {
                    m_EventClients.Remove(client);
                }
                NotifyClientsChanged();
            }
        }

        private void NotifyClientsChanged()
        {
            // not on the request's thread: the host may wait for its UI thread,
            // which in turn may be shutting the server down
            Task.Run(() =>
            {
                try
                {
                    m_Client.ClientDataChanged(false);
                }
                catch (Exception e)
                {
                    Messages.AddMessage(MessageType.Warning, e.Message);
                }
            });
        }

        private void SendState()
        {
            String json = GetStateJson();
            Broadcast(new System.Net.ServerSentEvents.SseItem<String>(json, "state"));
        }

        private void Send(String eventType, Object data)
        {
            String json = JsonSerializer.Serialize(data, data != null ? data.GetType() : typeof(Object), JsonOptions);
            Broadcast(new System.Net.ServerSentEvents.SseItem<String>(json, eventType));
        }

        private void Broadcast(System.Net.ServerSentEvents.SseItem<String> item)
        {
            lock (m_Sync)
            {
                foreach (var client in m_EventClients)
                    client.Events.Writer.TryWrite(item);
            }
        }

        #endregion
    }
}
