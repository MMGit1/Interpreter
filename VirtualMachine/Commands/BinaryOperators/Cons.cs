using VirtualMachine.Values;

namespace VirtualMachine.Commands.BinaryOperators;

public sealed class Cons : IBinaryOperation
{
    public IValue Apply(IValue left, IValue right)
    {
        if (right is ArrayValue array)
        {
            return array.Prepend(left);
        }

        return new SExpressionValue("cons", [left, right]);
    }
}
