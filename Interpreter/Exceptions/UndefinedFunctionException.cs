namespace Interpreter.Exceptions;

public sealed class UndefinedFunctionException(string name)
    : InterpreterException($"Undefined function: {name}");
