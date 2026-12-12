using System.Text;
using VirtualMachine.Commands;
using VirtualMachine.Commands.BinaryOperators;
using VirtualMachine.Contexts;

namespace AssemblyGenerator.CodeGeneration;

public sealed class X86Generator : IAssemblyGenerator
{
    private readonly Dictionary<string, int> _globals = new();
    private readonly Dictionary<string, int> _labels = new();
    private readonly Dictionary<string, Begin> _functions = new();
    private readonly List<string> _body = [];
    private int _stackDepth;
    private int _localCount;
    private int _argumentCount;

    public AssemblyGenerationResult Generate(IReadOnlyList<ICommand> commands)
    {
        _globals.Clear();
        _labels.Clear();
        _functions.Clear();
        _body.Clear();

        try
        {
            RegisterLocations(commands);
            var mainFrame = commands.Count > 0 ? commands[0] as Begin : null;

            if (mainFrame is { ArgumentCount: not 0 })
            {
                throw new AssemblyGenerationException("Invalid main frame");
            }

            var start = mainFrame is null ? 0 : 1;
            var end = FindEnd(commands, start);

            if (mainFrame is not null && end == commands.Count)
            {
                throw new AssemblyGenerationException("Missing END instruction");
            }

            EmitFunction(commands, start, end, mainFrame, true);

            while (end + 1 < commands.Count)
            {
                if (commands[end + 1] is not Label label ||
                    end + 2 >= commands.Count || commands[end + 2] is not Begin begin)
                {
                    throw new AssemblyGenerationException("Expected a function after END");
                }

                _body.Add($"{Target(label.Name)}:");
                start = end + 3;
                end = FindEnd(commands, start);

                if (end == commands.Count)
                {
                    throw new AssemblyGenerationException("Missing END instruction");
                }

                EmitFunction(commands, start, end, begin, false);
            }

            return new AssemblyGenerationResult.Success(BuildAssembly(commands));
        }
        catch (AssemblyGenerationException exception)
        {
            return new AssemblyGenerationResult.Failure(exception.Message);
        }
    }

    private void RegisterLocations(IReadOnlyList<ICommand> commands)
    {
        for (var index = 0; index < commands.Count; index++)
        {
            switch (commands[index])
            {
                case Store { Location: VariableLocation.Glob global }:
                    _globals.TryAdd(global.Name, _globals.Count);
                    break;
                case Store { Location: VariableLocation.Legacy legacy }:
                    _globals.TryAdd(legacy.Name, _globals.Count);
                    break;
                case Label label:
                    if (!_labels.TryAdd(label.Name, index))
                    {
                        throw new AssemblyGenerationException($"Duplicate label: {label.Name}");
                    }

                    if (index + 1 < commands.Count && commands[index + 1] is Begin begin)
                    {
                        _functions.Add(label.Name, begin);
                    }
                    break;
            }
        }
    }

    private static int FindEnd(IReadOnlyList<ICommand> commands, int start)
    {
        while (start < commands.Count && commands[start] is not End)
        {
            if (commands[start] is Begin)
            {
                throw new AssemblyGenerationException("Unexpected BEGIN instruction");
            }

            start++;
        }

        return start;
    }

    private void EmitFunction(
        IReadOnlyList<ICommand> commands, int start, int end, Begin? frame, bool main)
    {
        _localCount = frame?.LocalCount ?? 0;
        _argumentCount = frame?.ArgumentCount ?? 0;

        if (_localCount < 0 || _localCount > (int.MaxValue - 15) / 8 ||
            _argumentCount < 0 || _argumentCount > (int.MaxValue - 16) / 8)
        {
            throw new AssemblyGenerationException("Invalid function frame");
        }

        var depths = AnalyzeStack(commands, start, end, main ? 0 : 1);
        Append("push rbp", "mov rbp, rsp");
        var frameSize = (_localCount * 8 + 15) / 16 * 16;

        if (frameSize > 0)
        {
            Append($"sub rsp, {frameSize}");

            for (var slot = 0; slot < _localCount; slot++)
            {
                Append($"mov DWORD PTR [rbp - {8 * (slot + 1)}], 0");
            }
        }

        for (var index = start; index < end; index++)
        {
            if (depths.TryGetValue(index, out _stackDepth))
            {
                Emit(commands[index]);
            }
        }

        Append(main ? "xor eax, eax" : "pop rax", "leave", "ret");
    }

