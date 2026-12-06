using Interpreter.Ast.Expressions;
using Interpreter.Ast.Values;
using Interpreter.Context;
using Interpreter.Exceptions;

namespace Interpreter.Ast.Statements;

public sealed class Switch(
    IExpression scrutinee,
    IReadOnlyList<SwitchBranch> branches) : IStatement
{
    public void Execute(InterpreterContext context)
    {
        IValue value = scrutinee.Evaluate(context);

        foreach (var branch in branches)
        {
            var bindings = new Dictionary<string, IValue>();

            if (!branch.Pattern.Match(value, bindings))
            {
                continue;
            }

            context.EnterScope(bindings);

            try
            {
                branch.Statement.Execute(context);
            }
            finally
            {
                context.LeaveScope();
            }

            return;
        }

        throw new NoMatchingPatternException();
    }
}
