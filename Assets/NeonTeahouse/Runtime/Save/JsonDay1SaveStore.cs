using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using NeonTeahouse.Flow;
using UnityEngine;

namespace NeonTeahouse.Save
{
    public class JsonDay1SaveStore : IDay1SaveStore
    {
        private readonly string path;
        private readonly string campaignPath;
        private readonly int saveSchemaVersion;

        /// <param name="path">Where the JSON snapshot is written.</param>
        /// <param name="saveSchemaVersion">
        /// The number the content file declares (Data/day1.json saveSchemaVersion),
        /// mirroring STORY.saveSchemaVersion on the web. The store must not invent its
        /// own: bumping the declaration is what makes an old save incompatible.
        /// </param>
        public JsonDay1SaveStore(string path, int saveSchemaVersion)
            : this(path, saveSchemaVersion, null)
        {
        }

        /// <param name="campaignPath">
        /// The campaign slot, or null for callers that only ever have one file. It is a second
        /// write target and never a read target from here: choosing which slot to read is
        /// Day1SaveSlots.Resolve's job, done once at boot, so a session cannot straddle two files
        /// because a file appeared mid-play.
        /// </param>
        public JsonDay1SaveStore(string path, int saveSchemaVersion, string campaignPath)
        {
            this.path = path ?? throw new ArgumentNullException(nameof(path));
            this.campaignPath = campaignPath;
            this.saveSchemaVersion = saveSchemaVersion;
        }

        public void Save(Day1Snapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            var tempPath = path + ".tmp";
            var json = JsonUtility.ToJson(snapshot);
            try
            {
                File.WriteAllText(tempPath, json, new UTF8Encoding(false));
                CommitTemporaryFile(tempPath, path, File.Exists(path));

                // The migration leg, and it is a copy: a snapshot that says a night has been
                // committed is also a snapshot the campaign file should own. What spec 3.2
                // protects here is that the old slot stays readable, not that the bytes it held
                // before this Save survive - on the commit night the primary write above has
                // already replaced them, this store being the one handed the legacy path. The
                // same bytes go to both, so the two files cannot disagree about the night just
                // finished. One file needs no copy to itself: once the boot has resolved the
                // campaign slot, path and campaignPath are the same name, and a second leg would
                // write that name twice under one temp path and have both catch blocks clear it.
                if (campaignPath != null &&
                    !string.Equals(campaignPath, path, StringComparison.Ordinal) &&
                    snapshot.CampaignSchema >= Day1SaveSlots.CampaignSchemaVersion)
                {
                    var campaignTemp = campaignPath + ".tmp";
                    try
                    {
                        File.WriteAllText(campaignTemp, json, new UTF8Encoding(false));
                        CommitTemporaryFile(
                            campaignTemp,
                            campaignPath,
                            File.Exists(campaignPath));
                    }
                    catch
                    {
                        if (File.Exists(campaignTemp))
                        {
                            try
                            {
                                File.Delete(campaignTemp);
                            }
                            catch
                            {
                                // Best effort, same as the primary slot's cleanup above.
                            }
                        }

                        throw;
                    }
                }
            }
            catch
            {
                if (File.Exists(tempPath))
                {
                    try
                    {
                        File.Delete(tempPath);
                    }
                    catch
                    {
                        // Preserve the original failure; best-effort cleanup only.
                    }
                }

                throw;
            }
        }

        protected virtual void CommitTemporaryFile(
            string tempPath,
            string targetPath,
            bool targetExists)
        {
            if (targetExists)
            {
                // Windows indexers/virus scanners can briefly deny replacement after a read.
                // Retain the atomic operation and the original file; never delete-then-move.
                for (var attempt = 0; ; attempt++)
                {
                    try
                    {
                        ReplaceExistingFile(tempPath, targetPath);
                        return;
                    }
                    catch (IOException) when (attempt < 3 && File.Exists(tempPath))
                    {
                        System.Threading.Thread.Sleep(20 << attempt);
                    }
                }
            }
            else
            {
                File.Move(tempPath, targetPath);
            }
        }

        protected virtual void ReplaceExistingFile(string tempPath, string targetPath)
        {
            File.Replace(tempPath, targetPath, null);
        }

        /// <summary>
        /// Where a rejected save goes instead of the bin: the same directory and the
        /// same name with <c>.bad</c> inserted before the extension, so
        /// neon-teahouse-day1-save.json quarantines to
        /// neon-teahouse-day1-save.bad.json. One copy, always the newest.
        /// Derived from the read path this store was handed, so on a campaign restore - where the
        /// campaign file is the read path - it is the campaign slot's own <c>.bad</c> copy. What
        /// this preserves is the slot that was read and refused, not every slot the session has:
        /// a night whose content is not deployed is stopped by Day1Bootstrap before any quarantine
        /// is asked for, and this batch opens no second isolation copy.
        /// </summary>
        public string BadCopyPath => Path.Combine(
            Path.GetDirectoryName(path) ?? string.Empty,
            Path.GetFileNameWithoutExtension(path) + ".bad" + Path.GetExtension(path));

