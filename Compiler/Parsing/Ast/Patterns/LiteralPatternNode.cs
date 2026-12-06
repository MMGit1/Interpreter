using Compiler.Parsing.Ast.Expressions;

namespace Compiler.Parsing.Ast.Patterns;

public sealed record LiteralPatternNode(IExpressionNode Expression) : IPatternNode;
