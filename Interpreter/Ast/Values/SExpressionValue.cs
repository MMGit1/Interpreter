namespace Interpreter.Ast.Values;

public sealed class SExpressionValue(
    string name,
    IReadOnlyList<IValue> arguments) : IValue
{
    private readonly List<IValue> _arguments = arguments.ToList();

    public string Name { get; } = name;

    public int Length => _arguments.Count;

    public bool IsEmptyList => Name == "nil" && Length == 0;

    public static SExpressionValue CreateList(IReadOnlyList<IValue> elements)
    {
        var result = new SExpressionValue("nil", []);

        for (int i = elements.Count - 1; i >= 0; i--)
        {
            result = new SExpressionValue("cons", [elements[i], result]);
        }

        return result;
    }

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
        if (TryGetListElements(out var elements))
        {
            return $"{{{string.Join(", ", elements.Select(element => element.Format()))}}}";
        }

        if (_arguments.Count == 0)
        {
            return Name;
        }

        return $"{Name}({string.Join(", ", _arguments.Select(argument => argument.Format()))})";
    }

    private bool TryGetListElements(out List<IValue> elements)
    {
        elements = new List<IValue>();
        var visited = new HashSet<SExpressionValue>();
        SExpressionValue current = this;

        while (current.Name == "cons" && current.Length == 2)
        {
            if (!visited.Add(current))
            {
                throw new InvalidOperationException("Cyclic list");
            }

            if (current.Get(1) is not SExpressionValue tail)
            {
                return false;
            }

            elements.Add(current.Get(0));
            current = tail;
        }

        return current.IsEmptyList;
    }
}
