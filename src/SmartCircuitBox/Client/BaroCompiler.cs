using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;
using SmartCircuitBox.Circuits;
using SmartCircuitBox.Networking;

namespace SmartCircuitBox;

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

    public override void UpdateHUDComponentSpecific(Character character, float deltaTime, Camera cam) =>
        _window?.ShowFpgas(InstalledFpgas, RequiredFpgas);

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
                INetSerializableStruct.Read<PortLayout>(msg).ApplyTo(Box);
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
        FpgaContainer.Inventory.RectTransform = _window.FpgaSlots;
        AddCompilerButtonToCircuitWindow();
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

    private void AddCompilerButtonToCircuitWindow() =>
        _ = new GUIButton(
            new RectTransform(new Vector2(0.12f, 0.04f), Box.GuiFrame.RectTransform, Anchor.TopLeft)
            {
                RelativeOffset = new Vector2(0.03f, 0.008f)
            },
            TextManager.Get("smartcircuitbox.showcompiler"), style: "GUIButtonSmall"
        )
        {
            OnClicked = (_, _) =>
            {
                ShowCompiler(true);
                return true;
            }
        };

    private void ShowCompiler(bool open)
    {
        _compilerOpen = open;
        FpgaContainer.CanBeSelected = open;
    }
}
