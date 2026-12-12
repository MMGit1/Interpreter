using VirtualMachine.Commands;

namespace AssemblyGenerator.CodeGeneration;

public interface IAssemblyGenerator
{
    AssemblyGenerationResult Generate(IReadOnlyList<ICommand> commands);
}
