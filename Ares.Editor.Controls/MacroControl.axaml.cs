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
using Avalonia.Controls;
using Avalonia.Interactivity;
using Ares.Data;
using Ares.ModelInfo;

namespace Ares.Editor.Controls
{
    public partial class MacroControl : ContainerControl
    {
        public MacroControl()
        {
            InitializeComponent();
            AttachGridEvents();
            addButton.Click += (s, e) => AddButtonClick?.Invoke(this, e);
            upButton.Click += (s, e) => MoveSelection(-1);
            downButton.Click += (s, e) => MoveSelection(1);
            editButton.Click += editButton_Click;
            deleteButton.Click += (s, e) => RemoveSelectedRows();
        }

        public void SetContainer(IMacro container, IProject project)
        {
            m_Container = container;
            ContainerSet(project);
            OnSelectionChanged();
        }

        protected override void FillRow(ContainerRow row, IContainerElement element)
        {
            IMacroCommand c = (IMacroCommand)element.InnerElement;
            row.Title = c.DisplayDescription(m_Project);
            row.Condition = c.Condition.DisplayDescription(m_Project);
        }

        protected override void ChangeElementDataInGrid(int elementID, int row)
        {
            IMacroCommand c = (IMacroCommand)m_Container.GetElements()[row].InnerElement;
            Rows[row].Title = c.DisplayDescription(m_Project);
            Rows[row].Condition = c.Condition.DisplayDescription(m_Project);
        }

        protected override IEnumerable<int> GetInterestingElementIds(IContainerElement element)
        {
            IMacroCommand c = element.InnerElement as IMacroCommand;
            yield return c.Id;
            if (c.Condition != null)
                yield return c.Condition.ConditionalId;
            IWaitConditionCommand wc = c as IWaitConditionCommand;
            if (wc != null && wc.AwaitedCondition != null)
                yield return wc.AwaitedCondition.ConditionalId;
            IStartCommand sc = c as IStartCommand;
            if (sc != null)
                yield return sc.StartedElementId;
            IStopCommand sc2 = c as IStopCommand;
            if (sc2 != null)
                yield return sc2.StoppedElementId;
        }

        protected override DataGrid Grid
        {
            get
            {
                return elementsGrid;
            }
        }

        protected override IGeneralElementContainer ElementsContainer
        {
            get
            {
                return m_Container;
            }
        }

        private IMacro m_Container;

        private void MoveSelection(int offset)
        {
            List<int> indices = SelectedRows.Select(r => r.Index).ToList();
            if (indices.Count == 0)
                return;
            Actions.Actions.Instance.AddNew(new Actions.ReorderElementsAction<IMacroElement>(m_Container, indices, offset), m_Project);
            // note: the action modified the list
            SelectRows(indices);
        }

        protected override void OnSelectionChanged()
        {
            var selected = SelectedRows;
            upButton.IsEnabled = Rows.Count > 0 && selected.Count > 0 && selected[0].Index != 0;
            downButton.IsEnabled = Rows.Count > 0 && selected.Count > 0 && selected[selected.Count - 1].Index != Rows.Count - 1;
            deleteButton.IsEnabled = selected.Count > 0;
            editButton.IsEnabled = selected.Count == 1;
        }

        public void EnableStopButton(bool enable)
        {
        }

        // The macro editor subscribes to these; the control has no play/stop buttons (as before).
#pragma warning disable CS0067
        public event EventHandler<EventArgs> PlayButtonClick;
        public event EventHandler<EventArgs> StopButtonClick;
#pragma warning restore CS0067
        public event EventHandler<EventArgs> AddButtonClick;

        private void editButton_Click(object sender, RoutedEventArgs e)
        {
            var selected = SelectedRows;
            if (selected.Count == 1)
            {
                FireElementDoubleClick(m_Container.GetElements()[selected[0].Index]);
            }
        }
    }

    public static class MacroDisplay
    {
        public static String DisplayDescription(this IMacroCommand command, IProject project)
        {
            switch (command.CommandType)
            {
                case MacroCommandType.StartElement:
                    return String.Format(StringResources.StartCommand, GetElementDisplayName(((IStartCommand)command).StartedElement, project));
                case MacroCommandType.StopElement:
                    return String.Format(StringResources.StopCommand, GetElementDisplayName(((IStopCommand)command).StoppedElement, project));
                case MacroCommandType.WaitTime:
                    return String.Format(StringResources.WaitTimeCommand, ((IWaitTimeCommand)command).TimeInMillis.ToString(System.Globalization.CultureInfo.CurrentUICulture));
                case MacroCommandType.WaitCondition:
                    {
                        IWaitConditionCommand wcc = (IWaitConditionCommand)command;
                        switch (wcc.AwaitedCondition.ConditionType)
                        {
                            case MacroConditionType.ElementNotRunning:
                                return String.Format(StringResources.WaitElementNotRunningCommand, GetElementDisplayName(wcc.AwaitedCondition.Conditional, project));
                            case MacroConditionType.ElementRunning:
                                return String.Format(StringResources.WaitElementRunningCommand, GetElementDisplayName(wcc.AwaitedCondition.Conditional, project));
                            default:
                                return StringResources.NoCondition;
                        }
                    }
                case MacroCommandType.AddTag:
                    return String.Format(StringResources.AddTagCommand, GetTagName(((ITagCommand)command).TagId, project));
                case MacroCommandType.RemoveTag:
                    return String.Format(StringResources.RemoveTagCommand, GetTagName(((ITagCommand)command).TagId, project));
                case MacroCommandType.RemoveAllTags:
                    return StringResources.RemoveAllTagsCommand;
                default:
                    return String.Empty;
            }
        }

        public static String DisplayDescription(this IMacroCondition condition, IProject project)
        {
            switch (condition.ConditionType)
            {
                case MacroConditionType.ElementRunning:
                    return String.Format(StringResources.ElementRunningCondition, GetElementDisplayName(condition.Conditional, project));
                case MacroConditionType.ElementNotRunning:
                    return String.Format(StringResources.ElementNotRunningCondition, GetElementDisplayName(condition.Conditional, project));
                default:
                    return StringResources.NoCondition;
            }
        }

        private static String GetElementDisplayName(IModeElement modeElement, IProject project)
        {
            if (modeElement == null)
            {
                return StringResources.InvalidModeElement;
            }
            IMode mode = FindMode(modeElement, project);
            return String.Format(StringResources.ModeElementDisplay, mode != null ? mode.Title : StringResources.InvalidModeElement, modeElement.Title);
        }

        private static String GetTagName(int tagId, IProject project)
        {
            try
            {
                int languageId = project.TagLanguageId;
                if (languageId == -1)
                {
                    languageId = Ares.Tags.TagsModule.GetTagsDB().TranslationsInterface.GetIdOfCurrentUILanguage();
                }
                List<int> tagIds = new List<int>();
                tagIds.Add(tagId);
                var tagInfos = Ares.Tags.TagsModule.GetTagsDB().GetReadInterfaceByLanguage(languageId).GetTagInfos(tagIds);
                if (tagInfos.Count == 0)
                    return StringResources.InvalidModeElement;
                else
                    return tagInfos[0].Name;
            }
            catch (Ares.Tags.TagsDbException /*ex*/)
            {
                return StringResources.InvalidModeElement;
            }
        }

        private static IMode FindMode(IModeElement modeElement, IProject project)
        {
            foreach (IMode mode in project.GetModes())
            {
                foreach (IModeElement element in mode.GetElements())
                {
                    if (element == modeElement)
                        return mode;
                }
            }
            return null;
        }
    }
}
