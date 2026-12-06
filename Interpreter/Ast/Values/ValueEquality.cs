namespace Interpreter.Ast.Values;

public static class ValueEquality
{
    public static bool AreEqual(IValue left, IValue right)
    {
        return AreEqual(left, right, new HashSet<(IValue, IValue)>());
    }

    private static bool AreEqual(
        IValue left,
        IValue right,
        HashSet<(IValue, IValue)> visited)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        if (left is ArrayValue leftArray && right is ArrayValue rightArray)
        {
            return ElementsEqual(left, right, leftArray.Length, rightArray.Length,
                leftArray.Get, rightArray.Get, visited);
        }

        if (left is SExpressionValue leftSexp && right is SExpressionValue rightSexp)
        {
            return leftSexp.Name == rightSexp.Name &&
                   ElementsEqual(left, right, leftSexp.Length, rightSexp.Length,
                       leftSexp.Get, rightSexp.Get, visited);
        }

        return Equals(left, right);
    }

    private static bool ElementsEqual(
        IValue left,
        IValue right,
        int leftLength,
        int rightLength,
        Func<int, IValue> leftGet,
        Func<int, IValue> rightGet,
        HashSet<(IValue, IValue)> visited)
    {
        if (leftLength != rightLength)
        {
            return false;
        }

        if (!visited.Add((left, right)))
        {
            return true;
        }

        for (int i = 0; i < leftLength; i++)
        {
            if (!AreEqual(leftGet(i), rightGet(i), visited))
            {
                return false;
            }
        }

        return true;
    }
}
