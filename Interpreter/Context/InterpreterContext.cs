using Interpreter.Ast.Values;
using Interpreter.Exceptions;
using Interpreter.Parser.Values;

namespace Interpreter.Context;

public class InterpreterContext(
    TextReader input,
    TextWriter output)
{
    private readonly Dictionary<string, IValue> _variables = new();
    private readonly InputValueParser _inputParser = new(input);

    public IValue GetVariable(string name)
    {
        if (!_variables.TryGetValue(name, out var value))
        {
            throw new UndefinedVariableException(name);
        }

        return value;
    }

    public void SetVariable(string name, IValue value)
    {
        _variables[name] = value;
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
