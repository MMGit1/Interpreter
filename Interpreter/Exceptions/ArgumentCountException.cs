namespace Interpreter.Exceptions;

public sealed class ArgumentCountException(string name, int expected, int actual)
    : InterpreterException($"Function {name} expects {expected} arguments, got {actual}");
