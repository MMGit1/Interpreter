using Interpreter.Ast.Values;
using Interpreter.Exceptions;

namespace Interpreter.Ast.Expressions.BinaryExpressions;

public sealed class Add(IExpression left, IExpression right)
    : BinaryExpression(left, right)
{
    protected override IValue Apply(IValue leftValue, IValue rightValue)
    {
        if (leftValue is IntegerValue leftInteger && rightValue is IntegerValue rightInteger)
        {
            return new IntegerValue(leftInteger.Value + rightInteger.Value);
        }

        if (leftValue is StringValue leftString && rightValue is StringValue rightString)
        {
            return new StringValue(leftString.Value + rightString.Value);
        }

        if (leftValue is StringValue text && rightValue is IntegerValue number)
        {
            return new StringValue(text.Value + number.Format());
        }

        if (leftValue is IntegerValue integer && rightValue is StringValue suffix)
        {
            return new StringValue(integer.Format() + suffix.Value);
        }

        if (leftValue is ArrayValue leftArray && rightValue is ArrayValue rightArray)
        {
            return leftArray.Concat(rightArray);
        }

        throw new InvalidValueTypeException("Two integers, two arrays, or a string with a string or integer expected");
    }
}
