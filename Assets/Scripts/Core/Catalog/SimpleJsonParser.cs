using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace FPS.Core.Catalog
{
    /// <summary>
    /// Lightweight, zero-dependency, IL2CPP-safe JSON parser for pure C# FPS.Core catalogs.
    /// Produces Dictionary&lt;string, object&gt;, List&lt;object&gt;, string, double, bool, and null.
    /// </summary>
    public static class SimpleJsonParser
    {
        public static object Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new FormatException("JSON input cannot be null or empty.");
            }

            var parser = new Parser(json);
            object value = parser.ParseValue();
            parser.SkipWhitespace();
            if (!parser.IsAtEnd)
            {
                throw new FormatException($"Unexpected trailing character '{parser.CurrentChar}' at position {parser.Position}.");
            }

            return value;
        }

        public static Dictionary<string, object> ParseObject(string json)
        {
            if (Parse(json) is Dictionary<string, object> obj)
            {
                return obj;
            }

            throw new FormatException("Expected top-level JSON object.");
        }

        private sealed class Parser
        {
            private readonly string _json;
            private int _index;

            public int Position => _index;
            public bool IsAtEnd => _index >= _json.Length;
            public char CurrentChar => _index < _json.Length ? _json[_index] : '\0';

            public Parser(string json)
            {
                _json = json;
                _index = 0;
            }

            public object ParseValue()
            {
                SkipWhitespace();
                if (IsAtEnd)
                {
                    throw new FormatException("Unexpected end of JSON input.");
                }

                char c = _json[_index];
                switch (c)
                {
                    case '{':
                        return ParseObjectInternal();
                    case '[':
                        return ParseArrayInternal();
                    case '"':
                        return ParseStringInternal();
                    case 't':
                        ConsumeLiteral("true");
                        return true;
                    case 'f':
                        ConsumeLiteral("false");
                        return false;
                    case 'n':
                        ConsumeLiteral("null");
                        return null;
                    default:
                        if (c == '-' || (c >= '0' && c <= '9'))
                        {
                            return ParseNumberInternal();
                        }

                        throw new FormatException($"Unexpected character '{c}' at position {_index}.");
                }
            }

            public void SkipWhitespace()
            {
                while (_index < _json.Length && char.IsWhiteSpace(_json[_index]))
                {
                    _index++;
                }
            }

            private Dictionary<string, object> ParseObjectInternal()
            {
                ExpectChar('{');
                var dict = new Dictionary<string, object>(StringComparer.Ordinal);
                SkipWhitespace();

                if (!IsAtEnd && _json[_index] == '}')
                {
                    _index++;
                    return dict;
                }

                while (true)
                {
                    SkipWhitespace();
                    if (IsAtEnd || _json[_index] != '"')
                    {
                        throw new FormatException($"Expected property name string at position {_index}.");
                    }

                    string key = ParseStringInternal();
                    SkipWhitespace();
                    ExpectChar(':');
                    object val = ParseValue();
                    dict[key] = val;

                    SkipWhitespace();
                    if (IsAtEnd)
                    {
                        throw new FormatException("Unterminated JSON object.");
                    }

                    if (_json[_index] == '}')
                    {
                        _index++;
                        return dict;
                    }

                    ExpectChar(',');
                }
            }

            private List<object> ParseArrayInternal()
            {
                ExpectChar('[');
                var list = new List<object>();
                SkipWhitespace();

                if (!IsAtEnd && _json[_index] == ']')
                {
                    _index++;
                    return list;
                }

                while (true)
                {
                    object val = ParseValue();
                    list.Add(val);

                    SkipWhitespace();
                    if (IsAtEnd)
                    {
                        throw new FormatException("Unterminated JSON array.");
                    }

                    if (_json[_index] == ']')
                    {
                        _index++;
                        return list;
                    }

                    ExpectChar(',');
                }
            }

            private string ParseStringInternal()
            {
                ExpectChar('"');
                var sb = new StringBuilder();

                while (!IsAtEnd)
                {
                    char c = _json[_index++];
                    if (c == '"')
                    {
                        return sb.ToString();
                    }

                    if (c == '\\')
                    {
                        if (IsAtEnd)
                        {
                            throw new FormatException("Unterminated escape sequence in JSON string.");
                        }

                        char esc = _json[_index++];
                        switch (esc)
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
                                if (_index + 4 > _json.Length)
                                {
                                    throw new FormatException("Incomplete unicode escape sequence in JSON string.");
                                }

                                string hex = _json.Substring(_index, 4);
                                if (!ushort.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort codeUnit))
                                {
                                    throw new FormatException($"Invalid unicode escape '\\u{hex}' at position {_index}.");
                                }

                                sb.Append((char)codeUnit);
                                _index += 4;
                                break;
                            default:
                                throw new FormatException($"Invalid escape character '\\{esc}' at position {_index - 1}.");
                        }
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }

                throw new FormatException("Unterminated JSON string.");
            }

            private double ParseNumberInternal()
            {
                int start = _index;
                if (_json[_index] == '-')
                {
                    _index++;
                }

                bool hasDigits = false;
                while (!IsAtEnd && _json[_index] >= '0' && _json[_index] <= '9')
                {
                    hasDigits = true;
                    _index++;
                }

                if (!hasDigits)
                {
                    throw new FormatException($"Invalid number at position {start}.");
                }

                if (!IsAtEnd && _json[_index] == '.')
                {
                    _index++;
                    bool hasFracDigits = false;
                    while (!IsAtEnd && _json[_index] >= '0' && _json[_index] <= '9')
                    {
                        hasFracDigits = true;
                        _index++;
                    }

                    if (!hasFracDigits)
                    {
                        throw new FormatException($"Invalid fractional number at position {start}.");
                    }
                }

                if (!IsAtEnd && (_json[_index] == 'e' || _json[_index] == 'E'))
                {
                    _index++;
                    if (!IsAtEnd && (_json[_index] == '+' || _json[_index] == '-'))
                    {
                        _index++;
                    }

                    bool hasExpDigits = false;
                    while (!IsAtEnd && _json[_index] >= '0' && _json[_index] <= '9')
                    {
                        hasExpDigits = true;
                        _index++;
                    }

                    if (!hasExpDigits)
                    {
                        throw new FormatException($"Invalid exponent in number at position {start}.");
                    }
                }

                string token = _json.Substring(start, _index - start);
                if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
                {
                    throw new FormatException($"Failed to parse JSON number '{token}' at position {start}.");
                }

                return number;
            }

            private void ConsumeLiteral(string literal)
            {
                if (_index + literal.Length > _json.Length ||
                    string.Compare(_json, _index, literal, 0, literal.Length, StringComparison.Ordinal) != 0)
                {
                    throw new FormatException($"Expected literal '{literal}' at position {_index}.");
                }

                _index += literal.Length;
            }

            private void ExpectChar(char expected)
            {
                if (IsAtEnd || _json[_index] != expected)
                {
                    throw new FormatException($"Expected '{expected}' at position {_index}.");
                }

                _index++;
            }
        }
    }
}
