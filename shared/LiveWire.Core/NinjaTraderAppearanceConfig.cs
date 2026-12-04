using System;
using System.Collections.Generic;
using System.Globalization;

namespace LiveWire.Core
{
    /// <summary>
    /// Remote appearance settings for the NinjaTrader indicator (GET /api/v1/config/ninjatrader).
    /// Invalid fields are rejected one-by-one; previous values are kept.
    /// </summary>
    public sealed class NinjaTraderAppearanceConfig
    {
        public string Ema20Color { get; set; }
        public string Ema50Color { get; set; }
        public int LineThickness { get; set; }
        public string BullishArrowColor { get; set; }
        public string BearishArrowColor { get; set; }
        public bool ShowArrows { get; set; }
        public int Version { get; set; }
        public int PollSeconds { get; set; }

        public NinjaTraderAppearanceConfig()
        {
            Ema20Color = "#1E90FF";
            Ema50Color = "#FF8C00";
            LineThickness = 2;
            BullishArrowColor = "#00C853";
            BearishArrowColor = "#D50000";
            ShowArrows = true;
            Version = 1;
            PollSeconds = 30;
        }

        public static NinjaTraderAppearanceConfig CreateDefaults()
        {
            return new NinjaTraderAppearanceConfig();
        }

        /// <summary>
        /// Merge validated fields from a flat JSON map onto a copy of <paramref name="previous"/>.
        /// </summary>
        public static NinjaTraderAppearanceConfig ApplyValidated(
            NinjaTraderAppearanceConfig previous,
            IDictionary<string, object> map)
        {
            var next = Clone(previous ?? CreateDefaults());
            if (map == null)
            {
                return next;
            }

            string color;
            if (TryGetString(map, "ema20Color", out color) && IsValidHexColor(color))
            {
                next.Ema20Color = NormalizeHex(color);
            }

            if (TryGetString(map, "ema50Color", out color) && IsValidHexColor(color))
            {
                next.Ema50Color = NormalizeHex(color);
            }

            if (TryGetString(map, "bullishArrowColor", out color) && IsValidHexColor(color))
            {
                next.BullishArrowColor = NormalizeHex(color);
            }

            if (TryGetString(map, "bearishArrowColor", out color) && IsValidHexColor(color))
            {
                next.BearishArrowColor = NormalizeHex(color);
            }

            int thickness;
            if (TryGetInt(map, "lineThickness", out thickness) && thickness >= 1 && thickness <= 6)
            {
                next.LineThickness = thickness;
            }

            bool show;
            if (TryGetBool(map, "showArrows", out show))
            {
                next.ShowArrows = show;
            }

            int version;
            if (TryGetInt(map, "version", out version) && version > 0)
            {
                next.Version = version;
            }

            int poll;
            if (TryGetInt(map, "pollSeconds", out poll) && poll >= 5 && poll <= 3600)
            {
                next.PollSeconds = poll;
            }

            return next;
        }

        public static bool IsValidHexColor(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string hex = value.Trim();
            if (hex.StartsWith("#", StringComparison.Ordinal))
            {
                hex = hex.Substring(1);
            }

            if (hex.Length != 6)
            {
                return false;
            }

            for (int i = 0; i < hex.Length; i++)
            {
                char c = hex[i];
                bool ok = (c >= '0' && c <= '9')
                    || (c >= 'a' && c <= 'f')
                    || (c >= 'A' && c <= 'F');
                if (!ok)
                {
                    return false;
                }
            }

            return true;
        }

        public static string NormalizeHex(string value)
        {
            string hex = value.Trim();
            if (!hex.StartsWith("#", StringComparison.Ordinal))
            {
                hex = "#" + hex;
            }

            return hex.ToUpperInvariant();
        }

        public static NinjaTraderAppearanceConfig Clone(NinjaTraderAppearanceConfig source)
        {
            var c = CreateDefaults();
            if (source == null)
            {
                return c;
            }

            c.Ema20Color = source.Ema20Color;
            c.Ema50Color = source.Ema50Color;
            c.LineThickness = source.LineThickness;
            c.BullishArrowColor = source.BullishArrowColor;
            c.BearishArrowColor = source.BearishArrowColor;
            c.ShowArrows = source.ShowArrows;
            c.Version = source.Version;
            c.PollSeconds = source.PollSeconds;
            return c;
        }

        private static bool TryGetString(IDictionary<string, object> map, string key, out string value)
        {
            value = null;
            object raw;
            if (!map.TryGetValue(key, out raw) || raw == null)
            {
                return false;
            }

            value = Convert.ToString(raw, CultureInfo.InvariantCulture);
            return !string.IsNullOrWhiteSpace(value);
        }

        private static bool TryGetInt(IDictionary<string, object> map, string key, out int value)
        {
            value = 0;
            object raw;
            if (!map.TryGetValue(key, out raw) || raw == null)
            {
                return false;
            }

            if (raw is double)
            {
                double d = (double)raw;
                if (Math.Abs(d - Math.Round(d)) > double.Epsilon)
                {
                    return false;
                }

                value = (int)Math.Round(d);
                return true;
            }

            return int.TryParse(Convert.ToString(raw, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        private static bool TryGetBool(IDictionary<string, object> map, string key, out bool value)
        {
            value = false;
            object raw;
            if (!map.TryGetValue(key, out raw) || raw == null)
            {
                return false;
            }

            if (raw is bool)
            {
                value = (bool)raw;
                return true;
            }

            return bool.TryParse(Convert.ToString(raw, CultureInfo.InvariantCulture), out value);
        }
    }
}
