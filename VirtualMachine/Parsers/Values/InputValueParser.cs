using System.Text;
using VirtualMachine.Values;

namespace VirtualMachine.Parsers.Values;

public sealed class InputValueParser(TextReader input)
{
    private string _line = string.Empty;
    private int _position;

    public IValue? Read()
    {
        SkipWhitespace();

        while (_position == _line.Length)
        {
            string? line = input.ReadLine();

            if (line is null)
            {
                return null;
            }

            _line = line;
            _position = 0;
            SkipWhitespace();
        }

        IValue value = ParseValue();

        if (_position < _line.Length && !char.IsWhiteSpace(_line[_position]))
        {
            throw new FormatException("Invalid input value");
        }

        return value;
    }

    private IValue ParseValue()
    {
        SkipWhitespace();

        if (_position == _line.Length)
        {
            throw new FormatException("Input value expected");
        }

        char current = _line[_position];

        if (current == '[')
        {
            _position++;
            return new ArrayValue(ParseElements(']'));
        }

        if (current == '{')
        {
            _position++;
            return SExpressionValue.CreateList(ParseElements('}'));
        }

        if (current is '"' or '\'')
        {
            string value = ParseString(current);

            if (current == '\'' && value.Length != 1)
            {
                throw new FormatException("Single character expected");
            }

            return new StringValue(value);
        }

        if (char.IsUpper(current))
        {
            return ParseSExpression();
        }

        int start = _position;

        if (current is '-' or '+')
        {
            _position++;
        }

        while (_position < _line.Length && char.IsDigit(_line[_position]))
        {
            _position++;
        }

        if (!int.TryParse(_line[start.._position], out int number))
        {
            throw new FormatException("Invalid input value");
        }

        return new IntegerValue(number);
    }

    private SExpressionValue ParseSExpression()
    {
        int start = _position++;

        while (_position < _line.Length &&
               (char.IsLetterOrDigit(_line[_position]) || _line[_position] is '_' or '\''))
        {
            _position++;
        }

        string name = _line[start.._position];
        int end = _position;
        SkipWhitespace();

        if (!TryRead('('))
        {
            _position = end;
            return new SExpressionValue(name, []);
        }

        return new SExpressionValue(name, ParseElements(')'));
    }

    private IReadOnlyList<IValue> ParseElements(char end)
    {
        var elements = new List<IValue>();
        SkipWhitespace();

        if (TryRead(end))
        {
            return elements;
        }

        while (true)
        {
            elements.Add(ParseValue());
            SkipWhitespace();

            if (TryRead(end))
            {
                return elements;
            }

            if (!TryRead(',') && !TryRead(';'))
            {
                throw new FormatException($"Expected ',' or '{end}'");
            }
        }
    }

    private string ParseString(char quote)
    {
        _position++;
        var value = new StringBuilder();

        while (_position < _line.Length)
        {
            char current = _line[_position++];

            if (current == quote)
            {
                return value.ToString();
            }

            if (current == '\\' && _position < _line.Length)
            {
                current = _line[_position++] switch
                {
                    'n' => '\n',
                    'r' => '\r',
                    't' => '\t',
                    '\\' => '\\',
                    '"' => '"',
                    '\'' => '\'',
                    _ => throw new FormatException("Invalid escape sequence")
                };
            }

            value.Append(current);
        }

        throw new FormatException("Unclosed string or character");
    }

    private bool TryRead(char character)
    {
        if (_position == _line.Length || _line[_position] != character)
        {
            return false;
        }

        _position++;
        return true;
    }

    private void SkipWhitespace()
    {
        while (_position < _line.Length && char.IsWhiteSpace(_line[_position]))
        {
            _position++;
        }
    }
}
