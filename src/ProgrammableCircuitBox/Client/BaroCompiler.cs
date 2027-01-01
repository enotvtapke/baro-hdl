using Barotrauma;
using Barotrauma.Networking;
using ProgrammableCircuitBox.Circuits;
using ProgrammableCircuitBox.Networking;
using NodeType = Barotrauma.CircuitBoxInputOutputNode.Type;

namespace ProgrammableCircuitBox;

public sealed partial class BaroCompiler
{
    private CompilerWindow? _window;
    private bool _compilerOpen = true;

    public override bool RecreateGUIOnResolutionChange => true;

    public override void OnItemLoaded()
    {
        base.OnItemLoaded();
        ShowState();
    }

    public override bool Select(Character character)
    {
        if (character == Character.Controlled && CompilerClient.IsConnected) CompilerClient.RequestState(this);
        return base.Select(character);
    }

    public override void UpdateHUDComponentSpecific(Character character, float deltaTime, Camera cam)
    {
        if (NeedsFpgas) _window?.ShowRequiredFpgas(RequiredFpgas, IsStarved);
        _window?.ShowLocked(CompilationLocked);
    }

    public void Apply(CompilerState state)
    {
        Source = state.Source;
        Output = state.Output;
        ShowState();
    }

    public void ClientEventRead(IReadMessage msg, float sendingTime)
    {
        switch ((CircuitEventKind)msg.ReadByte())
        {
            case CircuitEventKind.Reset:
                CircuitWiper.Wipe(Box);
                INetSerializableStruct.Read<PortNode>(msg).ApplyTo(PortLayout.Node(Box, NodeType.Input));
                break;
            case CircuitEventKind.OutputPorts:
                INetSerializableStruct.Read<PortNode>(msg).ApplyTo(PortLayout.Node(Box, NodeType.Output));
                break;
            case CircuitEventKind.Parts:
                Add(INetSerializableStruct.Read<CircuitParts>(msg));
                break;
        }
    }

    protected override bool ShouldDrawHUDComponentSpecific(Character character) =>
        _compilerOpen && character == Character.Controlled && character.SelectedItem == Item;

    protected override void CreateGUI()
    {
        _window = new CompilerWindow(GuiFrame, Compile, showCircuit: () => ShowCompiler(false));
        if (_fpgaContainer is not null) _fpgaContainer.Inventory.RectTransform = _window.FpgaSlots;
        AddCompilerButtonToCircuitWindow(_window.CircuitButtonPlacement);
        ShowState();
    }

    partial void InitProjSpecific() => CreateGUI();

    partial void PublishState() => ShowState();

    private void ShowState() => _window?.Show(Source, Output);

    private void Add(CircuitParts parts)
    {
        foreach (var component in parts.Components) Box.AddComponentFromData(component);
        foreach (var wire in parts.Wires) Box.AddWireFromData(wire);
    }

    private void Compile(string source)
    {
        if (CompilerClient.IsConnected) CompilerClient.RequestCompile(this, source);
        else Submit(source, Character.Controlled);
    }

    private void AddCompilerButtonToCircuitWindow(CornerPlacement placement) =>
        CompilerWindow.Button(placement.In(Box.GuiFrame), "programmablecircuitbox.showcompiler", () => ShowCompiler(true));

    private void ShowCompiler(bool open)
    {
        _compilerOpen = open;
        if (_fpgaContainer is null) return;

        _fpgaContainer.CanBeSelected = open;
        _fpgaContainer.DrawInventory = open;
    }
}
