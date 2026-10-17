using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Ember.Quality.DepthRule
{
    public static class DepthCodeScanner
    {
        static readonly Regex AssignmentPattern = new Regex(
            @"\b(?<property>sortingOrder|sortingLayerName|sortingLayerID)\s*" +
            @"(?<operator>\+=|-=|=(?!=|>))",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        static readonly Regex NumberLiteralPattern = new Regex(
            @"^[+-]?(?:(?:\d+(?:\.\d*)?)|(?:\.\d+))(?:[eE][+-]?\d+)?[fFdDmMuUlL]*$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        static readonly Regex YFormulaPattern = new Regex(
            @"(?:\.y\b|\bfeetWorldY\b|\bworldY\b|\bfootOffset\b|\bpositionY\b)",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        static readonly Regex RelativeOrderPattern = new Regex(
            @"(?:sortingOrder|\border\b)[^;]*[+-]",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        public static List<DepthCodeFinding> Scan(string relativePath, string source)
        {
            if (relativePath == null) throw new ArgumentNullException(nameof(relativePath));
            if (source == null) throw new ArgumentNullException(nameof(source));

            var findings = new List<DepthCodeFinding>();
            var masked = MaskCommentsAndLiterals(source);
            foreach (Match match in AssignmentPattern.Matches(masked))
            {
                var expressionStart = match.Index + match.Length;
                while (expressionStart < source.Length &&
                       char.IsWhiteSpace(source[expressionStart]))
                    expressionStart++;
                var expressionEnd = FindExpressionEnd(masked, expressionStart);
                var expression = source.Substring(
                    expressionStart,
                    Math.Max(0, expressionEnd - expressionStart)).Trim();
                var property = match.Groups["property"].Value;
                var assignmentOperator = match.Groups["operator"].Value;
                var normalizedRightSide = NormalizeExpression(expression);
                var normalizedAssignment = property + assignmentOperator + normalizedRightSide;
                var classification = Classify(assignmentOperator, normalizedRightSide);
                var path = NormalizePath(relativePath);
                findings.Add(new DepthCodeFinding
                {
                    path = path,
                    line = LineAt(source, match.Index),
                    property = property,
                    assignmentOperator = assignmentOperator,
                    expression = expression,
                    normalizedExpression = normalizedAssignment,
                    classification = ClassificationName(classification),
                    key = "code|" + path + "|" + normalizedAssignment
                });
            }
            return findings;
        }

        public static DepthCodeClassification Classify(
            string assignmentOperator,
            string normalizedRightSide)
        {
            var expression = normalizedRightSide ?? "";
            if (Regex.IsMatch(
                    expression,
                    @"(?:^|[^A-Za-z0-9_])DepthRule\.",
                    RegexOptions.CultureInvariant))
                return DepthCodeClassification.ZGodne;
            if (!string.Equals(assignmentOperator, "=", StringComparison.Ordinal) ||
                RelativeOrderPattern.IsMatch(expression))
                return DepthCodeClassification.Wzgledne;
            if (YFormulaPattern.IsMatch(expression))
                return DepthCodeClassification.FormulaY;
            if (IsLiteral(expression))
                return DepthCodeClassification.Stala;
            return DepthCodeClassification.Inne;
        }

        public static string NormalizeExpression(string expression)
        {
            if (string.IsNullOrEmpty(expression)) return "";
            var builder = new StringBuilder(expression.Length);
            for (var index = 0; index < expression.Length;)
            {
                if (char.IsWhiteSpace(expression[index]))
                {
                    index++;
                    continue;
                }
                if (StartsWith(expression, index, "//"))
                {
                    index = SkipLineComment(expression, index + 2);
                    continue;
                }
                if (StartsWith(expression, index, "/*"))
                {
                    index = SkipBlockComment(expression, index + 2);
                    continue;
                }

                int quotedEnd;
                if (TryQuotedEnd(expression, index, out quotedEnd))
                {
                    builder.Append(expression, index, quotedEnd - index);
                    index = quotedEnd;
                    continue;
                }
                builder.Append(expression[index]);
                index++;
            }
            return builder.ToString();
        }

        static bool IsLiteral(string expression)
        {
            if (string.IsNullOrEmpty(expression)) return false;
            if (NumberLiteralPattern.IsMatch(expression)) return true;
            if (expression == "true" || expression == "false" || expression == "null") return true;
            int end;
            return TryQuotedEnd(expression, 0, out end) && end == expression.Length;
        }

        static string ClassificationName(DepthCodeClassification classification)
        {
            switch (classification)
            {
                case DepthCodeClassification.ZGodne:
                    return "ZGodne";
                case DepthCodeClassification.FormulaY:
                    return "FormułaY";
                case DepthCodeClassification.Stala:
                    return "Stała";
                case DepthCodeClassification.Wzgledne:
                    return "Względne";
                default:
                    return "Inne";
            }
        }

        static string MaskCommentsAndLiterals(string source)
        {
            var masked = source.ToCharArray();
            for (var index = 0; index < source.Length;)
            {
                if (StartsWith(source, index, "//"))
                {
                    var end = SkipLineComment(source, index + 2);
                    Mask(masked, index, end);
                    index = end;
                    continue;
                }
                if (StartsWith(source, index, "/*"))
                {
                    var end = SkipBlockComment(source, index + 2);
                    Mask(masked, index, end);
                    index = end;
                    continue;
                }

                int quotedEnd;
                if (TryQuotedEnd(source, index, out quotedEnd))
                {
                    Mask(masked, index, quotedEnd);
                    index = quotedEnd;
                    continue;
                }
                index++;
            }
            return new string(masked);
        }

        static int FindExpressionEnd(string masked, int start)
        {
            var round = 0;
            var square = 0;
            var curly = 0;
            for (var index = start; index < masked.Length; index++)
            {
                switch (masked[index])
                {
                    case '(':
                        round++;
                        break;
                    case ')':
                        if (round > 0) round--;
                        break;
                    case '[':
                        square++;
                        break;
                    case ']':
                        if (square > 0) square--;
                        break;
                    case '{':
                        curly++;
                        break;
                    case '}':
                        if (curly == 0 && round == 0 && square == 0) return index;
                        if (curly > 0) curly--;
                        break;
                    case ';':
                        if (round == 0 && square == 0 && curly == 0) return index;
                        break;
                    case ',':
                        if (round == 0 && square == 0 && curly == 0) return index;
                        break;
                }
            }
            return masked.Length;
        }

        static int LineAt(string source, int index)
        {
            var line = 1;
            for (var offset = 0; offset < index && offset < source.Length; offset++)
                if (source[offset] == '\n') line++;
            return line;
        }

        static bool TryQuotedEnd(string source, int start, out int end)
        {
            end = start;
            if (start >= source.Length) return false;

            var quote = start;
            var verbatim = false;
            if (source[start] == '$')
            {
                quote++;
                if (quote < source.Length && source[quote] == '@')
                {
                    verbatim = true;
                    quote++;
                }
            }
            else if (source[start] == '@')
            {
                verbatim = true;
                quote++;
                if (quote < source.Length && source[quote] == '$') quote++;
            }

            if (quote >= source.Length ||
                source[quote] != '"' && source[quote] != '\'')
                return false;

            var quoteCharacter = source[quote];
            var raw = quoteCharacter == '"' &&
                      quote + 2 < source.Length &&
                      source[quote + 1] == '"' &&
                      source[quote + 2] == '"';
            if (raw)
            {
                var index = quote + 3;
                while (index + 2 < source.Length)
                {
                    if (source[index] == '"' &&
                        source[index + 1] == '"' &&
                        source[index + 2] == '"')
                    {
                        end = index + 3;
                        return true;
                    }
                    index++;
                }
                end = source.Length;
                return true;
            }

            for (var index = quote + 1; index < source.Length; index++)
            {
                if (verbatim && quoteCharacter == '"' &&
                    source[index] == '"' &&
                    index + 1 < source.Length &&
                    source[index + 1] == '"')
                {
                    index++;
                    continue;
                }
                if (!verbatim && source[index] == '\\')
                {
                    index++;
                    continue;
                }
                if (source[index] != quoteCharacter) continue;
                end = index + 1;
                return true;
            }
            end = source.Length;
            return true;
        }

        static int SkipLineComment(string source, int index)
        {
            while (index < source.Length && source[index] != '\n') index++;
            return index;
        }

        static int SkipBlockComment(string source, int index)
        {
            while (index + 1 < source.Length)
            {
                if (source[index] == '*' && source[index + 1] == '/') return index + 2;
                index++;
            }
            return source.Length;
        }

        static void Mask(char[] characters, int start, int end)
        {
            for (var index = start; index < end && index < characters.Length; index++)
                if (characters[index] != '\r' && characters[index] != '\n')
                    characters[index] = ' ';
        }

        static bool StartsWith(string source, int index, string value)
        {
            if (index < 0 || index + value.Length > source.Length) return false;
            for (var offset = 0; offset < value.Length; offset++)
                if (source[index + offset] != value[offset]) return false;
            return true;
        }

        static string NormalizePath(string path)
        {
            return path.Replace('\\', '/');
        }
    }
}
