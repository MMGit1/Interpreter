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
            return new IntegerValue(stringValue.Length);
        }

        if (value is SExpressionValue sExpressionValue)
        {
            return new IntegerValue(sExpressionValue.Length);
        }

        throw new InvalidValueTypeException("Array, string or S-expression expected");
    }
}
