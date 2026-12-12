using Compiler.Parsing;
using Compiler.Parsing.Ast;
using Compiler.Parsing.Ast.Expressions;
using Compiler.Parsing.Ast.Patterns;
using Compiler.Parsing.Ast.Statements;

namespace Compiler.CodeGeneration;

public sealed class CodeGenerator : ICodeGenerator, IStatementVisitor, IExpressionVisitor
{
    private readonly List<IVmInstruction> _instructions = [];
    private int _labelNumber;
    private readonly Stack<CompilationScope> _scopes = new();
    private readonly Queue<PendingFunction> _functions = new();
    private bool _allowImplicitGlobals;
    private int _localCount;
    private string? _returnLabel;

    public CompilationResult Generate(ProgramNode program)
    {
        _instructions.Clear();
        _labelNumber = 0;

        _scopes.Clear();
        _functions.Clear();
        _localCount = 0;
        _returnLabel = null;
        _allowImplicitGlobals = !program.Statements.Any(ContainsDeclaration);

        try
        {
            EmitBlock(program.Statements, true);

            if (_localCount > 0 || _functions.Count > 0 || !_allowImplicitGlobals)
            {
                _instructions.Insert(0, new BeginInstruction(0, _localCount));
                Emit("END");

                while (_functions.TryDequeue(out var function))
                {
                    EmitFunction(function);
                }
            }

            return new CompilationResult.Success(new VmProgram(_instructions.ToArray()));
        }
        catch (CodeGenerationException exception)
        {
            return new CompilationResult.Failure(exception.Message);
        }
    }

    private static bool ContainsDeclaration(IStatementNode statement)
    {
        return statement switch
        {
            VariableDeclarationNode or FunctionDeclarationNode => true,
            BlockNode block => block.Statements.Any(ContainsDeclaration),
            IfNode conditional => ContainsDeclaration(conditional.Then) ||
                                  conditional.Else is not null && ContainsDeclaration(conditional.Else),
            WhileNode loop => ContainsDeclaration(loop.Body),
            DoWhileNode loop => ContainsDeclaration(loop.Body),
            ForNode loop => ContainsDeclaration(loop.Body),
            SwitchNode selection => selection.Branches.Any(branch => ContainsDeclaration(branch.Statement)),
            _ => false
        };
    }

    private void EmitBlock(IReadOnlyList<IStatementNode> statements, bool global = false)
    {
        var scope = new CompilationScope();
        _scopes.Push(scope);

        foreach (var declaration in statements.OfType<VariableDeclarationNode>())
        {
            foreach (var (name, _) in declaration.Variables)
            {
                EnsureNewName(scope, name);
                var location = global ? new VariableLocation.Glob(name) : NewLocal();
                scope.Variables.Add(name, location);
                Emit("CONST", 0);
                Emit("ST", location);
            }
        }

        foreach (var declaration in statements.OfType<FunctionDeclarationNode>())
        {
            EnsureNewName(scope, declaration.Name);
            scope.Functions.Add(declaration.Name,
                new FunctionBinding(declaration, NewLabel("fun_" + declaration.Name)));
        }

        foreach (var function in scope.Functions.Values)
        {
            _functions.Enqueue(new PendingFunction(function,
                _scopes.Reverse().Select(current => current.ForFunction()).ToArray()));
        }

        foreach (var declaration in statements.OfType<VariableDeclarationNode>())
        {
            declaration.Accept(this);
        }

        foreach (var statement in statements.Where(statement => statement is not VariableDeclarationNode))
        {
            statement.Accept(this);
        }

        _scopes.Pop();
    }

