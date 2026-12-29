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
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Ares.CommonGUI
{
    public abstract class ProgressMonitorBase : Ares.ModelInfo.IProgressMonitor
    {
        private System.Timers.Timer timer;
        private bool closed;
        private bool started;
        private bool shown;
        private ProgressDialog dialog;
        private Avalonia.Controls.Window parent;
        private double m_Progress;

        private const int DELAY = 500;

        protected Object syncObject = new object();

        /// <summary>
        /// Must be created on the GUI thread. The progress dialog opens only if the
        /// operation takes longer than half a second.
        /// </summary>
        protected ProgressMonitorBase(Avalonia.Controls.Window parent, String text)
        {
            dialog = new ProgressDialog(text);
            dialog.Title = text;
            closed = false;
            this.parent = parent;
            timer = new System.Timers.Timer(DELAY);
            timer.AutoReset = false;
            timer.Elapsed += new System.Timers.ElapsedEventHandler(timer_Elapsed);
            m_Progress = 0.0;
        }

        private void Start()
        {
            // progress may stay at 0 for several reports; start the timer only once,
            // otherwise it fires again and shows the already visible dialog a second time
            if (started)
                return;
            started = true;
            Ui.InvokeOrPost(() =>
            {
                lock (syncObject)
                {
                    // the operation may have finished before the posted progress arrives
                    if (!closed)
                        timer.Start();
                }
            });
        }

        private void timer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            lock (syncObject)
            {
                if (closed)
                    return;
            }
            Ui.Post(() => OpenDialog());
        }

        private async void OpenDialog()
        {
            lock (syncObject)
            {
                if (closed || shown)
                    return;
                shown = true;
            }
            await dialog.ShowModal(parent);
            DialogClosed();
        }

        private void DialogClosed()
        {
            lock (syncObject)
            {
                if (!closed)
                    DoCancel();
            }
        }

        protected abstract void DoCancel();

        public abstract bool Canceled { get; }

        public void Close()
        {
            lock (syncObject)
            {
                closed = true;
                if (timer.Enabled)
                {
                    timer.Stop();
                }
            }
            Ui.InvokeOrPost(() => DoClose());
        }

        private void DoClose()
        {
            if (dialog != null && dialog.IsVisible)
            {
                dialog.Close();
            }
            timer.Dispose();
        }

        public void IncreaseProgress(double percent)
        {
            Ui.InvokeOrPost(() =>
            {
                if (!started)
                    Start();
                m_Progress += percent;
                dialog.SetProgress((int)m_Progress);
            });
        }

        public void IncreaseProgress(double percent, String text)
        {
            Ui.InvokeOrPost(() =>
            {
                if (!started)
                    Start();
                m_Progress += percent;
                dialog.SetProgress((int)m_Progress, text);
            });
        }

        public void SetProgress(int percent, String text)
        {
            Ui.InvokeOrPost(() =>
            {
                if (!started)
                    Start();
                m_Progress = percent;
                dialog.SetProgress(percent, text);
            });
        }

        public void SetIndeterminate(String text)
        {
            Ui.InvokeOrPost(() =>
            {
                if (!started)
                    Start();
                m_Progress = 0.1;
                dialog.SetIndeterminate(text);
            });
        }
    }

    public class ProgressMonitor : ProgressMonitorBase
    {
        private bool canceled;

        public ProgressMonitor(Avalonia.Controls.Window parent, String text)
            : base(parent, text)
        {
            canceled = false;
        }

        protected override void DoCancel()
        {
            canceled = true;
        }

        public override bool Canceled
        {
            get
            {
                lock (syncObject)
                {
                    return canceled;
                }
            }
        }
    }

}
