using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LayerLatte
{
    public static class JsonMini
    {
        public static object Parse(string json)
        {
            var p = new Parser(json);
            var value = p.ReadValue();
            p.Skip();
            return value;
        }

        sealed class Parser
        {
            readonly string s;
            int i;

            public Parser(string source) { s = source; }

            public void Skip()
            {
                while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
            }

            public object ReadValue()
            {
                Skip();
                if (i >= s.Length) throw new System.Exception("Unexpected end of JSON");
                char c = s[i];
                if (c == '{') return ReadObject();
                if (c == '[') return ReadArray();
                if (c == '"') return ReadString();
                if (c == 't') { i += 4; return true; }
                if (c == 'f') { i += 5; return false; }
                if (c == 'n') { i += 4; return null; }
                return ReadNumber();
            }

            Dictionary<string, object> ReadObject()
            {
                var map = new Dictionary<string, object>();
                i++;
                Skip();
                if (i < s.Length && s[i] == '}') { i++; return map; }
                while (true)
                {
                    Skip();
                    string key = ReadString();
                    Skip();
                    i++;
                    map[key] = ReadValue();
                    Skip();
                    if (s[i] == '}') { i++; break; }
                    i++;
                }
                return map;
            }

            List<object> ReadArray()
            {
                var list = new List<object>();
                i++;
                Skip();
                if (i < s.Length && s[i] == ']') { i++; return list; }
                while (true)
                {
                    list.Add(ReadValue());
                    Skip();
                    if (s[i] == ']') { i++; break; }
                    i++;
                }
                return list;
            }

            string ReadString()
            {
                i++;
                var sb = new StringBuilder();
                while (i < s.Length)
                {
                    char c = s[i++];
                    if (c == '"') break;
                    if (c == '\\')
                    {
                        char e = s[i++];
                        switch (e)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                int code = int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                                sb.Append((char)code);
                                i += 4;
                                break;
                        }
                    }
                    else sb.Append(c);
                }
                return sb.ToString();
            }

            double ReadNumber()
            {
                int start = i;
                if (s[i] == '-') i++;
                while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.' || s[i] == 'e' || s[i] == 'E' || s[i] == '+')) i++;
                return double.Parse(s.Substring(start, i - start), CultureInfo.InvariantCulture);
            }
        }
    }
}
