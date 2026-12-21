using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Compiler;
using Compiler.Diagnostics;
using Compiler.Target;
using ProgrammableCircuitBox.Circuits;
using ProgrammableCircuitBox.Networking;

namespace ProgrammableCircuitBox;

public sealed partial class BaroCompiler : ItemComponent, IServerSerializable
{
    public const int MaxSourceLength = 16_000;

    private static readonly Identifier Fpga = "fpgacircuit".ToIdentifier();

    private CircuitAssembler? _assembly;

    public BaroCompiler(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
        MoveFpgaContainerBehindCircuitContainers();
        InitProjSpecific();
    }

    [Serialize("", IsPropertySaveable.Yes)]
    public string Source { get; set; } = "";

    [Serialize("", IsPropertySaveable.Yes)]
    public string Output { get; set; } = "";

    [Editable, Serialize(false, IsPropertySaveable.Yes,
        description: "A compilation-locked box keeps its program and circuit as they are and runs without FPGA circuits.")]
    public bool CompilationLocked { get; set; }

    public bool IsStarved { get; private set; }

    public CircuitBox Box => Item.GetComponent<CircuitBox>();

    public int InstalledFpgas => FpgaContainer.Inventory.AllItems.Count(fpga => fpga.Prefab.Identifier == Fpga);

    public int RequiredFpgas => Box.Components.Count(IsCompiled);

    public CompilerState State => new(Item.ID, Source, Output);

    private bool IsAssembling => _assembly is { IsDone: false };

    private List<ushort> HandPlacedComponents =>
        Box.Components.Where(component => !IsCompiled(component)).Select(component => component.ID).ToList();

    private ItemContainer FpgaContainer => Item.GetComponent<ItemContainer>();

    public static BaroCompiler? Find(ushort itemId) => (Entity.FindEntityByID(itemId) as Item)?.GetComponent<BaroCompiler>();

    public bool IsCompiled(CircuitBoxComponent component) => component.UsedResource == Item.Prefab;

    public override void Update(float deltaTime, Camera cam)
    {
        FpgaContainer.Locked = CompilationLocked;
        IsStarved = !CompilationLocked && InstalledFpgas < RequiredFpgas;
    }

    public void Submit(string source, Character? user)
    {
        if (IsAssembling || CompilationLocked) return;

        Source = source;
        var options = new CompilationOptions { SourceRoots = ModPackages.SourceRoots };
        Output = Build(Compilation.OfText(source, options), user);
        PublishState();
    }

    private string Build(ICompilationResult result, Character? user)
    {
        var diagnostics = DiagnosticRenderer.RenderAll(result.Diagnostics);
        if (result is not CircuitResult { Circuit: var circuit }) return diagnostics;

        var required = circuit.Netlist.Components.Count;
        if (required > InstalledFpgas)
            return $"Error: Circuit needs {required} FPGA circuits, but the box holds {InstalledFpgas}";

        Rebuild(circuit, user);
        var summary = $"Compiled into {required} components and {circuit.Netlist.Wires.Count} wires";
        return diagnostics.Length == 0 ? summary : $"{diagnostics}\n\n{summary}";
    }

    private void Rebuild(Circuit circuit, Character? user)
    {
        Box.CreateRefundItemsForUsedResources(HandPlacedComponents, user);
        CircuitWiper.Wipe(Box);
        _assembly = new CircuitAssembler(Box, circuit, user, compiledMarker: Item.Prefab);
        PublishReset(_assembly.Ports);
        _assembly.Assemble(onAssembled: () => PublishCircuit());
    }

    private void MoveFpgaContainerBehindCircuitContainers() =>
        Box.containers.Where(container => container != FpgaContainer).Append(FpgaContainer).ToArray()
            .CopyTo(Box.containers, 0);

    partial void InitProjSpecific();

    partial void PublishState();

    partial void PublishReset(PortLayout ports);

    partial void PublishCircuit();
}
