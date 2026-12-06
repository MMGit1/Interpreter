namespace Compiler.Parsing.Ast.Patterns;

public sealed record ArrayPatternNode(IReadOnlyList<IPatternNode> Patterns) : IPatternNode;
