using Interpreter.Ast.Values;
using Interpreter.Exceptions;
using Interpreter.Parser.Values;

namespace Interpreter.Context;

public class InterpreterContext(
    TextReader input,
    TextWriter output)
{
    private readonly Dictionary<string, IValue> _variables = new();
    private readonly Stack<Dictionary<string, IValue>> _scopes = new();
    private readonly InputValueParser _inputParser = new(input);

    public IValue GetVariable(string name)
    {
        foreach (var scope in _scopes)
        {
            if (scope.TryGetValue(name, out var localValue))
            {
                return localValue;
            }
        }

        if (!_variables.TryGetValue(name, out var value))
        {
            throw new UndefinedVariableException(name);
        }

        return value;
    }

    public void SetVariable(string name, IValue value)
    {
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

    public void EnterScope(Dictionary<string, IValue> bindings)
    {
        _scopes.Push(bindings);
    }

    public void LeaveScope()
    {
        _scopes.Pop();
    }

    public IValue ReadInput()
    {
        return _inputParser.Read() ?? throw new NoInputException();
    }

    public void WriteOutput(IValue value)
    {
        output.WriteLine(value.Format());
    }
}
