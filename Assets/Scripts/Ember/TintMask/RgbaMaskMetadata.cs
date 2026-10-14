using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Ember.TintMask
{
    /// <summary>
    /// Width, height, stride and channel count for a .tint or .rgba mask.
    /// Color data is linear. Channel A is a tint weight, not sprite visibility.
    /// </summary>
    public sealed class RgbaMaskMetadata
    {
        public readonly int Width;
        public readonly int Height;
        public readonly int Stride;
        public readonly int Channels;
        public readonly string ColorSpace;
        public readonly bool AlphaIsVisibility;
        public readonly IReadOnlyDictionary<string, string> ChannelLabels;

        public int PayloadBytes { get { return Height * Stride; } }

        RgbaMaskMetadata(int width, int height, int stride, int channels, string colorSpace, bool alphaIsVisibility, Dictionary<string, string> labels)
        {
            Width = width;
            Height = height;
            Stride = stride;
            Channels = channels;
            ColorSpace = colorSpace;
            AlphaIsVisibility = alphaIsVisibility;
            ChannelLabels = labels;
        }

        public static RgbaMaskMetadata Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("Brak metadanych maski");
            var root = MiniJson.ReadObject(json);
            int? width = null;
            int? height = null;
            if (root.ContainsKey("size"))
            {
                var size = root["size"] as List<object>;
                if (size == null || size.Count != 2) throw new ArgumentException("Nieprawidłowy rozmiar maski");
                width = AsInt(size[0], "width");
                height = AsInt(size[1], "height");
            }
            if (root.ContainsKey("width")) width = Agree(width, AsInt(root["width"], "width"), "width");
            if (root.ContainsKey("height")) height = Agree(height, AsInt(root["height"], "height"), "height");
            if (width == null || height == null) throw new ArgumentException("Metadane maski wymagają width i height");

            var channels = root.ContainsKey("channels") ? AsInt(root["channels"], "channels") : 4;
            var stride = root.ContainsKey("stride") ? AsInt(root["stride"], "stride") : width.Value * channels;
            var colorSpace = OptionalString(root, "colorSpace");
            var tintSpace = OptionalString(root, "tint_color_space");
            if (colorSpace == null) colorSpace = tintSpace;
            else if (tintSpace != null && colorSpace != tintSpace) throw new ArgumentException("Niezgodna przestrzeń koloru maski");
            if (colorSpace == null) throw new ArgumentException("Metadane maski wymagają colorSpace");

            var alphaIsVisibility = false;
            var seenAlpha = false;
            if (root.ContainsKey("alphaIsVisibility"))
            {
                alphaIsVisibility = AsBool(root["alphaIsVisibility"], "alphaIsVisibility");
                seenAlpha = true;
            }
            if (root.ContainsKey("tint_alpha_is_visibility"))
            {
                var tintAlpha = AsBool(root["tint_alpha_is_visibility"], "tint_alpha_is_visibility");
                if (seenAlpha && tintAlpha != alphaIsVisibility) throw new ArgumentException("Niezgodna flaga alfy maski");
                alphaIsVisibility = tintAlpha;
            }

            Dictionary<string, string> labels = null;
            if (root.ContainsKey("tint_channels")) labels = ReadLabels(root["tint_channels"]);
            return Create(width.Value, height.Value, stride, channels, colorSpace, alphaIsVisibility, labels);
        }

        public static RgbaMaskMetadata Create(int width, int height, int stride, int channels, string colorSpace, bool alphaIsVisibility)
        {
            return Create(width, height, stride, channels, colorSpace, alphaIsVisibility, null);
        }

        public static TintAssetName ParseFileName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) throw new ArgumentException("Nieznana nazwa maski");
            var name = fileName;
            var slash = Math.Max(name.LastIndexOf('/'), name.LastIndexOf('\\'));
            if (slash >= 0) name = name.Substring(slash + 1);
            string extension = null;
            if (name.EndsWith(".png", StringComparison.Ordinal)) extension = "png";
            else if (name.EndsWith(".rgba", StringComparison.Ordinal)) extension = "rgba";
            else throw new ArgumentException("Nieznana nazwa maski: " + fileName);
            var stemAndScale = name.Substring(0, name.Length - (extension.Length + 1));
            string scaleToken = null;
            if (stemAndScale.EndsWith("@1x", StringComparison.Ordinal)) scaleToken = "@1x";
            else if (stemAndScale.EndsWith("@2x", StringComparison.Ordinal)) scaleToken = "@2x";
            else throw new ArgumentException("Nieznana nazwa maski: " + fileName);
            var stemAndKind = stemAndScale.Substring(0, stemAndScale.Length - scaleToken.Length);
            string kind = null;
            if (stemAndKind.EndsWith(".tint", StringComparison.Ordinal)) kind = "tint";
            else if (stemAndKind.EndsWith(".mask", StringComparison.Ordinal)) kind = "mask";
            else throw new ArgumentException("Nieznana nazwa maski: " + fileName);
            var stem = stemAndKind.Substring(0, stemAndKind.Length - kind.Length - 1);
            if (stem.Length == 0) throw new ArgumentException("Nieznana nazwa maski: " + fileName);
            return new TintAssetName(stem, kind, scaleToken == "@1x" ? 1 : 2, extension);
        }

        static RgbaMaskMetadata Create(int width, int height, int stride, int channels, string colorSpace, bool alphaIsVisibility, Dictionary<string, string> labels)
        {
            if (width <= 0 || height <= 0) throw new ArgumentException("Niezgodne wymiary maski");
            if (channels != 4) throw new ArgumentException("Maska RGBA wymaga 4 kanałów");
            if (stride != width * channels) throw new ArgumentException("Niezgodny stride maski");
            if (colorSpace != "linear" && colorSpace != "linear-data")
                throw new ArgumentException("Maska wymaga danych liniowych, bez korekcji sRGB");
            if (alphaIsVisibility) throw new ArgumentException("Kanał A maski nie jest alfą sprite'u");
            return new RgbaMaskMetadata(width, height, stride, channels, colorSpace, false, labels);
        }

        static int Agree(int? current, int next, string field)
        {
            if (current != null && current.Value != next) throw new ArgumentException("Niezgodne wymiary maski: " + field);
            return next;
        }

        static int AsInt(object value, string field)
        {
            if (!(value is long number) || number <= 0 || number > int.MaxValue)
                throw new ArgumentException("Niezgodne wymiary maski: " + field);
            return (int)number;
        }

        static bool AsBool(object value, string field)
        {
            if (value is bool flag) return flag;
            throw new ArgumentException("Niepoprawne metadane maski: " + field);
        }

        static string OptionalString(Dictionary<string, object> root, string key)
        {
            if (!root.ContainsKey(key) || root[key] == null) return null;
            var text = root[key] as string;
            if (text == null) throw new ArgumentException("Niepoprawne metadane maski: " + key);
            return text;
        }

        static Dictionary<string, string> ReadLabels(object value)
        {
            var source = value as Dictionary<string, object>;
            if (source == null) throw new ArgumentException("Niepoprawne metadane maski: tint_channels");
            var labels = new Dictionary<string, string>();
            foreach (var pair in source)
            {
                var text = pair.Value as string;
                if (text == null) throw new ArgumentException("Niepoprawne metadane maski: tint_channels");
                labels[pair.Key] = text;
            }
            return labels;
        }
    }

    public readonly struct TintAssetName
    {
        public readonly string Stem;
        public readonly string Kind;
        public readonly int Scale;
        public readonly string Extension;

        public TintAssetName(string stem, string kind, int scale, string extension)
        {
            Stem = stem;
            Kind = kind;
            Scale = scale;
            Extension = extension;
        }

        public bool IsRaw { get { return Extension == "rgba"; } }
        public bool IsTint { get { return Kind == "tint"; } }
    }

    sealed class MiniJson
    {
        readonly string text;
        int index;

        MiniJson(string text) { this.text = text; }

        public static Dictionary<string, object> ReadObject(string json)
        {
            var parser = new MiniJson(json);
            parser.SkipSpace();
            var value = parser.ReadValue();
            parser.SkipSpace();
            if (parser.index != parser.text.Length) throw new ArgumentException("Niepoprawne metadane maski");
            var root = value as Dictionary<string, object>;
            if (root == null) throw new ArgumentException("Niepoprawne metadane maski");
            return root;
        }

        object ReadValue()
        {
            SkipSpace();
            if (index >= text.Length) throw new ArgumentException("Niepoprawne metadane maski");
            var c = text[index];
            if (c == '{') return ReadObject();
            if (c == '[') return ReadArray();
            if (c == '"') return ReadString();
            if (c == 't' || c == 'f') return ReadBool();
            if (c == 'n') return ReadNull();
            if (c == '-' || (c >= '0' && c <= '9')) return ReadNumber();
            throw new ArgumentException("Niepoprawne metadane maski");
        }

        Dictionary<string, object> ReadObject()
        {
            index++;
            var map = new Dictionary<string, object>();
            SkipSpace();
            if (Consume('}')) return map;
            while (true)
            {
                SkipSpace();
                if (index >= text.Length || text[index] != '"') throw new ArgumentException("Niepoprawne metadane maski");
                var key = ReadString();
                SkipSpace();
                if (!Consume(':')) throw new ArgumentException("Niepoprawne metadane maski");
                map[key] = ReadValue();
                SkipSpace();
                if (Consume('}')) return map;
                if (!Consume(',')) throw new ArgumentException("Niepoprawne metadane maski");
            }
        }

        List<object> ReadArray()
        {
            index++;
            var list = new List<object>();
            SkipSpace();
            if (Consume(']')) return list;
            while (true)
            {
                list.Add(ReadValue());
                SkipSpace();
                if (Consume(']')) return list;
                if (!Consume(',')) throw new ArgumentException("Niepoprawne metadane maski");
            }
        }

        string ReadString()
        {
            index++;
            var builder = new StringBuilder();
            while (index < text.Length)
            {
                var c = text[index++];
                if (c == '"') return builder.ToString();
                if (c != '\\') { builder.Append(c); continue; }
                if (index >= text.Length) break;
                var escaped = text[index++];
                if (escaped == '"' || escaped == '\\' || escaped == '/') builder.Append(escaped);
                else if (escaped == 'b') builder.Append('\b');
                else if (escaped == 'f') builder.Append('\f');
                else if (escaped == 'n') builder.Append('\n');
                else if (escaped == 'r') builder.Append('\r');
                else if (escaped == 't') builder.Append('\t');
                else if (escaped == 'u')
                {
                    if (index + 4 > text.Length) break;
                    var hex = text.Substring(index, 4);
                    index += 4;
                    builder.Append((char)int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                }
                else throw new ArgumentException("Niepoprawne metadane maski");
            }
            throw new ArgumentException("Niepoprawne metadane maski");
        }

        object ReadNumber()
        {
            var start = index;
            if (text[index] == '-') index++;
            while (index < text.Length && text[index] >= '0' && text[index] <= '9') index++;
            var integral = index == start || (text[start] == '-' && index == start + 1);
            var floating = false;
            if (index < text.Length && text[index] == '.')
            {
                floating = true;
                index++;
                while (index < text.Length && text[index] >= '0' && text[index] <= '9') index++;
            }
            if (index < text.Length && (text[index] == 'e' || text[index] == 'E'))
            {
                floating = true;
                index++;
                if (index < text.Length && (text[index] == '+' || text[index] == '-')) index++;
                while (index < text.Length && text[index] >= '0' && text[index] <= '9') index++;
            }
            var token = text.Substring(start, index - start);
            if (integral) throw new ArgumentException("Niepoprawne metadane maski");
            if (!floating)
            {
                long whole;
                if (long.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out whole)) return whole;
            }
            double real;
            if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out real))
                throw new ArgumentException("Niepoprawne metadane maski");
            return real;
        }

        bool ReadBool()
        {
            if (Match("true")) return true;
            if (Match("false")) return false;
            throw new ArgumentException("Niepoprawne metadane maski");
        }

        object ReadNull()
        {
            if (!Match("null")) throw new ArgumentException("Niepoprawne metadane maski");
            return null;
        }

        bool Match(string token)
        {
            if (index + token.Length > text.Length) return false;
            if (string.CompareOrdinal(text, index, token, 0, token.Length) != 0) return false;
            index += token.Length;
            return true;
        }

        bool Consume(char expected)
        {
            if (index < text.Length && text[index] == expected) { index++; return true; }
            return false;
        }

        void SkipSpace()
        {
            while (index < text.Length)
            {
                var c = text[index];
                if (c != ' ' && c != '\t' && c != '\r' && c != '\n') return;
                index++;
            }
        }
    }
}
