using Interpreter.Ast.Expressions;
using Interpreter.Ast.Statements;
using Interpreter.Ast.Values;
using Interpreter.Exceptions;
using Interpreter.Parser.Values;

namespace Interpreter.Context;

public class InterpreterContext(
    TextReader input,
    TextWriter output)
{
    private readonly Dictionary<string, IValue> _variables = new();
    private readonly Stack<ScopeFrame> _scopes = new();
    private int _callDepth;
    private readonly InputValueParser _inputParser = new(input);

    public IValue GetVariable(string name)
    {
        foreach (var scope in _scopes)
        {
            if (scope.Variables.TryGetValue(name, out var localValue))
            {
                return localValue;
            }
        }

        if (!_variables.TryGetValue(name, out var value))
        {
            throw new UndefinedVariableException(name);
        }

        return value;
    }

    public void SetVariable(string name, IValue value)
    {
        foreach (var scope in _scopes)
        {
            if (scope.Variables.ContainsKey(name))
            {
                scope.Variables[name] = value;
                return;
            }
        }

        if (!_variables.ContainsKey(name) && _scopes.Any(scope => scope.RequiresDeclarations))
        {
            throw new UndefinedVariableException(name);
        }

        _variables[name] = value;
    }

    public void EnterScope(Dictionary<string, IValue> bindings, bool requiresDeclarations = false)
    {
        _scopes.Push(new ScopeFrame(bindings, requiresDeclarations));
    }

    public void DeclareVariable(string name)
    {
        if (!_scopes.Peek().Variables.TryAdd(name, new IntegerValue(0)))
        {
            throw new DuplicateDeclarationException(name);
        }
    }

    public void DeclareFunction(FunctionDeclaration function)
    {
        if (function.Name == "write" || !_scopes.Peek().Functions.TryAdd(function.Name, function))
        {
            throw new DuplicateDeclarationException(function.Name);
        }
    }

    public IValue CallFunction(string name, IReadOnlyList<IExpression> arguments)
    {
        FunctionDeclaration? function = null;

        foreach (var scope in _scopes)
        {
            if (scope.Functions.TryGetValue(name, out function))
            {
                break;
            }
        }

        if (function is null)
        {
            throw new UndefinedFunctionException(name);
        }

        if (function.Parameters.Count != arguments.Count)
        {
            throw new ArgumentCountException(name, function.Parameters.Count, arguments.Count);
        }

        var bindings = new Dictionary<string, IValue>();

        for (int i = 0; i < arguments.Count; i++)
        {
            bindings.Add(function.Parameters[i], arguments[i].Evaluate(this));
        }

        EnterScope(bindings, true);
        _callDepth++;

        try
        {
            function.Body.Execute(this);
            return new IntegerValue(0);
        }
        catch (ReturnException result)
        {
            return result.Value;
        }
        finally
        {
            _callDepth--;
            LeaveScope();
        }
    }

    public void EnsureInsideFunction()
    {
        if (_callDepth == 0)
        {
            throw new InvalidReturnException();
        }
    }

    public void LeaveScope()
    {
        _scopes.Pop();
    }

    public void EnsureVariableCanBeAssigned(string name)
    {
        if (_scopes.Any(scope => scope.RequiresDeclarations))
        {
            GetVariable(name);
        }
    }

    public IValue ReadInput()
    {
        return _inputParser.Read() ?? throw new NoInputException();
    }

    public void WriteOutput(IValue value)
    {
        output.WriteLine(value.Format());
    }
}
