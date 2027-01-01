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

    private readonly ItemContainer? _fpgaContainer;
    private CircuitAssembler? _assembly;

    public BaroCompiler(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
        _fpgaContainer = Item.GetComponents<ItemContainer>()
            .FirstOrDefault(container => container.CanBeContained(ItemPrefab.Prefabs[Fpga]));
        if (_fpgaContainer is not null) MoveBehindCircuitContainers(_fpgaContainer);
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

    public bool NeedsFpgas => _fpgaContainer is not null;

    public int InstalledFpgas =>
        _fpgaContainer?.Inventory.AllItems.Count(fpga => fpga.Prefab.Identifier == Fpga) ?? 0;

    public int RequiredFpgas => Box.Components.Count(IsCompiled);

    public CompilerState State => new(Item.ID, Source, Output);

    private bool IsAssembling => _assembly is { IsDone: false };

    private List<ushort> HandPlacedComponents =>
        Box.Components.Where(component => !IsCompiled(component)).Select(component => component.ID).ToList();

    private CircuitBoxCapacity Capacity =>
        new(
            Box.ComponentContainer!.Capacity, Box.WireContainer!.Capacity * Box.WireContainer.MaxStackSize,
            Box.Inputs.Length, Box.Outputs.Length
        );

    public static BaroCompiler? Find(ushort itemId) => (Entity.FindEntityByID(itemId) as Item)?.GetComponent<BaroCompiler>();

    public bool IsCompiled(CircuitBoxComponent component) => component.UsedResource == Item.Prefab;

    public override void Update(float deltaTime, Camera cam)
    {
        if (_fpgaContainer is not null) _fpgaContainer.Locked = CompilationLocked;
        IsStarved = NeedsFpgas && !CompilationLocked && InstalledFpgas < RequiredFpgas;
    }

    public void Submit(string source, Character? user)
    {
        if (IsAssembling || CompilationLocked) return;

        Source = source;
        var options = new CompilationOptions { SourceRoots = ModPackages.SourceRoots, BoxCapacity = Capacity };
        Output = Build(Compilation.OfText(source, options), user);
        PublishState();
    }

    private string Build(ICompilationResult result, Character? user)
    {
        var diagnostics = DiagnosticRenderer.RenderAll(result.Diagnostics);
        if (result is not CircuitResult { Circuit: var circuit }) return diagnostics;

        var required = circuit.Netlist.Components.Count;
        if (NeedsFpgas && required > InstalledFpgas)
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

    private void MoveBehindCircuitContainers(ItemContainer fpgaContainer) =>
        Box.containers.Where(container => container != fpgaContainer).Append(fpgaContainer).ToArray()
            .CopyTo(Box.containers, 0);

    partial void InitProjSpecific();

    partial void PublishState();

    partial void PublishReset(PortLayout ports);

    partial void PublishCircuit();
}
