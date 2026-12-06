using Interpreter.Ast.Values;
using Interpreter.Exceptions;

namespace Interpreter.Ast.Expressions.BinaryExpressions;

public abstract class ComparisonBinaryExpression(IExpression left, IExpression right)
    : BinaryExpression(left, right)
{
    protected sealed override IValue Apply(IValue leftValue, IValue rightValue)
    {
        if (leftValue is IntegerValue leftInteger && rightValue is IntegerValue rightInteger)
        {
            return new IntegerValue(Apply(leftInteger.Value.CompareTo(rightInteger.Value)));
        }

        if (leftValue is StringValue leftString && rightValue is StringValue rightString)
        {
            return new IntegerValue(Apply(string.CompareOrdinal(leftString.Value, rightString.Value)));
        }

        throw new InvalidValueTypeException("Two integers or strings expected");
    }

    protected abstract int Apply(int comparison);
}
