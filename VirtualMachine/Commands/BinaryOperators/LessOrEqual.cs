namespace VirtualMachine.Commands.BinaryOperators;

public class LessOrEqual : ComparisonBinaryOperation
{
    protected override int Apply(int comparison)
    {
        return comparison <= 0 ? 1 : 0;
    }
}
