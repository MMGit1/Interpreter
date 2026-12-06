namespace Compiler.Parsing.Ast.Patterns;

public sealed record BindPatternNode(string Name, IPatternNode Pattern) : IPatternNode;
