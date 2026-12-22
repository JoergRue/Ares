/*
 Copyright (c) 2015 [Joerg Ruedenauer]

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

namespace Ares.Ipc
{
    /// <summary>
    /// Assures that only one instance of an application is active.
    /// Can tell that application instance to load a new project.
    /// Works through an <see cref="IpcChannel"/> named after the application.
    /// </summary>
    public class ApplicationInstance : IDisposable
    {
        private const String ChannelPrefix = "App.";
        private const String InfoCommand = "INFO";
        private const String ActivateCommand = "ACTIVATE";
        private const String OpenCommand = "OPEN";

        #region Public Static Interface

        /// <summary>
        /// For use in the own application. If an object is returned, it
        /// serves as a handle which must be disposed once the application
        /// is closed.
        /// If no object (null) is returned, another instance was already
        /// active and has been activated.
        /// </summary>
        /// <param name="appName">Identifier for the application</param>
        /// <returns>Single object for the application</returns>
        public static ApplicationInstance CreateOrActivate(String appName)
        {
            return CreateOrActivate(appName, null);
        }

        /// <summary>
        /// For use in the own application. If an object is returned, it
        /// serves as a handle which must be disposed once the application
        /// is closed.
        /// If no object (null) is returned, another instance was already
        /// active and has been activated, and was asked to open the project.
        /// </summary>
        /// <param name="appName">Identifier for the application</param>
        /// <param name="projectPath">Path to a project file, or null</param>
        /// <returns>Single object for the application</returns>
        public static ApplicationInstance CreateOrActivate(String appName, String projectPath)
        {
            // The other instance may just be starting (owns the channel but doesn't answer
            // yet) or just be closing (answers no more but still owns it): retry for a while.
            for (int attempt = 0; attempt < 100; ++attempt)
            {
                ApplicationInstance instance = new ApplicationInstance(appName);
                if (instance.m_Channel != null)
                    return instance;
                String projectName = String.IsNullOrEmpty(projectPath) ? null : System.IO.Path.GetFileName(projectPath);
                if (Activate(appName, projectName, projectPath))
                    return null;
                System.Threading.Thread.Sleep(50);
            }
            throw new ApplicationAlreadyStartedException();
        }

        /// <summary>
        /// For use in other applications. Starts the specified application if necessary,
        /// else activates it. Tells the application that a project shall be loaded.
        /// </summary>
        /// <param name="appName">Identifier for the application</param>
        /// <param name="appPath">Path to the executable</param>
        /// <param name="projectName">Name of the project</param>
        /// <param name="projectPath">Path to a project file</param>
        public static void CreateOrActivate(String appName, String appPath, String projectName, String projectPath)
        {
            if (!Activate(appName, projectName, projectPath))
            {
                var startInfo = new System.Diagnostics.ProcessStartInfo(appPath);
                if (!String.IsNullOrEmpty(projectPath))
                    startInfo.ArgumentList.Add(projectPath);
                System.Diagnostics.Process.Start(startInfo);
            }
        }

        #endregion

        #region Sending to other process

        /// <summary>
        /// Tries to activate the other process and to let it load the project
        /// (if a project is given and it hasn't loaded it already).
        /// </summary>
        private static bool Activate(String appName, String projectName, String projectPath)
        {
            String channel = ChannelPrefix + appName;
            String loadedProject = IpcChannel.Send(channel, InfoCommand, String.Empty);
            if (loadedProject == null)
                return false;
            if (loadedProject != projectPath && !String.IsNullOrEmpty(projectName) && !String.IsNullOrEmpty(projectPath))
            {
                return IpcChannel.Send(channel, OpenCommand, projectName + "\n" + projectPath) != null;
            }
            return IpcChannel.Send(channel, ActivateCommand, String.Empty) != null;
        }

        #endregion

        #region Own instance

        private readonly IpcChannel m_Channel;
        private volatile String m_LoadedProject = String.Empty;

        private ApplicationInstance(String appName)
        {
            m_Channel = IpcChannel.TryCreate(ChannelPrefix + appName, HandleRequest);
        }

        /// <summary>
        /// Sets the currently loaded project
        /// </summary>
        public bool SetLoadedProject(String project)
        {
            if (m_Disposed)
                throw new ObjectDisposedException("ApplicationInstance");
            m_LoadedProject = project ?? String.Empty;
            return true;
        }

        /// <summary>
        /// Called (on a background thread) when another instance asks this one to load a
        /// project. Parameters: project name, project path.
        /// </summary>
        public Action<String, String> ProjectOpenAction { get; set; }

        /// <summary>
        /// Called (on a background thread) when another instance asks this one to come
        /// to the foreground; also after <see cref="ProjectOpenAction"/>.
        /// </summary>
        public Action ActivateAction { get; set; }

        private String HandleRequest(String command, String payload)
        {
            switch (command)
            {
                case InfoCommand:
                    return m_LoadedProject;
                case OpenCommand:
                    {
                        String[] parts = payload.Split('\n');
                        if (parts.Length == 2 && ProjectOpenAction != null && !String.IsNullOrEmpty(parts[0]) && !String.IsNullOrEmpty(parts[1]))
                        {
                            ProjectOpenAction(parts[0], parts[1]);
                        }
                        ActivateAction?.Invoke();
                        return "OK";
                    }
                case ActivateCommand:
                    ActivateAction?.Invoke();
                    return "OK";
                default:
                    return String.Empty;
            }
        }

        #endregion

        #region Dispose

        private bool m_Disposed = false;

        public void Dispose()
        {
            if (!m_Disposed)
            {
                m_Channel?.Dispose();
                m_Disposed = true;
            }
        }

        #endregion

    }

    /// <summary>
    /// Exception which can be used by clients to indicate that they will not start
    /// due to another instance already existing.
    /// </summary>
    public class ApplicationAlreadyStartedException : System.Exception
    {
    }
}
