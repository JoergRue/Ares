/*
 Copyright (c) 2026  [Norbert Langermann]
 Ares is (c) Joerg Ruedenauer, tests added by Norbert Langermann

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
using System.IO;
using Ares.Editor.Actions;
using Ares.Tags;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Actions
{
    /// <summary>
    /// Works on a fresh tags database in a temp directory, never on the user's one.
    /// </summary>
    [TestClass]
    public class ChangeFileTagsActionTests
    {
        private const String FileWithTag = "Music/X.mp3";
        private const String FileWithoutTag = "Music/Y.mp3";

        private String m_TempDir;
        private int m_LanguageId;
        private int m_TagId;

        [TestInitialize]
        public void SetUp()
        {
            Ares.Editor.Actions.Actions.Instance.Clear();
            m_TempDir = Path.Combine(Path.GetTempPath(), "AresTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_TempDir);
            ITagsDB db = TagsModule.GetTagsDB();
            db.FilesInterface.OpenOrCreateDatabase(Path.Combine(m_TempDir, "Test.sqlite"));
            m_LanguageId = db.TranslationsInterface.GetIdOfLanguage("en");
            m_TagId = CreateTagOnFile("Tag", FileWithTag);
        }

        private int CreateTagOnFile(String tagName, String file)
        {
            ITagsDB db = TagsModule.GetTagsDB();
            ITagsDBWriteByLanguage write = db.GetWriteInterfaceByLanguage(m_LanguageId);
            int tagId = write.AddTag(write.AddCategory("Category " + tagName), tagName);
            db.WriteInterface.AddFileTags(new List<String> { file }, new List<IList<int>> { new List<int> { tagId } });
            return tagId;
        }

        [TestCleanup]
        public void TearDown()
        {
            Ares.Editor.Actions.Actions.Instance.Clear();
            TagsModule.GetTagsDB().FilesInterface.CloseDatabase();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            Directory.Delete(m_TempDir, true);
        }

        [TestMethod]
        public void Undo_AddedTagOneFileAlreadyHad_KeepsTagOnThatFile()
        {
            ChangeTags(added: new HashSet<int> { m_TagId }, removed: new HashSet<int>());

            Ares.Editor.Actions.Actions.Instance.Undo(null);

            AssertFilesWithTag(FileWithTag);
        }

        [TestMethod]
        public void Undo_RemovedTagOneFileDidNotHave_DoesNotAddTagToThatFile()
        {
            ChangeTags(added: new HashSet<int>(), removed: new HashSet<int> { m_TagId });

            Ares.Editor.Actions.Actions.Instance.Undo(null);

            AssertFilesWithTag(FileWithTag);
        }

        [TestMethod]
        public void Redo_AfterUndoOfAddedTag_TagsAllFilesAgain()
        {
            ChangeTags(added: new HashSet<int> { m_TagId }, removed: new HashSet<int>());

            Ares.Editor.Actions.Actions.Instance.Undo(null);
            Ares.Editor.Actions.Actions.Instance.Redo(null);

            AssertFilesWithTag(FileWithTag, FileWithoutTag);
        }

        [TestMethod]
        public void Undo_AddedAndRemovedTagInOneAction_RestoresBothPerFile()
        {
            int otherTagId = CreateTagOnFile("Other", FileWithoutTag);
            ChangeTags(added: new HashSet<int> { m_TagId }, removed: new HashSet<int> { otherTagId });

            Ares.Editor.Actions.Actions.Instance.Undo(null);

            AssertFilesWithTag(m_TagId, FileWithTag);
            AssertFilesWithTag(otherTagId, FileWithoutTag);
        }

        [TestMethod]
        public void Undo_AddedTagFileHadOtherTagsButNotThisOne_RemovesOnlyThisTag()
        {
            int otherTagId = CreateTagOnFile("Other", FileWithoutTag);
            ChangeTags(added: new HashSet<int> { m_TagId }, removed: new HashSet<int>());

            Ares.Editor.Actions.Actions.Instance.Undo(null);

            AssertFilesWithTag(m_TagId, FileWithTag);
            AssertFilesWithTag(otherTagId, FileWithoutTag);
        }

        private void ChangeTags(HashSet<int> added, HashSet<int> removed)
        {
            List<String> files = new List<String> { FileWithTag, FileWithoutTag };
            Ares.Editor.Actions.Actions.Instance.AddNew(new ChangeFileTagsAction(files, added, removed, m_LanguageId), null);
        }

        private void AssertFilesWithTag(params String[] expectedFiles)
        {
            AssertFilesWithTag(m_TagId, expectedFiles);
        }

        private static void AssertFilesWithTag(int tagId, params String[] expectedFiles)
        {
            IList<String> actualFiles = TagsModule.GetTagsDB().ReadInterface.GetAllFilesWithAllTags(new HashSet<int> { tagId });
            CollectionAssert.AreEquivalent(expectedFiles, new List<String>(actualFiles),
                "Files with tag " + tagId + ": [" + String.Join(", ", actualFiles) + "]");
        }
    }
}
