namespace Interpreter.Ast.Expressions.BinaryExpressions;

public sealed class GreaterOrEqual(IExpression left, IExpression right)
    : ComparisonBinaryExpression(left, right)
{
    protected override int Apply(int comparison)
    {
        return comparison >= 0 ? 1 : 0;
    }
}
