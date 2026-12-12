using VirtualMachine.Values;
using VirtualMachine.Parsers.Values;

namespace VirtualMachine.Contexts;

public class Context(
    TextReader input,
    TextWriter output)
{
    private Stack<IValue> _stack = new();
    private readonly Stack<CallFrame> _frames = new();
    private readonly Dictionary<string, int> _functionEntries = new();
    private int? _returnAddress;

    private readonly Dictionary<string, IValue> _variables = new Dictionary<string, IValue>();
    
    private readonly Stack<Dictionary<string, IValue>> _scopes = new();
    private Dictionary<string, IValue>? _pendingScope;

    private readonly Dictionary<string, int> _labels = new Dictionary<string, int>();

    private readonly InputValueParser _inputParser = new(input);

    public int ProgramCounter { get; set; } = 0;

    public bool Halted { get; private set; }
    public bool HasOpenFrames => _frames.Count > 0 || _returnAddress is not null;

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

    public IValue GetVariable(VariableLocation location)
    {
        return location switch
        {
            VariableLocation.Legacy legacy => GetVariable(legacy.Name),
            VariableLocation.Glob global => _variables.TryGetValue(global.Name, out var value)
                ? value
                : throw new KeyNotFoundException("No such variable"),
            VariableLocation.Loc local => GetSlot(false, local.Index),
            VariableLocation.Arg argument => GetSlot(true, argument.Index),
            _ => throw new InvalidOperationException("Unknown variable location")
        };
    }

    public void SetVariable(VariableLocation location, IValue value)
    {
        switch (location)
        {
            case VariableLocation.Legacy legacy:
                SetVariable(legacy.Name, value);
                break;
            case VariableLocation.Glob global:
                _variables[global.Name] = value;
                break;
            case VariableLocation.Loc local:
                GetSlots(false, local.Index)[local.Index] = value;
                break;
            case VariableLocation.Arg argument:
                GetSlots(true, argument.Index)[argument.Index] = value;
                break;
            default:
                throw new InvalidOperationException("Unknown variable location");
        }
    }

    private IValue GetSlot(bool argument, int index) => GetSlots(argument, index)[index];

    private IValue[] GetSlots(bool argument, int index)
    {
        if (!_frames.TryPeek(out var frame))
        {
            throw new InvalidOperationException("No active frame");
        }

        var slots = argument ? frame.Arguments : frame.Locals;

        if (index < 0 || index >= slots.Length)
        {
            throw new InvalidOperationException("Invalid variable location");
        }

        return slots;
    }

    public void SetFunctionEntry(string name, int address)
    {
        _functionEntries[name] = address;
    }

    public void Call(string name)
    {
        if (HasOpenScopes || _returnAddress is not null)
        {
            throw new InvalidOperationException("Cannot call from an open scope");
        }

        if (!_functionEntries.TryGetValue(name, out int address))
        {
            throw new InvalidOperationException("CALL target must start with BEGIN");
        }

        _returnAddress = ProgramCounter;
        ProgramCounter = address;
    }

    public void Begin(int argumentCount, int localCount)
    {
        if (argumentCount < 0 || localCount < 0 ||
            (_returnAddress is null && (ProgramCounter != 1 || argumentCount != 0 || _frames.Count != 0)))
        {
            throw new InvalidOperationException("Invalid BEGIN instruction");
        }

        if (_stack.Count < argumentCount)
        {
            throw new InvalidOperationException("Not enough arguments");
        }

        var arguments = new IValue[argumentCount];

        for (int i = 0; i < arguments.Length; i++)
        {
            arguments[i] = Pop();
        }

        _frames.Push(new CallFrame(arguments, localCount, _returnAddress, _stack));
        _returnAddress = null;
        _stack = new Stack<IValue>();
    }

    public void End()
    {
        if (HasOpenScopes || _returnAddress is not null)
        {
            throw new InvalidOperationException("Unclosed scope or call");
        }

        if (!_frames.TryPeek(out var frame))
        {
            Halted = true;
            return;
        }

        if (frame.ReturnAddress is null)
        {
            _frames.Pop();
            Halted = true;
            return;
        }

        if (_stack.Count != 1)
        {
            throw new InvalidOperationException("Function must return one value");
        }

        var result = Pop();
        _frames.Pop();
        _stack = frame.CallerStack;
        Push(result);
        ProgramCounter = frame.ReturnAddress.Value;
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
