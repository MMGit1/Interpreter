using VirtualMachine.Values;

namespace VirtualMachine.Commands.BinaryOperators;

public class Add : IBinaryOperation
{
    public IValue Apply(IValue left, IValue right)
    {
        if (left is IntegerValue leftInteger && right is IntegerValue rightInteger)
        {
            return new IntegerValue(leftInteger.Value + rightInteger.Value);
        }

        if (left is StringValue leftString && right is StringValue rightString)
        {
            return new StringValue(leftString.Value + rightString.Value);
        }

        if (left is ArrayValue leftArray && right is ArrayValue rightArray)
        {
            return leftArray.Concat(rightArray);
        }

        throw new InvalidOperationException("Two integers, strings or arrays expected");
    }
}