    private void EmitFunction(PendingFunction pending)
    {
        _scopes.Clear();

        foreach (var scope in pending.Scopes)
        {
            _scopes.Push(scope);
        }

        _localCount = 0;
        _returnLabel = NewLabel("return");
        var declaration = pending.Function.Declaration;
        var parameters = new CompilationScope();

        for (int i = 0; i < declaration.Parameters.Count; i++)
        {
            var name = declaration.Parameters[i];
            EnsureNewName(parameters, name);
            parameters.Variables.Add(name, new VariableLocation.Arg(i));
        }

        _scopes.Push(parameters);
        EmitLabel(pending.Function.Label);
        int begin = _instructions.Count;
        declaration.Body.Accept(this);
        Emit("CONST", 0);
        EmitLabel(_returnLabel!);
        Emit("END");
        _instructions.Insert(begin, new BeginInstruction(declaration.Parameters.Count, _localCount));
        _scopes.Clear();
        _returnLabel = null;
    }

    private static void EnsureNewName(CompilationScope scope, string name)
    {
        if (scope.Contains(name))
        {
            throw new CodeGenerationException($"Duplicate declaration of {name}");
        }
    }

    private VariableLocation ResolveVariable(string name)
    {
        foreach (var scope in _scopes)
        {
            if (scope.Variables.TryGetValue(name, out var location))
            {
                return location;
            }

            if (scope.Functions.ContainsKey(name))
            {
                throw new CodeGenerationException($"Expected a variable: {name}");
            }
        }

        if (_allowImplicitGlobals)
        {
            return new VariableLocation.Glob(name);
        }

        throw new CodeGenerationException($"Undefined variable: {name}");
    }

    private FunctionBinding ResolveFunction(string name)
    {
        foreach (var scope in _scopes)
        {
            if (scope.Functions.TryGetValue(name, out var function))
            {
                return function;
            }

            if (scope.Variables.ContainsKey(name))
            {
                break;
            }
        }

        throw new CodeGenerationException($"Undefined function: {name}");
    }

    private VariableLocation NewLocal() => new VariableLocation.Loc(_localCount++);

    public void Visit(VariableDeclarationNode node)
    {
        foreach (var (name, initializer) in node.Variables)
        {
            if (initializer is not null)
            {
                initializer.Accept(this);
                Emit("ST", ResolveVariable(name));
            }
        }
    }

    public void Visit(FunctionDeclarationNode node)
    {
    }

    public void Visit(ReturnNode node)
    {
        if (_returnLabel is null)
        {
            throw new CodeGenerationException("Return outside a function");
        }

        (node.Expression ?? new ConstantNode(0)).Accept(this);
        Emit("JMP", _returnLabel);
    }

    public void Visit(CallNode node)
    {
        node.Call.Accept(this);
        Emit("DROP");
    }

    public void Visit(FunctionCallNode node)
    {
        var function = ResolveFunction(node.Name);

        if (node.Arguments.Count != function.Declaration.Parameters.Count)
        {
            throw new CodeGenerationException($"Invalid argument count for {node.Name}");
        }

        if (node.Arguments.Count == 1)
        {
            node.Arguments[0].Accept(this);
            Emit("CALL", function.Label);
            return;
        }

        var arguments = new List<VariableLocation>();

        foreach (var argument in node.Arguments)
        {
            var location = NewLocal();
            argument.Accept(this);
            Emit("ST", location);
            arguments.Add(location);
        }

        for (int i = arguments.Count - 1; i >= 0; i--)
        {
            Emit("LD", arguments[i]);
        }

        Emit("CALL", function.Label);
    }

    public void Visit(ReadNode node)
    {
        Emit("READ");
        Emit("ST", ResolveVariable(node.Name));
    }

    public void Visit(WriteNode node)
    {
        node.Expression.Accept(this);
        Emit("WRITE");
    }

    public void Visit(AssignmentNode node)
    {
        if (node.Operator.UnderlyingBinaryOperator is not null)
        {
            Emit("LD", ResolveVariable(node.Name));
        }

        node.Expression.Accept(this);

        if (node.Operator.UnderlyingBinaryOperator is { } operation)
        {
            Emit("BINOP", operation.Symbol);
        }

        Emit("ST", ResolveVariable(node.Name));
    }

