using System;
using System.Globalization;
using System.Text;

namespace LiveWire.Core
{
    /// <summary>
    /// Normalises platform period descriptions to the wire form: number + unit.
    /// Units: s m h D W t (ticks) v (volume) r (range).
    /// </summary>
    public static class TimeframeFormat
    {
        private static readonly char[] AllowedUnits = { 's', 'm', 'h', 'D', 'W', 't', 'v', 'r' };

        /// <summary>
        /// Build a normalised timeframe string, e.g. Format(1, 'm') → "1m".
        /// Returns null when the unit is not allowed or the value is not positive.
        /// </summary>
        public static string Format(int value, char unit)
        {
            if (value <= 0)
            {
                return null;
            }

            if (!IsAllowedUnit(unit))
            {
                return null;
            }

            return value.ToString(CultureInfo.InvariantCulture) + unit;
        }

        /// <summary>
        /// Accept an already-normalised string (e.g. "15m", "500t") or reject it.
        /// Trims whitespace; does not invent units the platform did not provide.
        /// </summary>
        public static bool TryNormalize(string input, out string normalised)
        {
            normalised = null;
            if (string.IsNullOrWhiteSpace(input))
            {
                return false;
            }

            string trimmed = input.Trim();
            if (trimmed.Length < 2)
            {
                return false;
            }

            char unit = trimmed[trimmed.Length - 1];
            if (!IsAllowedUnit(unit))
            {
                return false;
            }

            string numberPart = trimmed.Substring(0, trimmed.Length - 1);
            int value;
            if (!int.TryParse(numberPart, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                return false;
            }

            if (value <= 0)
            {
                return false;
            }

            normalised = Format(value, unit);
            return normalised != null;
        }

        public static bool IsAllowedUnit(char unit)
        {
            for (int i = 0; i < AllowedUnits.Length; i++)
            {
                if (AllowedUnits[i] == unit)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Human-readable list of units for error messages / docs.</summary>
        public static string AllowedUnitsDescription()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < AllowedUnits.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append(' ');
                }

                sb.Append(AllowedUnits[i]);
            }

            return sb.ToString();
        }
    }
}