        /// <summary>
        /// Either slot, checked when asked rather than cached: an in-game 清除本地存档
        /// has to be able to say 当前没有本地存档 truthfully after the file was taken away
        /// behind the game's back, which is also the shape of the web's menuHasSave()
        /// (main_extended.js:333-340). Since the campaign slot landed the campaign file counts
        /// too: a committed night leaves the two slots byte-identical, so answering only for the
        /// legacy one would deny a save that is on disk. Clearing answers for the same pair, but
        /// this store answers only for the paths it was handed: after a campaign restore those are
        /// the campaign name twice over, and the byte-identical legacy file is a name this object
        /// never learned. Day1Bootstrap retains both real session paths, checks them for this
        /// guard's own question, and deletes them after this store's <see cref="Delete"/> call,
        /// which is what keeps 当前没有本地存档 from being said over a survivor.
        /// The <see cref="BadCopyPath"/> copy is not a save - it is what D6 kept of one that
        /// refused to load - so it never answers here.
        /// </summary>
        public bool HasSave => File.Exists(path) ||
            (campaignPath != null && File.Exists(campaignPath));

        /// <summary>
        /// Matrix row D6. The web throws a refused save away (removeStoredSave at
        /// main_extended.js:304 and :308); this build keeps the exact bytes, because
        /// since the D4 opening write a refused save would otherwise be overwritten
        /// before the player did anything at all - strictly worse than deleting.
        /// A file that simply is not there is not a bad save: the first boot must
        /// stay silent and must not strand a corruption copy. The slot this acts on is the read
        /// path, so after a campaign restore it is the campaign file that gets preserved; the
        /// session's other real slot is untouched here, and a night whose content is not deployed
        /// is stopped by Day1Bootstrap before this is reached.
        /// </summary>
        public BadSaveDisposition QuarantineRejectedSave(
            out string badCopyPath,
            out string error)
        {
            badCopyPath = null;
            error = null;

            if (!File.Exists(path))
            {
                return BadSaveDisposition.NothingToQuarantine;
            }

            var target = BadCopyPath;
            try
            {
                MoveToBadCopy(path, target);
                badCopyPath = target;
                return BadSaveDisposition.Preserved;
            }
            catch (Exception ex)
            {
                // The rejected bytes are still in the slot. Say so, and let the
                // caller withhold the opening write rather than claim preservation.
                error = ex.Message;
                return BadSaveDisposition.PreservationFailed;
            }
        }

        /// <summary>
        /// Rename seam for <see cref="QuarantineRejectedSave"/>. Deleting the
        /// previous copy is what keeps the quarantine bounded to one file; overridable
        /// so the failure branch is reachable in tests.
        /// </summary>
        protected virtual void MoveToBadCopy(string sourcePath, string badCopyPath)
        {
            if (File.Exists(badCopyPath))
            {
                File.Delete(badCopyPath);
            }

            File.Move(sourcePath, badCopyPath);
        }

        public bool TryLoad(out Day1Snapshot snapshot, out string error)
        {
            snapshot = null;
            error = null;
            try
            {
                if (!File.Exists(path))
                {
                    error = "Save file not found: " + path;
                    return false;
                }

                var json = File.ReadAllText(path, Encoding.UTF8);

                // The settings block is checked against the raw JSON rather than the
                // materialized object: JsonUtility quietly drops a member whose type it
                // cannot map, so "autosave":"yes" would otherwise arrive as the default
                // and the player would never learn the file was refused. The web is just
                // as strict - a non-boolean switch fails isCompatibleSave() at :225 and
                // throws the save away at :304 - and since Stage 4 batch 2 the refused
                // bytes survive as a .bad copy instead.
                var settingsError = ValidateSettingsBlock(json);
                if (settingsError != null)
                {
                    error = settingsError;
                    return false;
                }

                var loaded = JsonUtility.FromJson<Day1Snapshot>(json);
                if (loaded == null)
                {
                    error = "Save file is not valid JSON.";
                    return false;
                }

                if (loaded.Schema != saveSchemaVersion)
                {
                    error = "Unsupported save schema: " + loaded.Schema +
                            ", the content declares " + saveSchemaVersion + ".";
                    return false;
                }

                if (!Enum.IsDefined(typeof(Day1Phase), loaded.Phase))
                {
                    error = "Undefined Day 1 phase in save: " + (int)loaded.Phase + ".";
                    return false;
                }

                if (loaded.Trust < 0 || loaded.Trust > 100 ||
                    loaded.Stress < 0 || loaded.Stress > 100 ||
                    loaded.Nostalgia < 0 || loaded.Nostalgia > 100)
                {
                    error = "Save stats are outside the 0..100 range.";
                    return false;
                }

                if (loaded.Brewed && !loaded.ConversationResolved)
                {
                    error = "Incompatible one-shot state: brewed without a resolved conversation.";
                    return false;
                }

                snapshot = loaded;
                return true;
            }
            catch (Exception ex)
            {
                error = "Failed to load save: " + ex.Message;
                return false;
            }
        }

