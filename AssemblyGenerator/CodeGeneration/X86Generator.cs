using System.Text;
using VirtualMachine.Commands;
using VirtualMachine.Commands.BinaryOperators;
using VirtualMachine.Contexts;

namespace AssemblyGenerator.CodeGeneration;

public sealed class X86Generator : IAssemblyGenerator
{
    private readonly Dictionary<string, int> _globals = new();
    private readonly List<string> _body = [];
    private int _stackDepth;
    private int _localCount;
    private bool _hasFrame;
    private bool _ended;

    public AssemblyGenerationResult Generate(IReadOnlyList<ICommand> commands)
    {
        _globals.Clear();
        _body.Clear();
        _stackDepth = 0;
        _localCount = 0;
        _hasFrame = false;
        _ended = false;

        try
        {
            for (var index = 0; index < commands.Count; index++)
            {
                if (_ended)
                {
                    throw new AssemblyGenerationException("Instructions after END are not supported");
                }

                Emit(commands[index], index);
            }

            if (_hasFrame && !_ended)
            {
                throw new AssemblyGenerationException("Missing END instruction");
            }

            if (_stackDepth != 0)
            {
                throw new AssemblyGenerationException("Operand stack must be empty at the end of the program");
            }

            return new AssemblyGenerationResult.Success(BuildAssembly());
        }
        catch (AssemblyGenerationException exception)
        {
            return new AssemblyGenerationResult.Failure(exception.Message);
        }
    }

    private void Emit(ICommand command, int index)
    {
        switch (command)
        {
            case Begin begin when index == 0 && begin.ArgumentCount == 0 &&
                                  begin.LocalCount >= 0 && begin.LocalCount <= (int.MaxValue - 15) / 8:
                _hasFrame = true;
                _localCount = begin.LocalCount;
                break;
            case End:
                _ended = true;
                break;
            case Const constant:
                Append($"mov eax, {constant.Value}", "push rax");
                _stackDepth++;
                break;
            case Load load:
                Append($"mov eax, {Address(load.Location)}", "push rax");
                _stackDepth++;
                break;
            case Store store:
                RequireStack(1);
                Append("pop rax", $"mov {Address(store.Location, true)}, eax");
                _stackDepth--;
                break;
            case BinaryOperationCommand binary:
                EmitBinary(binary.Operation);
                break;
            default:
                throw new AssemblyGenerationException($"Unsupported instruction: {command.GetType().Name}");
        }
    }

    private void EmitBinary(IBinaryOperation operation)
    {
        RequireStack(2);
        Append("pop rcx", "pop rax");

        switch (operation)
        {
            case Add:
                Append("add eax, ecx");
                break;
            case Subtract:
                Append("sub eax, ecx");
                break;
            case Multiply:
                Append("imul eax, ecx");
                break;
            case Divide:
                Append("cdq", "idiv ecx");
                break;
            case Modulo:
                Append("cdq", "idiv ecx", "mov eax, edx");
                break;
            default:
                throw new AssemblyGenerationException($"Unsupported binary operation: {operation.GetType().Name}");
        }

        Append("push rax");
        _stackDepth--;
    }

    private string Address(VariableLocation location, bool store = false)
    {
        return location switch
        {
            VariableLocation.Glob global => GlobalAddress(global.Name, store),
            VariableLocation.Legacy legacy => GlobalAddress(legacy.Name, store),
            VariableLocation.Loc local when _hasFrame && local.Index >= 0 && local.Index < _localCount =>
                $"DWORD PTR [rbp - {8 * (local.Index + 1)}]",
            _ => throw new AssemblyGenerationException("Invalid variable location")
        };
    }

    private string GlobalAddress(string name, bool store)
    {
        if (!_globals.TryGetValue(name, out int slot))
        {
            if (!store)
            {
                throw new AssemblyGenerationException($"Undefined variable: {name}");
            }

            slot = _globals.Count;
            _globals.Add(name, slot);
        }

        return $"DWORD PTR [rip + .Lglobal{slot}]";
    }

    private void RequireStack(int count)
    {
        if (_stackDepth < count)
        {
            throw new AssemblyGenerationException("Operand stack underflow");
        }
    }

    private void Append(params string[] instructions)
    {
        _body.AddRange(instructions);
    }

    private string BuildAssembly()
    {
        var assembly = new StringBuilder();
        assembly.AppendLine(".intel_syntax noprefix");

        if (_globals.Count > 0)
        {
            assembly.AppendLine(".bss");
            assembly.AppendLine(".balign 4");

            for (var slot = 0; slot < _globals.Count; slot++)
            {
                assembly.AppendLine($".Lglobal{slot}: .zero 4");
            }
        }

        assembly.AppendLine(".text");
        assembly.AppendLine(".globl main");
        assembly.AppendLine("main:");
        assembly.AppendLine("    push rbp");
        assembly.AppendLine("    mov rbp, rsp");

        var frameSize = (_localCount * 8 + 15) / 16 * 16;

        if (frameSize > 0)
        {
            assembly.AppendLine($"    sub rsp, {frameSize}");

            for (var slot = 0; slot < _localCount; slot++)
            {
                assembly.AppendLine($"    mov DWORD PTR [rbp - {8 * (slot + 1)}], 0");
            }
        }

        foreach (var instruction in _body)
        {
            assembly.AppendLine($"    {instruction}");
        }

        assembly.AppendLine("    xor eax, eax");
        assembly.AppendLine("    leave");
        assembly.AppendLine("    ret");
        assembly.AppendLine(".section .note.GNU-stack,\"\",@progbits");

        return assembly.ToString();
    }
}
