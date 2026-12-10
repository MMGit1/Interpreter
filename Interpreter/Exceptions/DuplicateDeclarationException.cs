namespace Interpreter.Exceptions;

public sealed class DuplicateDeclarationException(string name)
    : InterpreterException($"Duplicate declaration: {name}");