    private Dictionary<int, int> AnalyzeStack(
        IReadOnlyList<ICommand> commands, int start, int end, int resultCount)
    {
        var depths = new Dictionary<int, int>();
        var pending = new Queue<int>();
        AddDepth(start, 0);

        while (pending.TryDequeue(out var index))
        {
            var depth = depths[index];

            if (index == end)
            {
                if (depth != resultCount)
                {
                    throw new AssemblyGenerationException("Invalid operand stack at the end of the function");
                }

                continue;
            }

            var command = commands[index];
            var (pop, push) = StackEffect(command);

            if (depth < pop)
            {
                throw new AssemblyGenerationException("Operand stack underflow");
            }

            var nextDepth = depth - pop + push;

            if (command is Jump jump)
            {
                AddDepth(LabelIndex(jump.Label), nextDepth);
                continue;
            }

            if (command is JumpIfZero zero)
            {
                AddDepth(LabelIndex(zero.Label), nextDepth);
            }
            else if (command is JumpIfNotZero nonZero)
            {
                AddDepth(LabelIndex(nonZero.Label), nextDepth);
            }

            AddDepth(index + 1, nextDepth);
        }

        return depths;

        void AddDepth(int index, int depth)
        {
            if (index < start || index > end)
            {
                throw new AssemblyGenerationException("Jump outside the function");
            }

            if (depths.TryGetValue(index, out var previous))
            {
                if (previous != depth)
                {
                    throw new AssemblyGenerationException("Inconsistent operand stack depth");
                }

                return;
            }

            depths.Add(index, depth);
            pending.Enqueue(index);
        }
    }

    private (int Pop, int Push) StackEffect(ICommand command)
    {
        return command switch
        {
            Const or Load or Read => (0, 1),
            Store or Write or Drop or JumpIfZero or JumpIfNotZero => (1, 0),
            BinaryOperationCommand => (2, 1),
            Duplicate => (1, 2),
            Label or Jump => (0, 0),
            Call call => (Function(call.Name).ArgumentCount, 1),
            _ => throw new AssemblyGenerationException($"Unsupported instruction: {command.GetType().Name}")
        };
    }

    private Begin Function(string name)
    {
        if (!_functions.TryGetValue(name, out var frame) || frame.ArgumentCount < 0 ||
            frame.ArgumentCount > (int.MaxValue - 16) / 8)
        {
            throw new AssemblyGenerationException($"Invalid function: {name}");
        }

        return frame;
    }

    private int LabelIndex(string name)
    {
        if (!_labels.TryGetValue(name, out var index))
        {
            throw new AssemblyGenerationException($"Undefined label: {name}");
        }

        return index;
    }

    private string Target(string name) => $".Llabel{LabelIndex(name)}";

    private void Emit(ICommand command)
    {
        switch (command)
        {
            case Const constant:
                Append($"mov eax, {constant.Value}", "push rax");
                break;
            case Load load:
                Append($"mov eax, {Address(load.Location)}", "push rax");
                break;
            case Store store:
                Append("pop rax", $"mov {Address(store.Location)}, eax");
                break;
            case BinaryOperationCommand binary:
                EmitBinary(binary.Operation);
                break;
            case Label label:
                _body.Add($"{Target(label.Name)}:");
                break;
            case Jump jump:
                Append($"jmp {Target(jump.Label)}");
                break;
            case JumpIfZero zero:
                Append("pop rax", "test eax, eax", $"jz {Target(zero.Label)}");
                break;
            case JumpIfNotZero nonZero:
                Append("pop rax", "test eax, eax", $"jnz {Target(nonZero.Label)}");
                break;
            case Drop:
                Append("add rsp, 8");
                break;
            case Duplicate:
                Append("mov rax, QWORD PTR [rsp]", "push rax");
                break;
            case Read:
                EmitRead();
                break;
            case Write:
                EmitWrite();
                break;
            case Call call:
                EmitCall(call.Name);
                break;
            default:
                throw new AssemblyGenerationException($"Unsupported instruction: {command.GetType().Name}");
        }
    }

