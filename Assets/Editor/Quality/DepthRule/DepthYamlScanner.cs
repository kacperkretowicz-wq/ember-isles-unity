using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Ember.Quality.DepthRule
{
    public static class DepthYamlScanner
    {
        static readonly Regex HeaderPattern = new Regex(
            @"(?m)^--- !u!(?<type>\d+) &(?<id>-?\d+)[^\r\n]*",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        static readonly Regex NamePattern = new Regex(
            @"(?m)^\s*m_Name:\s*(?<value>[^\r\n]*)",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        static readonly Regex GameObjectPattern = new Regex(
            @"(?m)^\s*m_GameObject:\s*\{\s*fileID:\s*(?<id>-?\d+)",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        public static List<DepthYamlFinding> Scan(string relativePath, string yaml)
        {
            if (relativePath == null) throw new ArgumentNullException(nameof(relativePath));
            if (yaml == null) throw new ArgumentNullException(nameof(yaml));

            var documents = ReadDocuments(yaml);
            var names = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var document in documents)
            {
                if (document.ClassId != 1) continue;
                var match = NamePattern.Match(document.Body);
                if (match.Success)
                    names[document.FileId] = Unquote(match.Groups["value"].Value.Trim());
            }

            var path = NormalizePath(relativePath);
            var findings = new List<DepthYamlFinding>();
            foreach (var document in documents)
            {
                string componentType;
                if (!TryComponentType(document.ClassId, out componentType)) continue;
                var gameObjectMatch = GameObjectPattern.Match(document.Body);
                var gameObjectFileId = gameObjectMatch.Success
                    ? gameObjectMatch.Groups["id"].Value
                    : "";
                string gameObjectName;
                if (!names.TryGetValue(gameObjectFileId, out gameObjectName))
                    gameObjectName = "";

                AddProperty(
                    findings,
                    path,
                    document,
                    componentType,
                    gameObjectFileId,
                    gameObjectName,
                    "m_SortingOrder");
                AddProperty(
                    findings,
                    path,
                    document,
                    componentType,
                    gameObjectFileId,
                    gameObjectName,
                    "m_SortingLayerID");
            }
            return findings;
        }

        static void AddProperty(
            ICollection<DepthYamlFinding> findings,
            string path,
            YamlDocument document,
            string componentType,
            string gameObjectFileId,
            string gameObjectName,
            string property)
        {
            var match = Regex.Match(
                document.Body,
                @"(?m)^\s*" + Regex.Escape(property) + @":\s*(?<value>[+-]?\d+)\s*$",
                RegexOptions.CultureInvariant);
            if (!match.Success || IsZero(match.Groups["value"].Value)) return;
            findings.Add(new DepthYamlFinding
            {
                path = path,
                fileId = document.FileId,
                componentType = componentType,
                gameObjectFileId = gameObjectFileId,
                gameObjectName = gameObjectName,
                property = property,
                value = match.Groups["value"].Value,
                key = "yaml|" + path + "|" + document.FileId
            });
        }

        static List<YamlDocument> ReadDocuments(string yaml)
        {
            var matches = HeaderPattern.Matches(yaml);
            var documents = new List<YamlDocument>(matches.Count);
            for (var index = 0; index < matches.Count; index++)
            {
                var match = matches[index];
                var bodyStart = match.Index + match.Length;
                var bodyEnd = index + 1 < matches.Count ? matches[index + 1].Index : yaml.Length;
                int classId;
                if (!int.TryParse(match.Groups["type"].Value, out classId)) continue;
                documents.Add(new YamlDocument(
                    classId,
                    match.Groups["id"].Value,
                    yaml.Substring(bodyStart, bodyEnd - bodyStart)));
            }
            return documents;
        }

        static bool TryComponentType(int classId, out string componentType)
        {
            switch (classId)
            {
                case 23:
                    componentType = "MeshRenderer";
                    return true;
                case 96:
                    componentType = "TrailRenderer";
                    return true;
                case 120:
                    componentType = "LineRenderer";
                    return true;
                case 137:
                    componentType = "SkinnedMeshRenderer";
                    return true;
                case 212:
                    componentType = "SpriteRenderer";
                    return true;
                case 210:
                    componentType = "SortingGroup";
                    return true;
                case 199:
                    componentType = "ParticleSystemRenderer";
                    return true;
                case 223:
                    componentType = "Canvas";
                    return true;
                default:
                    componentType = null;
                    return false;
            }
        }

        static bool IsZero(string value)
        {
            long parsed;
            return long.TryParse(value, out parsed) && parsed == 0;
        }

        static string Unquote(string value)
        {
            if (value.Length < 2) return value;
            if (value[0] == '"' && value[value.Length - 1] == '"')
                return value.Substring(1, value.Length - 2)
                    .Replace("\\\"", "\"")
                    .Replace("\\\\", "\\");
            if (value[0] == '\'' && value[value.Length - 1] == '\'')
                return value.Substring(1, value.Length - 2).Replace("''", "'");
            return value;
        }

        static string NormalizePath(string path)
        {
            return path.Replace('\\', '/');
        }

        sealed class YamlDocument
        {
            public readonly int ClassId;
            public readonly string FileId;
            public readonly string Body;

            public YamlDocument(int classId, string fileId, string body)
            {
                ClassId = classId;
                FileId = fileId;
                Body = body;
            }
        }
    }
}
