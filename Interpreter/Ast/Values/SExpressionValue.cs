namespace Interpreter.Ast.Values;

public sealed class SExpressionValue(
    string name,
    IReadOnlyList<IValue> arguments) : IValue
{
    private readonly List<IValue> _arguments = arguments.ToList();

    public int Length => _arguments.Count;

    public IValue Get(int index)
    {
        return _arguments[index];
    }

    public void Set(int index, IValue value)
    {
        _arguments[index] = value;
    }

    public string Format()
    {
        if (_arguments.Count == 0)
        {
            return name;
        }

        return $"{name}({string.Join(", ", _arguments.Select(argument => argument.Format()))})";
    }
}
