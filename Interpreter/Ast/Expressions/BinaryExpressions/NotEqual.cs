using Interpreter.Ast.Values;

namespace Interpreter.Ast.Expressions.BinaryExpressions;

public class NotEqual(IExpression left, IExpression right)
    : BinaryExpression(left, right)
{
    protected override IValue Apply(IValue leftValue, IValue rightValue)
    {
        bool equal = Equals(leftValue, rightValue) ||
                     leftValue is SExpressionValue { IsEmptyList: true } &&
                     rightValue is SExpressionValue { IsEmptyList: true };

        return new IntegerValue(!equal ? 1 : 0);
    }
}
