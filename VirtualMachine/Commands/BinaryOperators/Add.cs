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

        if (left is StringValue text && right is IntegerValue number)
        {
            return new StringValue(text.Value + number.Format());
        }

        if (left is IntegerValue integer && right is StringValue suffix)
        {
            return new StringValue(integer.Format() + suffix.Value);
        }

        if (left is ArrayValue leftArray && right is ArrayValue rightArray)
        {
            return leftArray.Concat(rightArray);
        }

        throw new InvalidOperationException("Two integers, two arrays, or a string with a string or integer expected");
    }
}
