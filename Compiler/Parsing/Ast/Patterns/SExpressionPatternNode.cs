namespace Compiler.Parsing.Ast.Patterns;

public sealed record SExpressionPatternNode(string Name, IReadOnlyList<IPatternNode> Patterns) : IPatternNode;
