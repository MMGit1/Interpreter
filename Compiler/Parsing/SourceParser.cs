using Compiler.Lexing;
using Compiler.Parsing.Ast;
using Compiler.Parsing.Ast.Expressions;
using Compiler.Parsing.Ast.Patterns;
using Compiler.Parsing.Ast.Statements;
using Compiler.Parsing.Operators;
using Compiler.Parsing.Results;
using Compiler.Parsing.StatementParsing;
using System.Text.Json;

namespace Compiler.Parsing;

public sealed class SourceParser(
    IOperatorCatalog operatorCatalog,
    IStatementParserChainFactory statementParserChainFactory) : ISourceParser
{
    private readonly IOperatorCatalog _operatorCatalog = operatorCatalog;
    private readonly IStatementParserLink _statementParserChain = statementParserChainFactory.Create();
    private IReadOnlyList<Token> _tokens = [];
    private int _position;

    public ParsingResult Parse(IReadOnlyList<Token> tokens)
    {
        _tokens = tokens;
        _position = 0;

        try
        {
            Consume("{", "'{' expected");
            var statements = ParseStatements();
            Consume("}", "'}' expected");
            Consume(string.Empty, "Unexpected text after program");

            return new ParsingResult.Success(new ProgramNode(statements));
        }
        catch (ParseException exception)
        {
            return new ParsingResult.Failure(exception.Message);
        }
    }

    private IReadOnlyList<IStatementNode> ParseStatements()
    {
        var statements = new List<IStatementNode>();
        bool allowDeclaration = true;

        while (!Check("}"))
        {
            var statement = ParseStatement(allowDeclaration);
            statements.Add(statement);

            if (statement is not (VariableDeclarationNode or FunctionDeclarationNode))
            {
                allowDeclaration = false;
            }
        }

        return statements;
    }

    private IStatementNode ParseStatement(bool allowDeclaration = false)
    {
        if (!allowDeclaration && (Check("var") || Check("fun")))
        {
            throw Error("Declarations must be at the beginning of a block");
        }

        if (_statementParserChain.TryParse(this, out var statement))
        {
            return statement!;
        }

        return Fail<IStatementNode>("Statement expected");
    }

    public ReadNode ParseRead()
    {
        Advance();
        Consume("(", "'(' expected");
        var name = ConsumeIdentifier();
        Consume(")", "')' expected");
        OptionalSemicolon();
        return new ReadNode(name);
    }

    public WriteNode ParseWrite()
    {
        Advance();
        Consume("(", "'(' expected");
        var expression = ParseExpression();
        Consume(")", "')' expected");
        OptionalSemicolon();
        return new WriteNode(expression);
    }

    public AssignmentNode ParseAssignment(bool optionalSemicolon)
    {
        var name = ConsumeIdentifier();
        if (!_operatorCatalog.TryGetAssignment(Current.Text, out var operation))
        {
            throw Error("Assignment operator expected");
        }

        Advance();
        var expression = ParseExpression();

        if (optionalSemicolon)
        {
            OptionalSemicolon();
        }

        return new AssignmentNode(name, operation, expression);
    }

    public IStatementNode ParseAssignmentOrElementAssignment(bool optionalSemicolon)
    {
        var name = ConsumeIdentifier();

        if (Check("("))
        {
            var call = ParseFunctionCall(name);
            if (optionalSemicolon)
            {
                OptionalSemicolon();
            }

            return new CallNode(call);
        }

        var access = ParsePostfix(new VariableNode(name));

        if (!_operatorCatalog.TryGetAssignment(Current.Text, out var operation))
        {
            throw Error("Assignment operator expected");
        }

        Advance();
        var expression = ParseExpression();

        if (optionalSemicolon)
        {
            OptionalSemicolon();
        }

        if (access is VariableNode variable)
        {
            return new AssignmentNode(variable.Name, operation, expression);
        }

        if (access is ElementNode element)
        {
            return new ElementAssignmentNode(element, operation, expression);
        }

        return Fail<IStatementNode>("Assignment destination expected");
    }

    public WhileNode ParseWhile()
    {
        Advance();
        return new WhileNode(ParseCondition(), ParseStatement());
    }

    public DoWhileNode ParseDoWhile()
    {
        Advance();
        var body = ParseStatement();
        Consume("while", "'while' expected");
        var condition = ParseCondition();
        OptionalSemicolon();
        return new DoWhileNode(body, condition);
    }

    public ForNode ParseFor()
    {
        Advance();
        Consume("(", "'(' expected");
        var initialization = ParseAssignmentOrElementAssignment(false);
        Consume(";", "';' expected");
        var condition = ParseExpression();
        Consume(";", "';' expected");
        var update = ParseAssignmentOrElementAssignment(false);
        Consume(")", "')' expected");

        return new ForNode(initialization, condition, update, ParseStatement());
    }

    public IfNode ParseIf()
    {
        Advance();
        return ParseIfTail();
    }

    private IfNode ParseIfTail()
    {
        var condition = ParseCondition();
        var then = ParseStatement();
        IStatementNode? otherwise = null;

        if (Match("else"))
        {
            otherwise = ParseStatement();
        }
        else if (Match("elif"))
        {
            otherwise = ParseIfTail();
        }

        return new IfNode(condition, then, otherwise);
    }

    public SwitchNode ParseSwitch()
    {
        Advance();
        var scrutinee = ParseCondition();
        Consume("{", "'{' expected");
        var branches = new List<SwitchBranchNode>();

        do
        {
            Consume("case", "'case' expected");
            var pattern = ParsePattern();
            Consume("->", "'->' expected");
            var statements = new List<IStatementNode>();

            do
            {
                statements.Add(ParseStatement());
            }
            while (!Check("|") && !Check("}"));

            branches.Add(new SwitchBranchNode(pattern, new BlockNode(statements)));
        }
        while (Match("|"));

        Consume("}", "'}' expected");
        OptionalSemicolon();
        return new SwitchNode(scrutinee, branches);
    }

    private IPatternNode ParsePattern()
    {
        var pattern = ParsePatternPrimary();

        return Match(":")
            ? new SExpressionPatternNode("cons", [pattern, ParsePattern()])
            : pattern;
    }

    private IPatternNode ParsePatternPrimary()
    {
        if (Match("_"))
        {
            return new WildcardPatternNode();
        }

        if (Match("#"))
        {
            if (Current.Text is not ("int" or "string" or "array" or "sexp"))
            {
                throw Error("Unknown pattern type");
            }

            return new TypePatternNode("#" + Advance().Text);
        }

        if (IsIdentifier(Current.Text))
        {
            string name = Advance().Text;
            var pattern = Match("@") ? ParsePattern() : new WildcardPatternNode();
            return new BindPatternNode(name, pattern);
        }

        if (int.TryParse(Current.Text, out int value))
        {
            Advance();
            return new LiteralPatternNode(new ConstantNode(value));
        }

        if (IsString(Current.Text))
        {
            return new LiteralPatternNode(new StringNode(JsonSerializer.Deserialize<string>(Advance().Text)!));
        }

        if (IsCharacter(Current.Text))
        {
            return new LiteralPatternNode(new StringNode(ParseCharacter(Advance())));
        }

        if (IsUpperIdentifier(Current.Text))
        {
            string name = Advance().Text;
            return new SExpressionPatternNode(name, Match("(") ? ParsePatternElements(")") : []);
        }

        if (Match("["))
        {
            return new ArrayPatternNode(ParsePatternElements("]"));
        }

        if (Match("{"))
        {
            var elements = ParsePatternElements("}");
            IPatternNode result = new SExpressionPatternNode("nil", []);

            for (int i = elements.Count - 1; i >= 0; i--)
            {
                result = new SExpressionPatternNode("cons", [elements[i], result]);
            }

            return result;
        }

        if (Match("("))
        {
            var pattern = ParsePattern();
            Consume(")", "')' expected");
            return pattern;
        }

        return Fail<IPatternNode>("Pattern expected");
    }

    private IReadOnlyList<IPatternNode> ParsePatternElements(string end)
    {
        var patterns = new List<IPatternNode>();

        if (!Check(end))
        {
            do
            {
                patterns.Add(ParsePattern());
            }
            while (Match(","));
        }

        Consume(end, $"'{end}' expected");
        return patterns;
    }

    public VariableDeclarationNode ParseVariableDeclaration()
    {
        Advance();
        var variables = new List<(string Name, IExpressionNode? Initializer)>();

        do
        {
            var name = ConsumeIdentifier();
            var initializer = Match("=") ? ParseExpression() : null;
            variables.Add((name, initializer));
        }
        while (Match(","));

        Consume(";", "';' expected");
        return new VariableDeclarationNode(variables);
    }

    public FunctionDeclarationNode ParseFunctionDeclaration()
    {
        Advance();
        var name = ConsumeIdentifier();
        Consume("(", "'(' expected");
        var parameters = new List<string>();

        if (!Check(")"))
        {
            do
            {
                parameters.Add(ConsumeIdentifier());
            }
            while (Match(","));
        }

        Consume(")", "')' expected");
        Consume("{", "'{' expected");
        var body = new BlockNode(ParseStatements());
        Consume("}", "'}' expected");
        OptionalSemicolon();
        return new FunctionDeclarationNode(name, parameters, body);
    }

    public ReturnNode ParseReturn()
    {
        Advance();
        var expression = Check(";") || Check("}") || Check("|")
            ? null
            : ParseExpression();
        OptionalSemicolon();
        return new ReturnNode(expression);
    }

    private FunctionCallNode ParseFunctionCall(string name)
    {
        Consume("(", "'(' expected");
        var arguments = new List<IExpressionNode>();

        if (!Check(")"))
        {
            do
            {
                arguments.Add(ParseExpression());
            }
            while (Match(","));
        }

        Consume(")", "')' expected");
        return new FunctionCallNode(name, arguments);
    }

    public SkipNode ParseSkip()
    {
        Advance();
        OptionalSemicolon();
        return new SkipNode();
    }

    public BlockNode ParseBlock()
    {
        Advance();
        var statements = ParseStatements();
        Consume("}", "'}' expected");
        return new BlockNode(statements);
    }

    private IExpressionNode ParseCondition()
    {
        Consume("(", "'(' expected");
        var expression = ParseExpression();
        Consume(")", "')' expected");
        return expression;
    }

    private IExpressionNode ParseExpression()
    {
        return ParseOr();
    }

    private IExpressionNode ParseOr()
    {
        return ParseBinary(ParseAnd, ["!!"]);
    }

    private IExpressionNode ParseAnd()
    {
        return ParseBinary(ParseEquality, ["&&"]);
    }

    private IExpressionNode ParseEquality()
    {
        return ParseBinary(ParseRelation, ["==", "!="]);
    }

    private IExpressionNode ParseRelation()
    {
        return ParseBinary(ParseCons, ["<", "<=", ">", ">="]);
    }

    private IExpressionNode ParseCons()
    {
        var expression = ParseAdditive();

        if (Match(":"))
        {
            if (!_operatorCatalog.TryGetBinary(":", out var operation))
            {
                throw Error("Binary operator expected");
            }

            return new BinaryNode(expression, operation, ParseCons());
        }

        return expression;
    }

    private IExpressionNode ParseAdditive()
    {
        return ParseBinary(ParseMultiplicative, ["+", "-"]);
    }

    private IExpressionNode ParseMultiplicative()
    {
        return ParseBinary(ParsePostfix, ["*", "/", "%"]);
    }

    private IExpressionNode ParseBinary(Func<IExpressionNode> next, IReadOnlyCollection<string> symbols)
    {
        var expression = next();
        while (symbols.Contains(Current.Text))
        {
            if (!_operatorCatalog.TryGetBinary(Current.Text, out var operation))
            {
                throw Error("Binary operator expected");
            }

            Advance();
            expression = new BinaryNode(expression, operation, next());
        }

        return expression;
    }

    private IExpressionNode ParsePrimary()
    {
        if (int.TryParse(Current.Text, out var value))
        {
            Advance();
            return new ConstantNode(value);
        }

        if (IsIdentifier(Current.Text))
        {
            var name = Advance().Text;
            return Check("(") ? ParseFunctionCall(name) : new VariableNode(name);
        }

        if (IsUpperIdentifier(Current.Text))
        {
            return ParseSExpression();
        }

        if (IsString(Current.Text))
        {
            string stringValue = JsonSerializer.Deserialize<string>(Advance().Text)!;

            return new StringNode(stringValue);
        }

        if (IsCharacter(Current.Text))
        {
            string characterValue = ParseCharacter(Advance());

            return new StringNode(characterValue);
        }

        if (Match("["))
        {
            return ParseArrayLiteral();
        }

        if (Match("{"))
        {
            return ParseListLiteral();
        }

        if (Match("("))
        {
            var expression = ParseExpression();
            Consume(")", "')' expected");
            return expression;
        }

        return Fail<IExpressionNode>("Expression expected");
    }

    private SExpressionNode ParseSExpression()
    {
        string name = Advance().Text;
        var arguments = new List<IExpressionNode>();

        if (!Match("("))
        {
            return new SExpressionNode(name, arguments);
        }

        if (!Check(")"))
        {
            arguments.Add(ParseExpression());

            while (Match(","))
            {
                arguments.Add(ParseExpression());
            }
        }

        Consume(")", "')' expected");

        return new SExpressionNode(name, arguments);
    }

    private IExpressionNode ParsePostfix()
    {
        return ParsePostfix(ParsePrimary());
    }

    private IExpressionNode ParsePostfix(IExpressionNode expression)
    {
        while (true)
        {
            if (Match("["))
            {
                var index = ParseExpression();
                Consume("]", "']' expected");
                expression = new ElementNode(expression, index);
                continue;
            }

            if (Match("."))
            {
                Consume("length", "'length' expected");
                expression = new LengthNode(expression);
                continue;
            }

            return expression;
        }
    }

    private IExpressionNode ParseListLiteral()
    {
        var elements = new List<IExpressionNode>();

        if (!Check("}"))
        {
            do
            {
                elements.Add(ParseExpression());
            }
            while (Match(","));
        }

        Consume("}", "'}' expected");
        IExpressionNode result = new SExpressionNode("nil", []);

        for (int i = elements.Count - 1; i >= 0; i--)
        {
            result = new SExpressionNode("cons", [elements[i], result]);
        }

        return result;
    }

    private ArrayNode ParseArrayLiteral()
    {
        var elements = new List<IExpressionNode>();

        if (!Check("]"))
        {
            elements.Add(ParseExpression());

            while (Match(","))
            {
                elements.Add(ParseExpression());
            }
        }

        Consume("]", "']' expected");

        return new ArrayNode(elements);
    }

    private string ConsumeIdentifier()
    {
        if (IsIdentifier(Current.Text))
        {
            return Advance().Text;
        }

        throw Error("Variable name expected");
    }

    private static bool IsIdentifier(string text)
    {
        return text.Length > 0 &&
               char.IsLower(text[0]) &&
               text.All(character => char.IsLetterOrDigit(character) || character is '_' or '\'');
    }

    private static bool IsString(string text)
    {
        return text.Length >= 2 && text[0] == '"' && text[^1] == '"';
    }

    private static bool IsCharacter(string text)
    {
        return text.Length >= 3 && text[0] == '\'' && text[^1] == '\'';
    }

    private static string ParseCharacter(Token token)
    {
        string value = token.Text[1..^1];

        string character = value switch
        {
            "\\n" => "\n",
            "\\r" => "\r",
            "\\t" => "\t",
            "\\'" => "'",
            "\\\\" => "\\",
            _ => value
        };

        if (character.Length != 1)
        {
            throw new ParseException($"Character value must contain one character at ({token.Line}:{token.Column})");
        }

        return character;
    }

    private static bool IsUpperIdentifier(string text)
    {
        return text.Length > 0 &&
               char.IsUpper(text[0]) &&
               text.All(character => char.IsLetterOrDigit(character) || character is '_' or '\'');
    }

    private bool Match(string text)
    {
        if (!Check(text))
        {
            return false;
        }

        Advance();
        return true;
    }
    private bool Check(string text)
    {
        return Current.Text == text;
    }

    public bool IsCurrent(string text)
    {
        return Check(text);
    }

    public bool IsCurrentIdentifier()
    {
        return IsIdentifier(Current.Text);
    }
    private Token Consume(string text, string message)
    {
        if (Check(text))
        {
            return Advance();
        }

        throw Error(message);
    }
    private void OptionalSemicolon()
    {
        Match(";");
    }
    private Token Advance()
    {
        if (!Check(string.Empty))
        {
            _position++;
        }

        return Previous;
    }
    private Token Current => _tokens[_position];

    private Token Previous => _tokens[_position - 1];

    private ParseException Error(string message)
    {
        return new ParseException($"{message} at ({Current.Line}:{Current.Column})");
    }

    private T Fail<T>(string message)
    {
        throw Error(message);
    }
    private sealed class ParseException(string message) : Exception(message);
}
