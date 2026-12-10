using Interpreter.Ast.Statements;
using Interpreter.Ast.Values;

namespace Interpreter.Context;

internal sealed class ScopeFrame(
    Dictionary<string, IValue> variables,
    bool requiresDeclarations)
{
    public Dictionary<string, IValue> Variables { get; } = variables;
    public Dictionary<string, FunctionDeclaration> Functions { get; } = new();
    public bool RequiresDeclarations { get; } = requiresDeclarations;
}