    public void Visit(ElementAssignmentNode node)
    {
        if (node.Operator.UnderlyingBinaryOperator is null)
        {
            EmitElementAssignment(node.Destination, node.Expression);

            return;
        }

        var target = NewLocal();
        var index = NewLocal();
        node.Destination.Context.Accept(this);
        Emit("ST", target);
        node.Destination.Index.Accept(this);
        Emit("ST", index);
        Emit("LD", target);
        Emit("LD", index);
        Emit("LD", target);
        Emit("LD", index);
        Emit("ELEM");
        node.Expression.Accept(this);
        Emit("BINOP", node.Operator.UnderlyingBinaryOperator.Symbol);
        Emit("SET");
    }

    public void Visit(BlockNode node)
    {
        EmitBlock(node.Statements);
    }

    public void Visit(IfNode node)
    {
        var elseLabel = NewLabel("else");
        node.Condition.Accept(this);
        Emit("JZ", elseLabel);
        node.Then.Accept(this);

        if (node.Else is null)
        {
            EmitLabel(elseLabel);
            return;
        }

        var endLabel = NewLabel("end");
        Emit("JMP", endLabel);
        EmitLabel(elseLabel);
        node.Else.Accept(this);
        EmitLabel(endLabel);
    }
    public void Visit(WhileNode node)
    {
        var conditionLabel = NewLabel("while_condition");
        var bodyLabel = NewLabel("while_body");
        Emit("JMP", conditionLabel);
        EmitLabel(bodyLabel);
        node.Body.Accept(this);
        EmitLabel(conditionLabel);
        node.Condition.Accept(this);
        Emit("JNZ", bodyLabel);
    }
    public void Visit(DoWhileNode node)
    {
        var bodyLabel = NewLabel("do_body");
        EmitLabel(bodyLabel);
        node.Body.Accept(this);
        node.Condition.Accept(this);
        Emit("JNZ", bodyLabel);
    }
    public void Visit(ForNode node)
    {
        node.Initialization.Accept(this);
        var conditionLabel = NewLabel("for_condition");
        var bodyLabel = NewLabel("for_body");
        Emit("JMP", conditionLabel);
        EmitLabel(bodyLabel);
        node.Body.Accept(this);
        node.Update.Accept(this);
        EmitLabel(conditionLabel);
        node.Condition.Accept(this);
        Emit("JNZ", bodyLabel);
    }

    public void Visit(SkipNode node)
    {
    }

    public void Visit(SwitchNode node)
    {
        var endLabel = NewLabel("switch_end");
        node.Scrutinee.Accept(this);

        foreach (var branch in node.Branches)
        {
            var nextLabel = NewLabel("switch_next");
            var bindings = new List<(string Name, int[] Path)>();
            EmitPattern(branch.Pattern, [], nextLabel, bindings);

            var scope = new CompilationScope();

            foreach (var binding in bindings)
            {
                if (!scope.Variables.TryGetValue(binding.Name, out var location))
                {
                    location = NewLocal();
                    scope.Variables.Add(binding.Name, location);
                }

                EmitPatternValue(binding.Path);
                Emit("ST", location);
            }

            Emit("DROP");
            _scopes.Push(scope);
            branch.Statement.Accept(this);
            _scopes.Pop();
            Emit("JMP", endLabel);
            EmitLabel(nextLabel);
        }

        Emit("DROP");
        Emit("MF");
        EmitLabel(endLabel);
    }

