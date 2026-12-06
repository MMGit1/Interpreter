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

        if (leftValue is ArrayValue leftArray && rightValue is ArrayValue rightArray)
        {
            return leftArray.Concat(rightArray);
        }

        throw new InvalidValueTypeException("Two integers, strings or arrays expected");
    }
}
