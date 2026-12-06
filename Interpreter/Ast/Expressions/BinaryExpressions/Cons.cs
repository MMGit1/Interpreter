using Interpreter.Ast.Values;

namespace Interpreter.Ast.Expressions.BinaryExpressions;

public sealed class Cons(IExpression left, IExpression right)
    : BinaryExpression(left, right)
{
    protected override IValue Apply(IValue leftValue, IValue rightValue)
    {
        if (rightValue is ArrayValue array)
        {
            return array.Prepend(leftValue);
        }

        return new SExpressionValue("cons", [leftValue, rightValue]);
    }
}
