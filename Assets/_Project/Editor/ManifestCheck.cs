using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace Hidden.Editor
{
    // Pure manifest rules, kept apart from ReleaseTool so tests can feed it any XML.
    public static class ManifestCheck
    {
        const string AndroidNs = "http://schemas.android.com/apk/res/android";
        const string ToolsNs = "http://schemas.android.com/tools";
        const string LauncherCategory = "android.intent.category.LAUNCHER";

        public static List<string> Check(string xml, IReadOnlyList<string> allowed, IReadOnlyList<string> mustRemove, string activityClass)
        {
            var problems = new List<string>();
            XDocument doc;
            try
            {
                doc = XDocument.Parse(xml);
            }
            catch (XmlException e)
            {
                problems.Add("Custom manifest is not valid XML: " + e.Message);
                return problems;
            }

            var declared = new List<string>();
            var removed = new List<string>();
            foreach (XElement e in doc.Descendants().Where(x => x.Name.LocalName == "uses-permission" || x.Name.LocalName == "uses-permission-sdk-23"))
            {
                string name = (string)e.Attribute(XName.Get("name", AndroidNs));
                if (name == null) continue;
                bool remove = (string)e.Attribute(XName.Get("node", ToolsNs)) == "remove";
                (remove ? removed : declared).Add(name);
            }

            foreach (string permission in allowed)
                if (!declared.Contains(permission)) problems.Add($"Custom manifest does not declare {permission}.");

            foreach (string permission in declared.Distinct())
                if (!allowed.Contains(permission)) problems.Add($"Custom manifest declares {permission}, which the game does not use.");

            foreach (string permission in mustRemove)
                if (!removed.Contains(permission)) problems.Add($"Custom manifest no longer removes {permission}.");

            if (!doc.Descendants().Any(x => x.Name.LocalName == "category" && (string)x.Attribute(XName.Get("name", AndroidNs)) == LauncherCategory))
                problems.Add("Custom manifest declares no LAUNCHER activity; the app would install with no icon and no way to start.");

            if (!doc.Descendants().Any(x => x.Name.LocalName == "activity" && (string)x.Attribute(XName.Get("name", AndroidNs)) == activityClass))
                problems.Add($"Custom manifest does not name {activityClass}, which is the activity the GameActivity application entry needs.");

            return problems;
        }
    }
}
