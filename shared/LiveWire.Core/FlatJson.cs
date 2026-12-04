using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LiveWire.Core
{
    /// <summary>
    /// Tiny JSON helper with zero dependencies.
    /// Writes the ten-field signal payload and parses a flat object of string/number/bool values.
    /// Culture-invariant numbers so European locales cannot break the wire format.
    /// </summary>
    public static class FlatJson
    {
        public static string SerializeSignal(SignalPayload payload)
        {
            if (payload == null)
            {
                throw new ArgumentNullException(nameof(payload));
            }

            var sb = new StringBuilder(256);
            sb.Append('{');
            WriteString(sb, "platform", payload.Platform, first: true);
            WriteString(sb, "symbol", payload.Symbol, first: false);
            WriteString(sb, "timeframe", payload.Timeframe, first: false);
            WriteString(sb, "direction", payload.Direction, first: false);
            WriteNumber(sb, "price", payload.Price);
            WriteNumber(sb, "ema20", payload.Ema20);
            WriteNumber(sb, "ema50", payload.Ema50);
            WriteString(sb, "barTimeUtc", FormatUtc(payload.BarTimeUtc), first: false);
            WriteString(sb, "sentAtUtc", FormatUtc(payload.SentAtUtc), first: false);
            WriteString(sb, "indicatorVersion", payload.IndicatorVersion, first: false);
            sb.Append('}');
            return sb.ToString();
        }

        /// <summary>
        /// Parse a flat JSON object. Values become string, long/double (as double), or bool.
        /// Nested objects/arrays are rejected. Returns false on malformed input.
        /// </summary>
        public static bool TryParseObject(string json, out Dictionary<string, object> values)
        {
            values = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            var map = new Dictionary<string, object>(StringComparer.Ordinal);
            int i = 0;
            SkipWs(json, ref i);
            if (i >= json.Length || json[i] != '{')
            {
                return false;
            }

            i++;
            SkipWs(json, ref i);

            if (i < json.Length && json[i] == '}')
            {
                values = map;
                return true;
            }

            while (i < json.Length)
            {
                SkipWs(json, ref i);
                string key;
                if (!TryReadString(json, ref i, out key))
                {
                    return false;
                }

                SkipWs(json, ref i);
                if (i >= json.Length || json[i] != ':')
                {
                    return false;
                }

                i++;
                SkipWs(json, ref i);

                object value;
                if (!TryReadValue(json, ref i, out value))
                {
                    return false;
                }

                map[key] = value;

                SkipWs(json, ref i);
                if (i >= json.Length)
                {
                    return false;
                }

                if (json[i] == ',')
                {
                    i++;
                    continue;
                }

                if (json[i] == '}')
                {
                    i++;
                    SkipWs(json, ref i);
                    // Trailing junk after the object is malformed.
                    if (i != json.Length)
                    {
                        return false;
                    }

                    values = map;
                    return true;
                }

                return false;
            }

            return false;
        }

        public static string EscapeString(string value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            var sb = new StringBuilder(value.Length + 8);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '\\':
                        sb.Append("\\\\");
                        break;
                    case '"':
                        sb.Append("\\\"");
                        break;
                    case '\b':
                        sb.Append("\\b");
                        break;
                    case '\f':
                        sb.Append("\\f");
                        break;
                    case '\n':
                        sb.Append("\\n");
                        break;
                    case '\r':
                        sb.Append("\\r");
                        break;
                    case '\t':
                        sb.Append("\\t");
                        break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u");
                            sb.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }

                        break;
                }
            }

            return sb.ToString();
        }

        public static string FormatNumber(double value)
        {
            // "R" round-trip with invariant culture — never use a comma decimal separator.
            return value.ToString("G17", CultureInfo.InvariantCulture);
        }

        public static string FormatUtc(DateTime utc)
        {
            DateTime asUtc = utc.Kind == DateTimeKind.Utc
                ? utc
                : DateTime.SpecifyKind(utc, DateTimeKind.Utc);

            // Prefer milliseconds when present so sentAtUtc keeps sub-second precision.
            if (asUtc.Millisecond != 0)
            {
                return asUtc.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
            }

            return asUtc.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        }

        private static void WriteString(StringBuilder sb, string name, string value, bool first)
        {
            if (!first)
            {
                sb.Append(',');
            }

            sb.Append('"');
            sb.Append(name);
            sb.Append("\":\"");
            sb.Append(EscapeString(value ?? string.Empty));
            sb.Append('"');
        }

        private static void WriteNumber(StringBuilder sb, string name, double value)
        {
            sb.Append(',');
            sb.Append('"');
            sb.Append(name);
            sb.Append("\":");
            sb.Append(FormatNumber(value));
        }

        private static void SkipWs(string json, ref int i)
        {
            while (i < json.Length)
            {
                char c = json[i];
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n')
                {
                    i++;
                    continue;
                }

                break;
            }
        }

        private static bool TryReadString(string json, ref int i, out string value)
        {
            value = null;
            if (i >= json.Length || json[i] != '"')
            {
                return false;
            }

            i++;
            var sb = new StringBuilder();
            while (i < json.Length)
            {
                char c = json[i++];
                if (c == '"')
                {
                    value = sb.ToString();
                    return true;
                }

                if (c == '\\')
                {
                    if (i >= json.Length)
                    {
                        return false;
                    }

                    char esc = json[i++];
                    switch (esc)
                    {
                        case '"':
                        case '\\':
                        case '/':
                            sb.Append(esc);
                            break;
                        case 'b':
                            sb.Append('\b');
                            break;
                        case 'f':
                            sb.Append('\f');
                            break;
                        case 'n':
                            sb.Append('\n');
                            break;
                        case 'r':
                            sb.Append('\r');
                            break;
                        case 't':
                            sb.Append('\t');
                            break;
                        case 'u':
                            if (i + 3 >= json.Length)
                            {
                                return false;
                            }

                            int code;
                            if (!int.TryParse(json.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                            {
                                return false;
                            }

                            sb.Append((char)code);
                            i += 4;
                            break;
                        default:
                            return false;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }

            return false;
        }

        private static bool TryReadValue(string json, ref int i, out object value)
        {
            value = null;
            if (i >= json.Length)
            {
                return false;
            }

            char c = json[i];
            if (c == '"')
            {
                string s;
                if (!TryReadString(json, ref i, out s))
                {
                    return false;
                }

                value = s;
                return true;
            }

            if (c == 't' || c == 'f')
            {
                return TryReadBool(json, ref i, out value);
            }

            if (c == 'n')
            {
                // null — store as null reference; callers treat missing vs null similarly.
                if (i + 3 < json.Length
                    && json[i] == 'n' && json[i + 1] == 'u' && json[i + 2] == 'l' && json[i + 3] == 'l')
                {
                    i += 4;
                    value = null;
                    return true;
                }

                return false;
            }

            if (c == '-' || (c >= '0' && c <= '9'))
            {
                return TryReadNumber(json, ref i, out value);
            }

            // Nested object/array not supported.
            return false;
        }

        private static bool TryReadBool(string json, ref int i, out object value)
        {
            value = null;
            if (i + 3 < json.Length
                && json[i] == 't' && json[i + 1] == 'r' && json[i + 2] == 'u' && json[i + 3] == 'e')
            {
                i += 4;
                value = true;
                return true;
            }

            if (i + 4 < json.Length
                && json[i] == 'f' && json[i + 1] == 'a' && json[i + 2] == 'l' && json[i + 3] == 's' && json[i + 4] == 'e')
            {
                i += 5;
                value = false;
                return true;
            }

            return false;
        }

        private static bool TryReadNumber(string json, ref int i, out object value)
        {
            value = null;
            int start = i;
            if (json[i] == '-')
            {
                i++;
            }

            if (i >= json.Length || json[i] < '0' || json[i] > '9')
            {
                return false;
            }

            while (i < json.Length && json[i] >= '0' && json[i] <= '9')
            {
                i++;
            }

            if (i < json.Length && json[i] == '.')
            {
                i++;
                if (i >= json.Length || json[i] < '0' || json[i] > '9')
                {
                    return false;
                }

                while (i < json.Length && json[i] >= '0' && json[i] <= '9')
                {
                    i++;
                }
            }

            if (i < json.Length && (json[i] == 'e' || json[i] == 'E'))
            {
                i++;
                if (i < json.Length && (json[i] == '+' || json[i] == '-'))
                {
                    i++;
                }

                if (i >= json.Length || json[i] < '0' || json[i] > '9')
                {
                    return false;
                }

                while (i < json.Length && json[i] >= '0' && json[i] <= '9')
                {
                    i++;
                }
            }

            string numberText = json.Substring(start, i - start);
            double d;
            if (!double.TryParse(numberText, NumberStyles.Float, CultureInfo.InvariantCulture, out d))
            {
                return false;
            }

            value = d;
            return true;
        }
    }
}
