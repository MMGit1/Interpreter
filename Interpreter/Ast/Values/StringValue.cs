using Interpreter.Exceptions;

namespace Interpreter.Ast.Values;

public sealed record StringValue(string Value) : IValue
{
    public string Value { get; private set; } = Value;

    public int Length => Value.Length;

    public StringValue Get(int index)
    {
        return new StringValue(Value[index].ToString());
    }

    public void Set(int index, IValue value)
    {
        if (value is not StringValue character || character.Length != 1)
        {
            throw new InvalidValueTypeException("Single character expected");
        }

        var characters = Value.ToCharArray();
        characters[index] = character.Value[0];
        Value = new string(characters);
    }

    public string Format() => Value;
}
