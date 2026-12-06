namespace VirtualMachine.Commands.BinaryOperators;

public class GreaterOrEqual : ComparisonBinaryOperation
{
    protected override int Apply(int comparison)
    {
        return comparison >= 0 ? 1 : 0;
    }
}
