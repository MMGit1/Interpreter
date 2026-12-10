namespace Interpreter.Exceptions;

public sealed class InvalidReturnException()
    : InterpreterException("Return outside function");
