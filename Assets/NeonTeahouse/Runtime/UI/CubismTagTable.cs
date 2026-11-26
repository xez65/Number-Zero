using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;

namespace NeonTeahouse.UI
{
    /// <summary>
    /// The tag namespace one Live2D model actually declares, read out of its model3.json text.
    ///
    /// Why a table and not the runtime controllers: spec 3.8's coverage row has to ask "does the
    /// Cubism side have this tag" for every line of four days of script, and the answer is in the
    /// file the Cubism rig was imported from. Reading it as text costs nothing, needs no model
    /// instance (this batch does not connect the .moc3 - Stage 12's own red line), and gives the
    /// EditMode row something deterministic to pin. Whether the presenter can PLAY those tags is a
    /// separate question with a separate answer, stated on CubismCharacterPresenter.
    ///
    /// JsonUtility cannot be used for this file: FileReferences.Motions is an OBJECT whose keys are
    /// motion group names and whose values are arrays, and JsonUtility has no way to name the keys of
    /// a dictionary. So this reads the raw shape the way Day1ContentLoader does -
    /// JsonReaderWriterFactory into an XmlDocument, where an object key becomes an element's
    /// LocalName and array items are walked through ChildNodes rather than trusted by name. The two
    /// namespaces share NeonTeahouse.Runtime; the existing helpers are private class members.
    /// This keeps a local copy to avoid a shared-helper refactor in the current batch.
    /// </summary>
    public sealed class CubismTagTable
    {
        private const string ExpressionPrefix = "exp_";

        private readonly HashSet<string> motionTags =
            new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> expressionTags =
            new HashSet<string>(StringComparer.Ordinal);

        private CubismTagTable()
        {
        }

        public int MotionTagCount
        {
            get { return motionTags.Count; }
        }

        public int ExpressionTagCount
        {
            get { return expressionTags.Count; }
        }

        /// <summary>
        /// Never throws: a model3.json this build cannot read is a report line, not an exception on
        /// the character's path. The coverage row in task 18 turns a false here into a failure with
        /// the reason in its message.
        /// </summary>
        public static bool TryBuild(
            string model3Json,
            out CubismTagTable table,
            out string error)
        {
            table = null;
            error = null;

            if (string.IsNullOrEmpty(model3Json))
            {
                error = "the model3.json text is empty.";
                return false;
            }

            XmlElement root;
            try
            {
                root = ReadJsonShape(model3Json);
            }
            catch (Exception exception)
            {
                error = "the model3.json text could not be parsed: " + exception.Message;
                return false;
            }

            var fileReferences = FindChild(root, "FileReferences");
            if (fileReferences == null)
            {
                error = "FileReferences is missing from the model3.json.";
                return false;
            }

            var motions = FindChild(fileReferences, "Motions");
            if (motions == null)
            {
                error = "FileReferences.Motions is missing from the model3.json, so no motion " +
                    "tag can be resolved on the Cubism side.";
                return false;
            }

            var candidate = new CubismTagTable();
            foreach (XmlNode groupNode in motions.ChildNodes)
            {
                candidate.ReadMotionGroup(groupNode as XmlElement);
            }

            // Expressions is optional in the format even though this model ships 218 of them: a
            // model3.json without the block is still a usable motion table, and throwing here would
            // take the motion tags down with it.
            var expressions = FindChild(fileReferences, "Expressions");
            if (expressions != null)
            {
                foreach (XmlNode itemNode in expressions.ChildNodes)
                {
                    var item = itemNode as XmlElement;
                    if (item == null)
                    {
                        continue;
                    }

                    var name = FindChild(item, "Name");
                    if (name != null && !string.IsNullOrEmpty(name.InnerText))
                    {
                        candidate.expressionTags.Add(name.InnerText);
                    }
                }
            }

            table = candidate;
            return true;
        }

        public bool HasMotion(string tag)
        {
            return !string.IsNullOrEmpty(tag) && motionTags.Contains(tag);
        }

        /// <summary>
        /// Answers for a bare .exp3.json Name and for the bake's exp_-prefixed directory spelling,
        /// which is the same reason FengFrameBakeTagIndex carries the prefix the other way.
        /// </summary>
        public bool HasExpression(string tag)
        {
            if (string.IsNullOrEmpty(tag))
            {
                return false;
            }

            return expressionTags.Contains(tag) ||
                expressionTags.Contains(StripExpressionPrefix(tag));
        }

        public bool HasTag(string tag)
        {
            return HasMotion(tag) || HasExpression(tag);
        }

        public static string StripExpressionPrefix(string tag)
        {
            if (tag == null)
            {
                return null;
            }

            return tag.StartsWith(ExpressionPrefix, StringComparison.Ordinal)
                ? tag.Substring(ExpressionPrefix.Length)
                : tag;
        }

        /// <summary>
        /// A motion group is an array; non-empty item Id values take priority over its group key.
        /// If no item declares a non-empty Id, the group key becomes the tag. In the shipped file
        /// checked on 2026-10-01, none of the 397 items has an Id; the 397 motion tags come from
        /// group key fallback.
        /// </summary>
        private void ReadMotionGroup(XmlElement group)
        {
            if (group == null)
            {
                return;
            }

            var declaredId = false;
            foreach (XmlNode itemNode in group.ChildNodes)
            {
                var item = itemNode as XmlElement;
                if (item == null)
                {
                    continue;
                }

                var id = FindChild(item, "Id");
                if (id == null || string.IsNullOrEmpty(id.InnerText))
                {
                    continue;
                }

                motionTags.Add(id.InnerText);
                declaredId = true;
            }

            if (!declaredId)
            {
                motionTags.Add(group.LocalName);
            }
        }

        private static XmlElement ReadJsonShape(string json)
        {
            XmlDocument document;
            using (var reader = JsonReaderWriterFactory.CreateJsonReader(
                       Encoding.UTF8.GetBytes(json),
                       XmlDictionaryReaderQuotas.Max))
            {
                document = new XmlDocument();
                document.Load(reader);
            }

            var root = document.DocumentElement;
            if (root == null)
            {
                throw new InvalidOperationException("the file describes no JSON root.");
            }

            if (!string.Equals(root.GetAttribute("type"), "object", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("the file is not a JSON object.");
            }

            return root;
        }

        /// <summary>
        /// Compares LocalName because JsonReaderWriterFactory writes each object key as the child
        /// element's namespace-local name; StringComparer.Ordinal via Equals keeps the lookup
        /// case-sensitive, which is what a tag is.
        /// </summary>
        private static XmlElement FindChild(XmlElement parent, string childName)
        {
            if (parent == null)
            {
                return null;
            }

            foreach (XmlNode child in parent.ChildNodes)
            {
                var element = child as XmlElement;
                if (element != null &&
                    string.Equals(element.LocalName, childName, StringComparison.Ordinal))
                {
                    return element;
                }
            }

            return null;
        }
    }
}
