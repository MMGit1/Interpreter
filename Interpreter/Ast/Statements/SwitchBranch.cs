using Interpreter.Ast.Patterns;

namespace Interpreter.Ast.Statements;

public sealed record SwitchBranch(IPattern Pattern, IStatement Statement);
