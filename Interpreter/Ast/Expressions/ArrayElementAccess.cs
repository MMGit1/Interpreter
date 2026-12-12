using Interpreter.Ast.Values;
using Interpreter.Context;
using Interpreter.Exceptions;

namespace Interpreter.Ast.Expressions;

public sealed class ArrayElementAccess(IExpression array, IExpression index) : IExpression
{
    public IValue Evaluate(InterpreterContext context)
    {
        IValue value = array.Evaluate(context);

        if (value is ArrayValue arrayValue)
        {
            return arrayValue.Get(GetIndex(context));
        }

        if (value is StringValue stringValue)
        {
            return stringValue.Get(GetIndex(context));
        }

        if (value is SExpressionValue sExpressionValue)
        {
            return sExpressionValue.Get(GetIndex(context));
        }

        throw new InvalidValueTypeException("Array, string or S-expression expected");
    }

    public void SetValue(InterpreterContext context, IExpression source)
    {
        IValue destination = array.Evaluate(context);
        int position = GetIndex(context);
        IValue value = source.Evaluate(context);

        if (destination is ArrayValue arrayValue)
        {
            arrayValue.Set(position, value);
            return;
        }

        if (destination is StringValue stringValue)
        {
            stringValue.Set(position, value);
            return;
        }

        if (destination is SExpressionValue sExpressionValue)
        {
            sExpressionValue.Set(position, value);
            return;
        }

        throw new InvalidValueTypeException("Array, string or S-expression expected");
    }

    private int GetIndex(InterpreterContext context)
    {
        if (index.Evaluate(context) is not IntegerValue indexValue)
        {
            throw new InvalidValueTypeException("Integer value expected");
        }

        return indexValue.Value;
    }
}
