using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CoopBridge.Core.Parsing
{
    internal sealed class MinimalJsonReader
    {
        private readonly string _text;
        private int _index;

        private MinimalJsonReader(string text)
        {
            _text = text;
            _index = 0;
        }

        public static bool TryParseObject(string json, out Dictionary<string, object> result, out string error)
        {
            result = null;
            error = string.Empty;

            if (string.IsNullOrEmpty(json))
            {
                error = "JSON content is empty.";
                return false;
            }

            try
            {
                MinimalJsonReader reader = new MinimalJsonReader(json);
                object parsed = reader.ReadValue();
                reader.SkipWhitespace();
                if (reader._index != reader._text.Length)
                {
                    error = "Unexpected trailing characters after JSON object.";
                    return false;
                }

                Dictionary<string, object> dict = parsed as Dictionary<string, object>;
                if (dict == null)
                {
                    error = "JSON root must be an object.";
                    return false;
                }

                result = dict;
                return true;
            }
            catch (FormatException ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static bool IsNumberStart(char ch)
        {
            return ch == '-' || (ch >= '0' && ch <= '9');
        }

        private object ReadValue()
        {
            SkipWhitespace();
            if (_index >= _text.Length)
            {
                throw new FormatException("Unexpected end of JSON input.");
            }

            char ch = _text[_index];
            if (ch == '{') return ReadObject();
            if (ch == '"') return ReadString();
            if (ch == 't' || ch == 'f') return ReadBoolean();
            if (ch == 'n') return ReadNull();
            if (IsNumberStart(ch)) return ReadInteger();

            throw new FormatException("Unsupported JSON token at position " + _index + ".");
        }

        private Dictionary<string, object> ReadObject()
        {
            Dictionary<string, object> obj = new Dictionary<string, object>(StringComparer.Ordinal);
            _index++; // '{'
            SkipWhitespace();

            if (Peek('}'))
            {
                _index++;
                return obj;
            }

            while (true)
            {
                SkipWhitespace();
                if (!Peek('"'))
                {
                    throw new FormatException("Expected property name string at position " + _index + ".");
                }

                string key = ReadString();
                SkipWhitespace();
                Expect(':');
                obj[key] = ReadValue();
                SkipWhitespace();

                if (Peek(','))
                {
                    _index++;
                    continue;
                }

                if (Peek('}'))
                {
                    _index++;
                    return obj;
                }

                throw new FormatException("Expected ',' or '}' at position " + _index + ".");
            }
        }

        private string ReadString()
        {
            Expect('"');
            StringBuilder sb = new StringBuilder();
            while (_index < _text.Length)
            {
                char ch = _text[_index++];
                if (ch == '"') return sb.ToString();
                if (ch == '\\')
                {
                    sb.Append(ReadEscape());
                    continue;
                }
                sb.Append(ch);
            }

            throw new FormatException("Unterminated JSON string.");
        }

        private char ReadEscape()
        {
            if (_index >= _text.Length)
            {
                throw new FormatException("Unterminated escape sequence.");
            }

            char esc = _text[_index++];
            switch (esc)
            {
                case '"': return '"';
                case '\\': return '\\';
                case '/': return '/';
                case 'b': return '\b';
                case 'f': return '\f';
                case 'n': return '\n';
                case 'r': return '\r';
                case 't': return '\t';
                default:
                    throw new FormatException("Unsupported escape sequence '\\" + esc + "'.");
            }
        }

        private bool ReadBoolean()
        {
            if (MatchLiteral("true")) return true;
            if (MatchLiteral("false")) return false;
            throw new FormatException("Invalid boolean literal at position " + _index + ".");
        }

        private object ReadNull()
        {
            if (MatchLiteral("null")) return null;
            throw new FormatException("Invalid null literal at position " + _index + ".");
        }

        private int ReadInteger()
        {
            int start = _index;
            if (Peek('-')) _index++;

            while (_index < _text.Length && _text[_index] >= '0' && _text[_index] <= '9')
            {
                _index++;
            }

            string token = _text.Substring(start, _index - start);
            int parsed;
            if (!int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                throw new FormatException("Invalid integer '" + token + "'.");
            }

            return parsed;
        }

        private bool MatchLiteral(string literal)
        {
            if (_index + literal.Length > _text.Length) return false;
            if (string.Compare(_text, _index, literal, 0, literal.Length, StringComparison.Ordinal) != 0)
            {
                return false;
            }

            _index += literal.Length;
            return true;
        }

        private void SkipWhitespace()
        {
            while (_index < _text.Length && char.IsWhiteSpace(_text[_index]))
            {
                _index++;
            }
        }

        private bool Peek(char expected)
        {
            return _index < _text.Length && _text[_index] == expected;
        }

        private void Expect(char expected)
        {
            if (!Peek(expected))
            {
                throw new FormatException("Expected '" + expected + "' at position " + _index + ".");
            }

            _index++;
        }
    }
}
