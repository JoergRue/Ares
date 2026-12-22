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
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Ares.Ipc
{
    /// <summary>
    /// A named channel between Ares processes of the same user on the same machine.
    /// One process owns the channel (<see cref="TryCreate"/>) and answers requests;
    /// others send requests with <see cref="Send"/>. Uses named pipes, which .NET maps
    /// to Unix domain sockets on Linux and macOS.
    /// A request is a command and a text payload; the answer is a text (empty if none).
    /// </summary>
    public sealed class IpcChannel : IDisposable
    {
        private readonly String m_PipeName;
        private readonly FileStream m_Lock;
        private readonly Func<String, String, String> m_Handler;
        private readonly CancellationTokenSource m_Cancel = new CancellationTokenSource();
        private readonly Task m_ServerTask;

        /// <summary>
        /// Creates the channel if no other process owns it. Returns null otherwise.
        /// The handler gets command and payload and returns the answer; it is called
        /// on a background thread.
        /// </summary>
        public static IpcChannel TryCreate(String channelName, Func<String, String, String> handler)
        {
            FileStream lockFile;
            try
            {
                Directory.CreateDirectory(LockDirectory);
                // FileShare.None is an exclusive lock on all platforms (flock on Unix),
                // released automatically if the process dies.
                lockFile = new FileStream(Path.Combine(LockDirectory, channelName + ".lock"),
                    FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
            return new IpcChannel(channelName, lockFile, handler);
        }

        /// <summary>
        /// Sends a request to the owner of the channel. Returns its answer, or null if
        /// no process owns the channel or it didn't answer in time.
        /// </summary>
        public static String Send(String channelName, String command, String payload, int timeoutMs = 1000)
        {
            try
            {
                using (var client = new NamedPipeClientStream(".", PipeName(channelName), PipeDirection.InOut, PipeOptions.None))
                {
                    client.Connect(timeoutMs);
                    var writer = new StreamWriter(client, new UTF8Encoding(false)) { AutoFlush = true };
                    var reader = new StreamReader(client, new UTF8Encoding(false));
                    writer.WriteLine(command);
                    writer.WriteLine(Encode(payload));
                    Task<String> answer = reader.ReadLineAsync();
                    if (!answer.Wait(timeoutMs))
                        return null;
                    return answer.Result == null ? null : Decode(answer.Result);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is TimeoutException || ex is UnauthorizedAccessException || ex is AggregateException)
            {
                return null;
            }
        }

        private IpcChannel(String channelName, FileStream lockFile, Func<String, String, String> handler)
        {
            m_PipeName = PipeName(channelName);
            m_Lock = lockFile;
            m_Handler = handler;
            if (!OperatingSystem.IsWindows())
            {
                // a socket file left behind by a crashed owner would block the new server
                try
                {
                    File.Delete(Path.Combine(Path.GetTempPath(), "CoreFxPipe_" + m_PipeName));
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
            m_ServerTask = Task.Run(() => ServeAsync(m_Cancel.Token));
        }

        private async Task ServeAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    using (var server = new NamedPipeServerStream(m_PipeName, PipeDirection.InOut,
                        NamedPipeServerStream.MaxAllowedServerInstances, PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly))
                    {
                        await server.WaitForConnectionAsync(token).ConfigureAwait(false);
                        var reader = new StreamReader(server, new UTF8Encoding(false));
                        var writer = new StreamWriter(server, new UTF8Encoding(false)) { AutoFlush = true };
                        String command = await reader.ReadLineAsync(token).ConfigureAwait(false);
                        String payload = await reader.ReadLineAsync(token).ConfigureAwait(false);
                        if (command == null)
                            continue;
                        String answer;
                        try
                        {
                            answer = m_Handler(command, Decode(payload ?? String.Empty)) ?? String.Empty;
                        }
                        catch (Exception)
                        {
                            answer = String.Empty;
                        }
                        await writer.WriteLineAsync(Encode(answer)).ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (IOException)
                {
                    // client went away; wait for the next one
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
            }
        }

        private static String LockDirectory
        {
            get
            {
                String runtimeDir = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");
                String baseDir = !String.IsNullOrEmpty(runtimeDir) ? runtimeDir : Path.GetTempPath();
                return Path.Combine(baseDir, "Ares-" + SafeUserName);
            }
        }

        private static String PipeName(String channelName)
        {
            return "Ares." + SafeUserName + "." + channelName;
        }

        private static String SafeUserName
        {
            get
            {
                var sb = new StringBuilder();
                foreach (char c in Environment.UserName)
                    sb.Append(Char.IsLetterOrDigit(c) ? c : '_');
                return sb.ToString();
            }
        }

        // payloads may contain line breaks: send them base64-encoded on one line
        private static String Encode(String text)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(text ?? String.Empty));
        }

        private static String Decode(String line)
        {
            try
            {
                return Encoding.UTF8.GetString(Convert.FromBase64String(line));
            }
            catch (FormatException)
            {
                return String.Empty;
            }
        }

        public void Dispose()
        {
            m_Cancel.Cancel();
            try
            {
                m_ServerTask.Wait(1000);
            }
            catch (AggregateException)
            {
            }
            m_Lock.Dispose();
            m_Cancel.Dispose();
        }
    }
}