        /// <summary>
        /// Returns null when the save's optional settings block is absent or usable, and
        /// the reason it is not otherwise. Absent is deliberately not an error: the block
        /// arrived with this stage, the previous build's saves do not carry one, and the
        /// web backfills the same defaults rather than retiring them
        /// (main_extended.js:283) - which is why saveSchemaVersion stayed where the
        /// content declares it.
        /// </summary>
        private static string ValidateSettingsBlock(string json)
        {
            if (json.IndexOf("\"settings\"", StringComparison.Ordinal) < 0)
            {
                return null;
            }

            XmlElement root;
            try
            {
                var bytes = Encoding.UTF8.GetBytes(json);
                using (var reader = JsonReaderWriterFactory.CreateJsonReader(
                           bytes,
                           XmlDictionaryReaderQuotas.Max))
                {
                    var document = new XmlDocument();
                    document.Load(reader);
                    root = document.DocumentElement;
                }
            }
            catch (Exception)
            {
                // Not this check's business: the schema and JsonUtility passes below
                // report a broken file, and naming settings for it would be a lie.
                return null;
            }

            if (root == null ||
                !string.Equals(
                    root.GetAttribute("type"), "object", StringComparison.Ordinal))
            {
                return null;
            }

            var settings = FindJsonChild(root, "settings");
            if (settings == null)
            {
                // The substring came from inside a text value, such as a journal line.
                return null;
            }

            if (!IsJsonType(settings, "object"))
            {
                return "Save settings must be a JSON object.";
            }

            foreach (var name in new[] { "autosave", "tips" })
            {
                var field = FindJsonChild(settings, name);
                if (field == null)
                {
                    // A switch the block never declared is backfilled from the default,
                    // exactly like { tips: true, autosave: true, ...saved.settings }.
                    continue;
                }

                if (!IsJsonType(field, "boolean"))
                {
                    return "Save setting settings." + name + " must be a boolean.";
                }
            }

            // The route is a small integer, so it gets the same raw-shape treatment the two
            // switches get: JsonUtility would read "frames" as 0 and the player would never learn
            // their file said something this build cannot mean.
            var mode = FindJsonChild(settings, "presenterMode");
            if (mode != null)
            {
                var stored = 0;
                if (!IsJsonType(mode, "number") ||
                    !int.TryParse(mode.InnerText, out stored) ||
                    !Enum.IsDefined(typeof(PresenterMode), (PresenterMode)stored))
                {
                    return "Save setting settings.presenterMode must be a defined presenter mode.";
                }
            }

            var volume = FindJsonChild(settings, "volume");
            if (volume == null)
            {
                return null;
            }

            var parsed = 0f;
            if (!IsJsonType(volume, "number") ||
                !float.TryParse(
                    volume.InnerText,
                    System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out parsed) ||
                parsed < Day1Settings.MinimumVolume ||
                parsed > Day1Settings.MaximumVolume)
            {
                return "Save setting settings.volume must be a number between " +
                       Day1Settings.MinimumVolume + " and " +
                       Day1Settings.MaximumVolume + ".";
            }

            return null;
        }

        private static XmlElement FindJsonChild(XmlElement parent, string childName)
        {
            foreach (XmlNode child in parent.ChildNodes)
            {
                var element = child as XmlElement;
                if (element != null &&
                    string.Equals(
                        element.LocalName, childName, StringComparison.Ordinal))
                {
                    return element;
                }
            }

            return null;
        }

        private static bool IsJsonType(XmlElement element, string expectedType)
        {
            return string.Equals(
                element.GetAttribute("type"), expectedType, StringComparison.Ordinal);
        }

        /// <summary>
        /// D7's take-away leg, and since the two-slot rule it takes both names it was handed,
        /// <c>path</c> and <c>campaignPath</c>: <see cref="HasSave"/> answers for either file and
        /// <see cref="Day1SaveSlots.Resolve"/> reads whichever one is on disk at the next boot, so
        /// clearing only the slot this store was handed would leave a save standing behind the
        /// promise the menu just made. Which two files those names are depends on which night the
        /// store was built on: on a campaign restore <c>path</c> is the campaign name and
        /// <c>campaignPath</c> is that same name or null, so the byte-identical legacy file is not
        /// this object's to remove - and a boot that stopped itself because the saved night's
        /// content is not deployed never gets as far as a clear at all.
        /// Day1Bootstrap.DeleteSessionSaves closes the direction: it calls this first, including for
        /// an injected store, and then removes both real session paths the boot retained at Awake,
        /// whichever of the two this store was handed. A failure propagates rather than being
        /// swallowed, so 清除本地存档, 重置 and 开始新游戏 each report it and withhold their own
        /// success path. Equal names and absent files stay harmless - each name is checked with
        /// File.Exists, so the two-names-are-one case deletes one file and a first boot deletes
        /// nothing. The quarantine remains tied to the read path and the copy derived from it: see
        /// <see cref="BadCopyPath"/>.
        /// </summary>
        public void Delete()
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            if (campaignPath != null && File.Exists(campaignPath))
            {
                File.Delete(campaignPath);
            }
        }
    }
}
