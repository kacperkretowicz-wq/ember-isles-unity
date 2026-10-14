using System;
using System.IO;
using System.IO.Compression;

namespace Ember.TintMask
{
    /// <summary>
    /// RGBA8 PNG reader and writer for tint masks. Bytes are copied as stored.
    /// An sRGB chunk is ignored and never written, so mask weights are not graded.
    /// </summary>
    public static class TintPng
    {
        static readonly byte[] Signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
        static readonly uint[] CrcTable = BuildCrcTable();

        public static byte[] Decode(byte[] png, int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentException("Niezgodne wymiary maski");
            if (png == null || png.Length < 8 || !HasSignature(png)) throw new ArgumentException("Maska nie jest PNG");
            var header = false;
            var idat = new MemoryStream();
            var offset = 8;
            while (offset + 12 <= png.Length)
            {
                var length = ReadU32(png, offset);
                if (offset + 12L + length > png.Length) throw new ArgumentException("Ucięta maska PNG");
                var type = TypeOf(png, offset + 4);
                var dataStart = offset + 8;
                if (type == "IHDR")
                {
                    if (length != 13 || ReadU32(png, dataStart) != (uint)width || ReadU32(png, dataStart + 4) != (uint)height
                        || png[dataStart + 8] != 8 || png[dataStart + 9] != 6 || png[dataStart + 10] != 0
                        || png[dataStart + 11] != 0 || png[dataStart + 12] != 0)
                        throw new ArgumentException("Maska wymaga PNG RGBA8 bez przeplotu o rozmiarze warstwy");
                    header = true;
                }
                else if (type == "IDAT")
                {
                    idat.Write(png, dataStart, (int)length);
                }
                else if (type == "IEND")
                {
                    break;
                }
                offset += (int)length + 12;
            }
            if (!header || idat.Length == 0) throw new ArgumentException("Brak danych maski PNG");
            var raw = Inflate(idat.ToArray());
            var stride = width * 4;
            if (raw.Length != (stride + 1) * height) throw new ArgumentException("Nieprawidłowa długość maski PNG");
            var rgba = new byte[stride * height];
            for (var y = 0; y < height; y++)
            {
                var filter = raw[y * (stride + 1)];
                if (filter > 4) throw new ArgumentException("Nieznany filtr PNG");
                var row = y * (stride + 1) + 1;
                for (var x = 0; x < stride; x++)
                {
                    var at = y * stride + x;
                    var left = x >= 4 ? rgba[at - 4] : 0;
                    var up = y > 0 ? rgba[at - stride] : 0;
                    var upperLeft = y > 0 && x >= 4 ? rgba[at - stride - 4] : 0;
                    rgba[at] = (byte)((raw[row + x] + Predict(filter, left, up, upperLeft)) & 255);
                }
            }
            return rgba;
        }

        public static byte[] Encode(int width, int height, byte[] rgba)
        {
            if (width <= 0 || height <= 0) throw new ArgumentException("Niezgodne wymiary maski");
            if (rgba == null || rgba.Length != width * height * 4) throw new ArgumentException("Długość RGBA nie pasuje do wymiarów");
            var stride = width * 4;
            var raw = new byte[(stride + 1) * height];
            for (var y = 0; y < height; y++)
                Buffer.BlockCopy(rgba, y * stride, raw, y * (stride + 1) + 1, stride);
            var ihdr = new byte[13];
            WriteU32(ihdr, 0, (uint)width);
            WriteU32(ihdr, 4, (uint)height);
            ihdr[8] = 8;
            ihdr[9] = 6;
            using (var output = new MemoryStream())
            {
                output.Write(Signature, 0, Signature.Length);
                WriteChunk(output, "IHDR", ihdr);
                WriteChunk(output, "IDAT", ZlibWrap(raw));
                WriteChunk(output, "IEND", new byte[0]);
                return output.ToArray();
            }
        }

