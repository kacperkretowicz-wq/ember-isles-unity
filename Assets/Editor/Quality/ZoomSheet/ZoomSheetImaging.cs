using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ember.Quality.ZoomSheet
{
    public static class ZoomSheetImaging
    {
        static readonly Color32 SafeAreaColor = new Color32(68, 220, 142, 255);
        static readonly Color32 HudColor = new Color32(255, 180, 55, 255);

        public static ZoomSheetImage DownsampleBox(
            Color32[] pixels,
            int width,
            int height,
            int divisor)
        {
            return DownsampleBox(new ZoomSheetImage(width, height, pixels), divisor);
        }

        public static byte[] DownsampleBox(
            byte[] rgba,
            int width,
            int height,
            int divisor,
            out int outputWidth,
            out int outputHeight)
        {
            var output = DownsampleBox(ZoomSheetImage.FromRgba(rgba, width, height), divisor);
            outputWidth = output.Width;
            outputHeight = output.Height;
            return output.ToRgba();
        }

        public static ZoomSheetImage DownsampleBox(ZoomSheetImage source, int divisor)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (divisor <= 0) throw new ArgumentException("Dzielnik pomniejszenia musi być dodatni");
            var width = Math.Max(1, (source.Width + divisor - 1) / divisor);
            var height = Math.Max(1, (source.Height + divisor - 1) / divisor);
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var fromX = x * divisor;
                var fromY = y * divisor;
                var toX = Math.Min(source.Width, fromX + divisor);
                var toY = Math.Min(source.Height, fromY + divisor);
                long red = 0;
                long green = 0;
                long blue = 0;
                long alpha = 0;
                var count = 0;
                for (var sourceY = fromY; sourceY < toY; sourceY++)
                for (var sourceX = fromX; sourceX < toX; sourceX++)
                {
                    var pixel = source.Pixels[sourceY * source.Width + sourceX];
                    red += pixel.r;
                    green += pixel.g;
                    blue += pixel.b;
                    alpha += pixel.a;
                    count++;
                }
                pixels[y * width + x] = new Color32(
                    RoundedAverage(red, count),
                    RoundedAverage(green, count),
                    RoundedAverage(blue, count),
                    RoundedAverage(alpha, count));
            }
            return new ZoomSheetImage(width, height, pixels);
        }

        public static ZoomSheetRect CalculateDeviceCrop(
            int sourceWidth,
            int sourceHeight,
            ZoomSheetDeviceProfile device,
            ZoomSheetFocus focus)
        {
            if (sourceWidth <= 0 || sourceHeight <= 0)
                throw new ArgumentException("Wymiary zrzutu muszą być dodatnie");
            if (device == null || device.width <= 0 || device.height <= 0)
                throw new ArgumentException("Profil urządzenia ma nieprawidłowe wymiary");

            var sourceAspect = (double)sourceWidth / sourceHeight;
            var deviceAspect = (double)device.width / device.height;
            int cropWidth;
            int cropHeight;
            if (sourceAspect > deviceAspect)
            {
                cropHeight = sourceHeight;
                cropWidth = Math.Max(1, (int)Math.Round(cropHeight * deviceAspect));
            }
            else
            {
                cropWidth = sourceWidth;
                cropHeight = Math.Max(1, (int)Math.Round(cropWidth / deviceAspect));
            }
            cropWidth = Math.Min(sourceWidth, cropWidth);
            cropHeight = Math.Min(sourceHeight, cropHeight);

            var centerX = focus.enabled ? focus.x : sourceWidth / 2;
            var centerY = focus.enabled ? focus.y : sourceHeight / 2;
            var x = Clamp(centerX - cropWidth / 2, 0, sourceWidth - cropWidth);
            var y = Clamp(centerY - cropHeight / 2, 0, sourceHeight - cropHeight);
            return new ZoomSheetRect(x, y, cropWidth, cropHeight);
        }

        public static ZoomSheetDeviceFrame RenderDevice(
            ZoomSheetImage source,
            ZoomSheetDeviceProfile device,
            int panelWidth,
            ZoomSheetFocus focus)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (panelWidth <= 0) throw new ArgumentException("Szerokość panelu musi być dodatnia");
            var crop = CalculateDeviceCrop(source.Width, source.Height, device, focus);
            var panelHeight = Math.Max(
                1,
                (int)Math.Round((double)panelWidth * device.height / device.width));
            var image = ResizeBilinear(source, crop, panelWidth, panelHeight);
            ApplyDeviceOverlay(image.Pixels, panelWidth, panelHeight, device);
            return new ZoomSheetDeviceFrame(image, crop);
        }

        public static ZoomSheetImage ResizeBilinear(
            ZoomSheetImage source,
            ZoomSheetRect crop,
            int outputWidth,
            int outputHeight)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (crop.width <= 0 || crop.height <= 0 ||
                crop.x < 0 || crop.y < 0 ||
                crop.Right > source.Width || crop.Bottom > source.Height)
                throw new ArgumentException("Kadr wykracza poza obraz źródłowy");
            if (outputWidth <= 0 || outputHeight <= 0)
                throw new ArgumentException("Wymiary wyjściowe muszą być dodatnie");

            var output = new Color32[outputWidth * outputHeight];
            for (var y = 0; y < outputHeight; y++)
            {
                var sourceY = crop.y + (y + 0.5) * crop.height / outputHeight - 0.5;
                var y0 = Clamp((int)Math.Floor(sourceY), crop.y, crop.Bottom - 1);
                var y1 = Clamp(y0 + 1, crop.y, crop.Bottom - 1);
                var fy = Clamp01(sourceY - Math.Floor(sourceY));
                for (var x = 0; x < outputWidth; x++)
                {
                    var sourceX = crop.x + (x + 0.5) * crop.width / outputWidth - 0.5;
                    var x0 = Clamp((int)Math.Floor(sourceX), crop.x, crop.Right - 1);
                    var x1 = Clamp(x0 + 1, crop.x, crop.Right - 1);
                    var fx = Clamp01(sourceX - Math.Floor(sourceX));
                    output[y * outputWidth + x] = Bilinear(
                        source.Pixels[y0 * source.Width + x0],
                        source.Pixels[y0 * source.Width + x1],
                        source.Pixels[y1 * source.Width + x0],
                        source.Pixels[y1 * source.Width + x1],
                        fx,
                        fy);
                }
            }
            return new ZoomSheetImage(outputWidth, outputHeight, output);
        }

        public static ZoomSheetComposition Compose(
            IList<ZoomSheetNamedImage> images,
            ZoomSheetOptions options)
        {
            if (images == null || images.Count == 0)
                throw new ArgumentException("Arkusz wymaga co najmniej jednego panelu");
            options = options ?? new ZoomSheetOptions();
            ValidateLayoutOptions(options);

            var rows = (images.Count + options.sheetColumns - 1) / options.sheetColumns;
            var rowWidths = new int[rows];
            var rowHeights = new int[rows];
            for (var index = 0; index < images.Count; index++)
            {
                if (images[index] == null || images[index].Image == null)
                    throw new ArgumentException("Panel nie może być pusty");
                var row = index / options.sheetColumns;
                var column = index % options.sheetColumns;
                if (column > 0) rowWidths[row] += options.sheetGap;
                rowWidths[row] += images[index].Image.Width + 2 * options.panelBorder;
                rowHeights[row] = Math.Max(
                    rowHeights[row],
                    images[index].Image.Height + 2 * options.panelBorder);
            }

            var sheetWidth = 2 * options.sheetMargin;
            foreach (var width in rowWidths) sheetWidth = Math.Max(sheetWidth, width + 2 * options.sheetMargin);
            var sheetHeight = 2 * options.sheetMargin;
            for (var row = 0; row < rows; row++)
            {
                if (row > 0) sheetHeight += options.sheetGap;
                sheetHeight += rowHeights[row];
            }

            var background = new Color32(55, 53, 50, 255);
            var pixels = new Color32[sheetWidth * sheetHeight];
            for (var index = 0; index < pixels.Length; index++) pixels[index] = background;
            var panels = new List<ZoomSheetPanel>(images.Count);
            var y = options.sheetMargin;
            for (var row = 0; row < rows; row++)
            {
                var x = options.sheetMargin;
                var first = row * options.sheetColumns;
                var last = Math.Min(images.Count, first + options.sheetColumns);
                for (var index = first; index < last; index++)
                {
                    var named = images[index];
                    var outerWidth = named.Image.Width + 2 * options.panelBorder;
                    var outerHeight = named.Image.Height + 2 * options.panelBorder;
                    FillRect(
                        pixels,
                        sheetWidth,
                        sheetHeight,
                        new ZoomSheetRect(x, y, outerWidth, outerHeight),
                        named.FrameColor);
                    Blit(
                        pixels,
                        sheetWidth,
                        sheetHeight,
                        named.Image,
                        x + options.panelBorder,
                        y + options.panelBorder);
                    panels.Add(new ZoomSheetPanel
                    {
                        name = named.Name,
                        rect = new ZoomSheetRect(x, y, outerWidth, outerHeight),
                        sourceCrop = named.SourceCrop,
                        scale = named.Scale
                    });
                    x += outerWidth + options.sheetGap;
                }
                y += rowHeights[row] + options.sheetGap;
            }
            return new ZoomSheetComposition(
                new ZoomSheetImage(sheetWidth, sheetHeight, pixels),
                panels.ToArray());
        }

        public static Color32 FrameColor(ZoomSheetVerdict verdict)
        {
            if (verdict == ZoomSheetVerdict.Fail) return new Color32(224, 69, 65, 255);
            if (verdict == ZoomSheetVerdict.Warn) return new Color32(244, 177, 54, 255);
            return new Color32(66, 190, 126, 255);
        }

        static void ApplyDeviceOverlay(
            Color32[] pixels,
            int width,
            int height,
            ZoomSheetDeviceProfile device)
        {
            var safeTop = Clamp(
                (int)Math.Round((double)device.safeTop * height / device.height),
                0,
                height);
            var safeBottom = Clamp(
                height - (int)Math.Round((double)device.safeBottom * height / device.height),
                0,
                height);
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                if (y >= safeTop && y < safeBottom) continue;
                var index = y * width + x;
                pixels[index] = Overlay(pixels[index], new Color32(0, 0, 0, 255), 0.42f);
            }

            var safe = new ZoomSheetRect(0, safeTop, width, Math.Max(0, safeBottom - safeTop));
            DrawOutline(pixels, width, height, safe, SafeAreaColor, 2);

            var hudHeight = Math.Max(1, (int)Math.Round(height * device.hudFraction));
            DrawOutline(
                pixels,
                width,
                height,
                new ZoomSheetRect(0, 0, width, hudHeight),
                HudColor,
                2);
            DrawOutline(
                pixels,
                width,
                height,
                new ZoomSheetRect(0, height - hudHeight, width, hudHeight),
                HudColor,
                2);

            if (device.cutoutHeight <= 0) return;
            var cutout = new ZoomSheetRect(
                (int)Math.Round(width * 0.33),
                0,
                Math.Max(1, (int)Math.Round(width * 0.34)),
                Math.Max(1, (int)Math.Round((double)device.cutoutHeight * height / device.height)));
            FillRect(pixels, width, height, cutout, new Color32(0, 0, 0, 255));
        }

        static Color32 Bilinear(
            Color32 topLeft,
            Color32 topRight,
            Color32 bottomLeft,
            Color32 bottomRight,
            double fx,
            double fy)
        {
            return new Color32(
                Interpolate(topLeft.r, topRight.r, bottomLeft.r, bottomRight.r, fx, fy),
                Interpolate(topLeft.g, topRight.g, bottomLeft.g, bottomRight.g, fx, fy),
                Interpolate(topLeft.b, topRight.b, bottomLeft.b, bottomRight.b, fx, fy),
                Interpolate(topLeft.a, topRight.a, bottomLeft.a, bottomRight.a, fx, fy));
        }

        static byte Interpolate(
            byte topLeft,
            byte topRight,
            byte bottomLeft,
            byte bottomRight,
            double fx,
            double fy)
        {
            var top = topLeft * (1d - fx) + topRight * fx;
            var bottom = bottomLeft * (1d - fx) + bottomRight * fx;
            return (byte)Clamp((int)Math.Round(top * (1d - fy) + bottom * fy), 0, 255);
        }

        static byte RoundedAverage(long sum, int count)
        {
            return (byte)((sum + count / 2) / count);
        }

        static Color32 Overlay(Color32 background, Color32 foreground, float alpha)
        {
            return new Color32(
                (byte)Math.Round(background.r * (1f - alpha) + foreground.r * alpha),
                (byte)Math.Round(background.g * (1f - alpha) + foreground.g * alpha),
                (byte)Math.Round(background.b * (1f - alpha) + foreground.b * alpha),
                255);
        }

        static void DrawOutline(
            Color32[] pixels,
            int width,
            int height,
            ZoomSheetRect rect,
            Color32 color,
            int thickness)
        {
            if (rect.width <= 0 || rect.height <= 0) return;
            for (var offset = 0; offset < thickness; offset++)
            {
                var left = rect.x + offset;
                var right = rect.Right - 1 - offset;
                var top = rect.y + offset;
                var bottom = rect.Bottom - 1 - offset;
                for (var x = left; x <= right; x++)
                {
                    Paint(pixels, width, height, x, top, color);
                    Paint(pixels, width, height, x, bottom, color);
                }
                for (var y = top; y <= bottom; y++)
                {
                    Paint(pixels, width, height, left, y, color);
                    Paint(pixels, width, height, right, y, color);
                }
            }
        }

        static void FillRect(
            Color32[] pixels,
            int width,
            int height,
            ZoomSheetRect rect,
            Color32 color)
        {
            var fromX = Clamp(rect.x, 0, width);
            var toX = Clamp(rect.Right, 0, width);
            var fromY = Clamp(rect.y, 0, height);
            var toY = Clamp(rect.Bottom, 0, height);
            for (var y = fromY; y < toY; y++)
            for (var x = fromX; x < toX; x++)
                pixels[y * width + x] = color;
        }

        static void Blit(
            Color32[] destination,
            int destinationWidth,
            int destinationHeight,
            ZoomSheetImage source,
            int targetX,
            int targetY)
        {
            for (var y = 0; y < source.Height; y++)
            {
                var destinationY = targetY + y;
                if (destinationY < 0 || destinationY >= destinationHeight) continue;
                for (var x = 0; x < source.Width; x++)
                {
                    var destinationX = targetX + x;
                    if (destinationX < 0 || destinationX >= destinationWidth) continue;
                    destination[destinationY * destinationWidth + destinationX] =
                        source.Pixels[y * source.Width + x];
                }
            }
        }

        static void Paint(
            Color32[] pixels,
            int width,
            int height,
            int x,
            int y,
            Color32 color)
        {
            if (x < 0 || x >= width || y < 0 || y >= height) return;
            pixels[y * width + x] = color;
        }

        static void ValidateLayoutOptions(ZoomSheetOptions options)
        {
            if (options.sheetColumns <= 0 || options.sheetGap < 0 ||
                options.sheetMargin < 0 || options.panelBorder <= 0)
                throw new ArgumentException("Nieprawidłowe parametry siatki arkusza");
        }

        static int Clamp(int value, int minimum, int maximum)
        {
            return Math.Max(minimum, Math.Min(maximum, value));
        }

        static double Clamp01(double value)
        {
            return Math.Max(0d, Math.Min(1d, value));
        }
    }
}
