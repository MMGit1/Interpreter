using VirtualMachine.Values;
using VirtualMachine.Parsers.Values;

namespace VirtualMachine.Contexts;

public class Context(
    TextReader input,
    TextWriter output)
{
    private readonly Stack<IValue> _stack = new Stack<IValue>();

    private readonly Dictionary<string, IValue> _variables = new Dictionary<string, IValue>();
    
    private readonly Stack<Dictionary<string, IValue>> _scopes = new();
    private Dictionary<string, IValue>? _pendingScope;

    private readonly Dictionary<string, int> _labels = new Dictionary<string, int>();

    private readonly InputValueParser _inputParser = new(input);

    public int ProgramCounter { get; set; } = 0;

    public bool HasOpenScopes => _pendingScope is not null || _scopes.Count > 0;

    public void Push(IValue value)
    {
        _stack.Push(value);
    }

    public IValue Pop()
    {
        return _stack.Pop();
    }

    public IValue Peek()
    {
        return _stack.Peek();
    }

    public IValue GetVariable(string name)
    {
        if (_pendingScope is not null && _pendingScope.TryGetValue(name, out var pendingValue))
        {
            return pendingValue;
        }

        foreach (var scope in _scopes)
        {
            if (scope.TryGetValue(name, out var localValue))
            {
                return localValue;
            }
        }

        if (!_variables.TryGetValue(name, out var value))
        {
            throw new KeyNotFoundException("No such variable");
        }

        return value;
    }

    public void SetVariable(string name, IValue value)
    {
        if (_pendingScope is not null)
        {
            _pendingScope[name] = value;
            return;
        }

        foreach (var scope in _scopes)
        {
            if (scope.ContainsKey(name))
            {
                scope[name] = value;
                return;
            }
        }

        _variables[name] = value;
    }

    public void PrepareScope()
    {
        if (_pendingScope is not null)
        {
            throw new InvalidOperationException("Scope must be entered first");
        }

        _pendingScope = new Dictionary<string, IValue>();
    }

    public void EnterScope()
    {
        if (_pendingScope is null)
        {
            throw new InvalidOperationException("No scope to enter");
        }

        _scopes.Push(_pendingScope);
        _pendingScope = null;
    }

    public void LeaveScope()
    {
        if (_pendingScope is not null || _scopes.Count == 0)
        {
            throw new InvalidOperationException("No active scope to leave");
        }

        _scopes.Pop();
    }

    public int GetLabel(string name)
    {
        if (!_labels.TryGetValue(name, out var value))
        {
            throw new KeyNotFoundException("no such label");
        }
        
        return value;
    }

    public void SetLabel(string name, int value)
    {
        _labels[name] = value;
    }

    public IValue ReadInput()
    {
        return _inputParser.Read() ?? throw new InvalidOperationException("No input available");
    }

    public void Write(IValue value)
    {
        output.WriteLine(value.Format());
    }
}