        static int Predict(byte filter, int left, int up, int upperLeft)
        {
            if (filter == 0) return 0;
            if (filter == 1) return left;
            if (filter == 2) return up;
            if (filter == 3) return (left + up) >> 1;
            var p = left + up - upperLeft;
            var pa = Math.Abs(p - left);
            var pb = Math.Abs(p - up);
            var pc = Math.Abs(p - upperLeft);
            if (pa <= pb && pa <= pc) return left;
            return pb <= pc ? up : upperLeft;
        }

        static byte[] Inflate(byte[] zlib)
        {
            if (zlib.Length < 6 || (zlib[1] & 0x20) != 0) throw new ArgumentException("Ucięta maska PNG");
            try
            {
                using (var input = new MemoryStream(zlib, 2, zlib.Length - 6, false))
                using (var deflate = new DeflateStream(input, CompressionMode.Decompress))
                using (var output = new MemoryStream())
                {
                    deflate.CopyTo(output);
                    return output.ToArray();
                }
            }
            catch (InvalidDataException)
            {
                throw new ArgumentException("Ucięta maska PNG");
            }
        }

        static byte[] ZlibWrap(byte[] raw)
        {
            byte[] deflate;
            using (var memory = new MemoryStream())
            {
                using (var stream = new DeflateStream(memory, CompressionLevel.Optimal, true))
                    stream.Write(raw, 0, raw.Length);
                deflate = memory.ToArray();
            }
            var adler = Adler32(raw);
            var zlib = new byte[deflate.Length + 6];
            zlib[0] = 0x78;
            zlib[1] = 0x9C;
            Buffer.BlockCopy(deflate, 0, zlib, 2, deflate.Length);
            WriteU32(zlib, zlib.Length - 4, adler);
            return zlib;
        }

        static uint Adler32(byte[] data)
        {
            const uint Mod = 65521;
            uint a = 1;
            uint b = 0;
            for (var i = 0; i < data.Length; i++)
            {
                a = (a + data[i]) % Mod;
                b = (b + a) % Mod;
            }
            return (b << 16) | a;
        }

        static void WriteChunk(Stream output, string type, byte[] data)
        {
            var head = new byte[8];
            WriteU32(head, 0, (uint)data.Length);
            head[4] = (byte)type[0];
            head[5] = (byte)type[1];
            head[6] = (byte)type[2];
            head[7] = (byte)type[3];
            output.Write(head, 0, 8);
            output.Write(data, 0, data.Length);
            var crcBytes = new byte[4];
            WriteU32(crcBytes, 0, Crc(head, 4, 4, data));
            output.Write(crcBytes, 0, 4);
        }

        static uint Crc(byte[] type, int typeOffset, int typeLength, byte[] data)
        {
            var crc = 0xFFFFFFFFu;
            for (var i = 0; i < typeLength; i++) crc = CrcTable[(crc ^ type[typeOffset + i]) & 0xFF] ^ (crc >> 8);
            for (var i = 0; i < data.Length; i++) crc = CrcTable[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
            return crc ^ 0xFFFFFFFFu;
        }

        static uint[] BuildCrcTable()
        {
            var table = new uint[256];
            for (uint n = 0; n < 256; n++)
            {
                var c = n;
                for (var k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                table[n] = c;
            }
            return table;
        }

        static bool HasSignature(byte[] png)
        {
            for (var i = 0; i < Signature.Length; i++) if (png[i] != Signature[i]) return false;
            return true;
        }

        static string TypeOf(byte[] png, int offset)
        {
            return new string(new[] { (char)png[offset], (char)png[offset + 1], (char)png[offset + 2], (char)png[offset + 3] });
        }

        static uint ReadU32(byte[] bytes, int offset)
        {
            return ((uint)bytes[offset] << 24) | ((uint)bytes[offset + 1] << 16) | ((uint)bytes[offset + 2] << 8) | bytes[offset + 3];
        }

        static void WriteU32(byte[] bytes, int offset, uint value)
        {
            bytes[offset] = (byte)(value >> 24);
            bytes[offset + 1] = (byte)(value >> 16);
            bytes[offset + 2] = (byte)(value >> 8);
            bytes[offset + 3] = (byte)value;
        }
    }
}
