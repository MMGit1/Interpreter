using Interpreter.Ast.Values;

namespace Interpreter.Exceptions;

internal sealed class ReturnException(IValue value) : Exception
{
    public IValue Value { get; } = value;
}