    private void EmitRead()
    {
        var size = _stackDepth % 2 == 0 ? 16 : 24;
        Append($"sub rsp, {size}", "lea rsi, [rsp]", "lea rdi, [rip + .LreadFormat]",
            "xor eax, eax", "call scanf@PLT", "cmp eax, 1", "jne .LinputError",
            "mov eax, DWORD PTR [rsp]", $"add rsp, {size}", "push rax");
    }

    private void EmitWrite()
    {
        Append("pop rax", "mov esi, eax", "lea rdi, [rip + .LwriteFormat]");
        var padding = (_stackDepth - 1) % 2 != 0;

        if (padding)
        {
            Append("sub rsp, 8");
        }

        Append("xor eax, eax", "call printf@PLT");

        if (padding)
        {
            Append("add rsp, 8");
        }
    }

    private void EmitCall(string name)
    {
        var count = Function(name).ArgumentCount;
        var padding = _stackDepth % 2;

        if (padding != 0)
        {
            Append("sub rsp, 8");

            for (var index = 0; index < count; index++)
            {
                Append($"mov rax, QWORD PTR [rsp + {8 * (index + 1)}]",
                    $"mov QWORD PTR [rsp + {8 * index}], rax");
            }
        }

        Append($"call {Target(name)}");
        var size = 8 * (count + padding);

        if (size > 0)
        {
            Append($"add rsp, {size}");
        }

        Append("push rax");
    }

    private void EmitBinary(IBinaryOperation operation)
    {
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
            case Equal:
                EmitComparison("sete");
                break;
            case NotEqual:
                EmitComparison("setne");
                break;
            case Less:
                EmitComparison("setl");
                break;
            case LessOrEqual:
                EmitComparison("setle");
                break;
            case Greater:
                EmitComparison("setg");
                break;
            case GreaterOrEqual:
                EmitComparison("setge");
                break;
            case And:
                EmitLogical("and");
                break;
            case Or:
                EmitLogical("or");
                break;
            default:
                throw new AssemblyGenerationException($"Unsupported binary operation: {operation.GetType().Name}");
        }

        Append("push rax");
    }

    private void EmitComparison(string instruction)
    {
        Append("cmp eax, ecx", $"{instruction} al", "movzx eax, al");
    }

    private void EmitLogical(string instruction)
    {
        Append("test eax, eax", "setne al", "test ecx, ecx", "setne cl",
            $"{instruction} al, cl", "movzx eax, al");
    }

    private string Address(VariableLocation location)
    {
        return location switch
        {
            VariableLocation.Glob global => GlobalAddress(global.Name),
            VariableLocation.Legacy legacy => GlobalAddress(legacy.Name),
            VariableLocation.Loc local when local.Index >= 0 && local.Index < _localCount =>
                $"DWORD PTR [rbp - {8 * (local.Index + 1)}]",
            VariableLocation.Arg argument when argument.Index >= 0 && argument.Index < _argumentCount =>
                $"DWORD PTR [rbp + {16 + 8 * argument.Index}]",
            _ => throw new AssemblyGenerationException("Invalid variable location")
        };
    }

    private string GlobalAddress(string name)
    {
        if (!_globals.TryGetValue(name, out int slot))
        {
            throw new AssemblyGenerationException($"Undefined variable: {name}");
        }

        return $"DWORD PTR [rip + .Lglobal{slot}]";
    }

    private void Append(params string[] instructions)
    {
        _body.AddRange(instructions);
    }

    private string BuildAssembly(IReadOnlyList<ICommand> commands)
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

        var reads = commands.Any(command => command is Read);
        var writes = commands.Any(command => command is Write);

        if (reads || writes)
        {
            assembly.AppendLine(".section .rodata");

            if (reads)
            {
                assembly.AppendLine(".LreadFormat: .asciz \"%d\"");
            }

            if (writes)
            {
                assembly.AppendLine(".LwriteFormat: .asciz \"%d\\n\"");
            }
        }

        assembly.AppendLine(".text");
        assembly.AppendLine(".globl main");
        assembly.AppendLine("main:");

        foreach (var instruction in _body)
        {
            assembly.AppendLine(instruction.EndsWith(':') ? instruction : $"    {instruction}");
        }

        if (reads)
        {
            assembly.AppendLine(".LinputError:");
            assembly.AppendLine("    mov edi, 1");
            assembly.AppendLine("    call exit@PLT");
        }

        assembly.AppendLine(".section .note.GNU-stack,\"\",@progbits");
        return assembly.ToString();
    }
}
