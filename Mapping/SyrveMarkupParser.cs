using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using Resto.Front.Api.EpsonRtFiscalPlugin.Protocol;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Mapping
{
    /// <summary>
    /// Converts SyrveFront Razor print markup (<see cref="XElement"/>) into Epson RT non-fiscal lines
    /// (<see cref="EpsonNonFiscalLine"/>) with font mapping (f0->1, f1->2, f2->4) and column alignment.
    /// </summary>
    internal static class SyrveMarkupParser
    {
        public static List<EpsonNonFiscalLine> Parse(XElement markup, int lineWidth)
        {
            var result = new List<EpsonNonFiscalLine>();
            if (markup == null)
                return result;

            var width = Math.Max(20, Math.Min(80, lineWidth > 0 ? lineWidth : 48));
            WalkNode(markup, currentFont: 1, width: width, output: result);
            return result;
        }

        private static void WalkNode(XNode node, int currentFont, int width, List<EpsonNonFiscalLine> output)
        {
            if (node is XText textNode)
            {
                AppendRawText(textNode.Value, currentFont, width, output);
                return;
            }

            var element = node as XElement;
            if (element == null)
                return;

            var tag = element.Name.LocalName.ToLowerInvariant();
            switch (tag)
            {
                case "doc":
                case "root":
                    foreach (var child in element.Nodes())
                        WalkNode(child, currentFont, width, output);
                    break;

                case "f0":
                    WalkChildren(element, 1, width, output);
                    break;

                case "f1":
                    WalkChildren(element, 2, width, output);
                    break;

                case "f2":
                    WalkChildren(element, 4, width, output);
                    break;

                case "center":
                    EmitAligned(ExtractPlainText(element), currentFont, width, Alignment.Center, output);
                    break;

                case "left":
                    EmitAligned(ExtractPlainText(element), currentFont, width, Alignment.Left, output);
                    break;

                case "right":
                    EmitAligned(ExtractPlainText(element), currentFont, width, Alignment.Right, output);
                    break;

                case "pair":
                    EmitPair(
                        element.Attribute("left")?.Value ?? string.Empty,
                        element.Attribute("right")?.Value ?? string.Empty,
                        currentFont,
                        width,
                        output);
                    break;

                case "line":
                    var symbols = element.Attribute("symbols")?.Value;
                    var fill = string.IsNullOrEmpty(symbols) ? '-' : symbols[0];
                    output.Add(new EpsonNonFiscalLine
                    {
                        Font = currentFont,
                        Text = new string(fill, width)
                    });
                    break;

                case "np":
                case "br":
                    output.Add(new EpsonNonFiscalLine
                    {
                        Font = currentFont,
                        Text = string.Empty
                    });
                    break;

                case "split":
                    EmitSplit(element, currentFont, width, output);
                    break;

                case "table":
                    EmitTable(element, currentFont, width, output);
                    break;

                case "papercut":
                case "bell":
                case "logo":
                    // Handled automatically by endNonFiscal or ignored in plain text mode
                    break;

                case "barcode":
                    var barcodeData = element.Attribute("data")?.Value ?? element.Value;
                    if (!string.IsNullOrWhiteSpace(barcodeData))
                        EmitAligned(barcodeData.Trim(), currentFont, width, Alignment.Center, output);
                    break;

                case "qrcode":
                    var qrData = element.Value;
                    if (!string.IsNullOrWhiteSpace(qrData))
                        EmitAligned(qrData.Trim(), currentFont, width, Alignment.Center, output);
                    break;

                default:
                    WalkChildren(element, currentFont, width, output);
                    break;
            }
        }

        private static void WalkChildren(XElement element, int font, int width, List<EpsonNonFiscalLine> output)
        {
            if (!element.HasElements)
            {
                AppendRawText(element.Value, font, width, output);
                return;
            }

            foreach (var child in element.Nodes())
                WalkNode(child, font, width, output);
        }

        private static void AppendRawText(string text, int font, int width, List<EpsonNonFiscalLine> output)
        {
            if (string.IsNullOrEmpty(text))
                return;

            var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n");
            var lines = normalized.Split('\n');

            foreach (var rawLine in lines)
            {
                if (rawLine.Length == 0 && lines.Length > 1)
                    continue;

                foreach (var wrapped in WrapLine(rawLine, width))
                {
                    output.Add(new EpsonNonFiscalLine
                    {
                        Font = font,
                        Text = wrapped
                    });
                }
            }
        }

        private static void EmitAligned(string text, int font, int width, Alignment alignment, List<EpsonNonFiscalLine> output)
        {
            var normalized = (text ?? string.Empty).Replace("\r\n", "\n").Replace("\r", "\n");
            foreach (var rawLine in normalized.Split('\n'))
            {
                foreach (var chunk in WrapLine(rawLine.Trim(), width))
                {
                    string formatted;
                    switch (alignment)
                    {
                        case Alignment.Center:
                            var leftPad = Math.Max(0, (width - chunk.Length) / 2);
                            formatted = new string(' ', leftPad) + chunk;
                            break;
                        case Alignment.Right:
                            formatted = chunk.PadLeft(width);
                            break;
                        default:
                            formatted = chunk;
                            break;
                    }

                    output.Add(new EpsonNonFiscalLine
                    {
                        Font = font,
                        Text = formatted
                    });
                }
            }
        }

        private static void EmitPair(string left, string right, int font, int width, List<EpsonNonFiscalLine> output)
        {
            left = (left ?? string.Empty).Trim();
            right = (right ?? string.Empty).Trim();

            if (left.Length + right.Length + 1 <= width)
            {
                var spaces = width - left.Length - right.Length;
                output.Add(new EpsonNonFiscalLine
                {
                    Font = font,
                    Text = left + new string(' ', spaces) + right
                });
                return;
            }

            var maxLeft = Math.Max(1, width - right.Length - 1);
            var truncatedLeft = left.Length > maxLeft ? left.Substring(0, maxLeft) : left;
            var pad = Math.Max(1, width - truncatedLeft.Length - right.Length);
            output.Add(new EpsonNonFiscalLine
            {
                Font = font,
                Text = truncatedLeft + new string(' ', pad) + right
            });
        }

        private static void EmitSplit(XElement splitElement, int font, int width, List<EpsonNonFiscalLine> output)
        {
            var parts = splitElement.Elements().Select(ExtractPlainText).ToList();
            if (parts.Count == 2)
            {
                EmitPair(parts[0], parts[1], font, width, output);
            }
            else if (parts.Count > 0)
            {
                AppendRawText(string.Join(" ", parts), font, width, output);
            }
        }

        private static void EmitTable(XElement tableElement, int font, int width, List<EpsonNonFiscalLine> output)
        {
            var cellsContainers = tableElement.Elements()
                .Where(e => string.Equals(e.Name.LocalName, "cells", StringComparison.OrdinalIgnoreCase))
                .ToList();

            foreach (var row in cellsContainers)
            {
                var cells = row.Elements().Select(ExtractPlainText).ToList();
                if (cells.Count == 0)
                    continue;

                if (cells.Count == 2)
                {
                    EmitPair(cells[0], cells[1], font, width, output);
                }
                else
                {
                    var sb = new StringBuilder();
                    var colWidth = Math.Max(4, width / cells.Count);
                    for (int i = 0; i < cells.Count; i++)
                    {
                        var val = cells[i].Trim();
                        if (val.Length > colWidth - 1 && i < cells.Count - 1)
                            val = val.Substring(0, colWidth - 1);
                        sb.Append(i == cells.Count - 1 ? val : val.PadRight(colWidth));
                    }

                    output.Add(new EpsonNonFiscalLine
                    {
                        Font = font,
                        Text = sb.ToString().Length > width ? sb.ToString().Substring(0, width) : sb.ToString()
                    });
                }
            }
        }

        private static string ExtractPlainText(XElement element)
        {
            return element?.Value?.Trim() ?? string.Empty;
        }

        private static IEnumerable<string> WrapLine(string line, int width)
        {
            if (string.IsNullOrEmpty(line))
            {
                yield return string.Empty;
                yield break;
            }

            if (line.Length <= width)
            {
                yield return line;
                yield break;
            }

            int pos = 0;
            while (pos < line.Length)
            {
                int len = Math.Min(width, line.Length - pos);
                yield return line.Substring(pos, len);
                pos += len;
            }
        }

        private enum Alignment
        {
            Left,
            Center,
            Right
        }
    }
}