    private void EmitPattern(
        IPatternNode pattern,
        int[] path,
        string nextLabel,
        List<(string Name, int[] Path)> bindings)
    {
        switch (pattern)
        {
            case WildcardPatternNode:
                break;
            case BindPatternNode binding:
                EmitPattern(binding.Pattern, path, nextLabel, bindings);
                bindings.Add((binding.Name, path));
                break;
            case LiteralPatternNode literal:
                EmitPatternValue(path);
                literal.Expression.Accept(this);
                Emit("BINOP", "==");
                Emit("JZ", nextLabel);
                break;
            case TypePatternNode type:
                EmitPatternValue(path);
                Emit("PATT", type.Type);
                Emit("JZ", nextLabel);
                break;
            case ArrayPatternNode array:
                EmitPatternValue(path);
                Emit("PATT", "#array");
                Emit("JZ", nextLabel);
                EmitPatternValue(path);
                Emit("LENGTH");
                Emit("CONST", array.Patterns.Count);
                Emit("BINOP", "==");
                Emit("JZ", nextLabel);
                EmitPatternElements(array.Patterns, path, nextLabel, bindings);
                break;
            case SExpressionPatternNode sexp:
                EmitPatternValue(path);
                _instructions.Add(new TagPatternInstruction(sexp.Name, sexp.Patterns.Count));
                Emit("JZ", nextLabel);
                EmitPatternElements(sexp.Patterns, path, nextLabel, bindings);
                break;
        }
    }

    private void EmitPatternElements(
        IReadOnlyList<IPatternNode> patterns,
        int[] path,
        string nextLabel,
        List<(string Name, int[] Path)> bindings)
    {
        for (int i = 0; i < patterns.Count; i++)
        {
            EmitPattern(patterns[i], [.. path, i], nextLabel, bindings);
        }
    }

    private void EmitPatternValue(int[] path)
    {
        Emit("DUP");

        foreach (int index in path)
        {
            Emit("CONST", index);
            Emit("ELEM");
        }
    }

    public void Visit(ConstantNode node)
    {
        Emit("CONST", node.Value);
    }

    public void Visit(StringNode node)
    {
        Emit("STRING", node.Value);
    }

    public void Visit(ArrayNode node)
    {
        foreach (var element in node.Elements)
        {
            element.Accept(this);
        }

        Emit("ARRAY", node.Elements.Count);
    }

    public void Visit(ElementNode node)
    {
        node.Context.Accept(this);
        node.Index.Accept(this);
        Emit("ELEM");
    }

    public void Visit(LengthNode node)
    {
        node.Context.Accept(this);
        Emit("LENGTH");
    }

    public void Visit(SExpressionNode node)
    {
        foreach (var argument in node.Arguments)
        {
            argument.Accept(this);
        }

        EmitSExpression(node.Name, node.Arguments.Count);
    }

    public void Visit(VariableNode node)
    {
        Emit("LD", ResolveVariable(node.Name));
    }

    public void Visit(BinaryNode node)
    {
        node.Left.Accept(this);
        node.Right.Accept(this);
        Emit("BINOP", node.Operator.Symbol);
    }

    private void Emit(string opcode)
    {
        _instructions.Add(new SimpleInstruction(opcode));
    }

    private void Emit(string opcode, string argument)
    {
        _instructions.Add(new TextArgumentInstruction(opcode, argument));
    }

    private void Emit(string opcode, int argument)
    {
        _instructions.Add(new NumberArgumentInstruction(opcode, argument));
    }

    private void Emit(string opcode, VariableLocation location)
    {
        _instructions.Add(new LocationInstruction(opcode, location));
    }

    private void EmitSExpression(string name, int argumentCount)
    {
        _instructions.Add(
            new TextAndNumberArgumentInstruction("SEXP", name, argumentCount)
        );
    }

    private void EmitLabel(string label)
    {
        Emit("LABEL", label);
    }

    private string NewLabel(string purpose)
    {
        return $"L_{purpose}_{_labelNumber++}";
    }

    private void EmitElementAssignment(
        ElementNode destination,
        IExpressionNode expression)
    {
        destination.Context.Accept(this);
        destination.Index.Accept(this);
        expression.Accept(this);
        Emit("SET");
    }
}
