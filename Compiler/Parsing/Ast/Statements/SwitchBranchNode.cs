using Compiler.Parsing.Ast.Patterns;

namespace Compiler.Parsing.Ast.Statements;

public sealed record SwitchBranchNode(IPatternNode Pattern, IStatementNode Statement);
