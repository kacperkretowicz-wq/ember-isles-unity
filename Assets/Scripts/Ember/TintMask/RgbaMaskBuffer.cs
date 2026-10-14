using System;

namespace Ember.TintMask
{
    /// <summary>
    /// Lossless mask pixels ready to store as PNG. No sRGB curve and no premultiplication.
    /// Sprite alpha is a separate row, even when the mask weight in A is zero or full.
    /// </summary>
    public sealed class RgbaMaskBuffer
    {
        public readonly RgbaMaskMetadata Metadata;
        public readonly byte[] Pixels;
        public readonly byte[] SpriteAlpha;

        RgbaMaskBuffer(RgbaMaskMetadata metadata, byte[] pixels, byte[] spriteAlpha)
        {
            Metadata = metadata;
            Pixels = pixels;
            SpriteAlpha = spriteAlpha;
        }

        public static RgbaMaskBuffer FromRaw(RgbaMaskMetadata metadata, byte[] rgba)
        {
            return FromPayload(metadata, rgba, false, null);
        }

        public static RgbaMaskBuffer FromTintPng(RgbaMaskMetadata metadata, byte[] png)
        {
            return FromPayload(metadata, png, true, null);
        }

        public static RgbaMaskBuffer WithSprite(RgbaMaskMetadata metadata, byte[] mask, byte[] spriteRgba, bool maskIsPng)
        {
            return FromPayload(metadata, mask, maskIsPng, spriteRgba);
        }

        public byte[] ToPng()
        {
            return TintPng.Encode(Metadata.Width, Metadata.Height, Pixels);
        }

        static RgbaMaskBuffer FromPayload(RgbaMaskMetadata metadata, byte[] payload, bool png, byte[] spriteRgba)
        {
            if (metadata == null) throw new ArgumentException("Brak metadanych maski");
            var pixels = png ? TintPng.Decode(payload, metadata.Width, metadata.Height) : CopyRaw(metadata, payload);
            if (pixels.Length != metadata.Width * metadata.Height * 4)
                throw new ArgumentException("Nieprawidłowa długość RGBA maski");
            byte[] alpha = null;
            if (spriteRgba != null)
            {
                var count = metadata.Width * metadata.Height;
                if (spriteRgba.Length != count * 4) throw new ArgumentException("Niezgodne wymiary sprite'u i maski");
                alpha = new byte[count];
                for (var i = 0; i < count; i++) alpha[i] = spriteRgba[i * 4 + 3];
            }
            return new RgbaMaskBuffer(metadata, pixels, alpha);
        }

        static byte[] CopyRaw(RgbaMaskMetadata metadata, byte[] rgba)
        {
            if (rgba == null || rgba.Length != metadata.PayloadBytes)
                throw new ArgumentException("Nieprawidłowa długość RGBA maski");
            var copy = new byte[rgba.Length];
            Buffer.BlockCopy(rgba, 0, copy, 0, rgba.Length);
            return copy;
        }
    }
}
