using Interpreter.Ast.Values;
using Interpreter.Context;
using Interpreter.Exceptions;

namespace Interpreter.Ast.Expressions;

public sealed class ArrayLength(IExpression array) : IExpression
{
    public IValue Evaluate(InterpreterContext context)
    {
        IValue value = array.Evaluate(context);

        if (value is ArrayValue arrayValue)
        {
            return new IntegerValue(arrayValue.Length);
        }

        if (value is StringValue stringValue)
        {
            return new IntegerValue(stringValue.Value.Length);
        }

        throw new InvalidValueTypeException("Array or string value expected");
    }
}
