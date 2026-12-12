using Compiler.Parsing.Ast.Statements;

namespace Compiler.CodeGeneration;

internal sealed record FunctionBinding(FunctionDeclarationNode Declaration, string Label);
