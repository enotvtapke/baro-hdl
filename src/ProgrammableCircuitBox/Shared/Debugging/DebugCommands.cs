using System.Xml.Linq;
using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Plugins;

namespace ProgrammableCircuitBox;

public sealed partial class Plugin
{
    private static readonly IDebugConsole GameConsole = PluginServiceProvider.GetService<IDebugConsole>();

    private static BaroCompiler? Box =>
        Item.ItemList.Select(item => item.GetComponent<BaroCompiler>()).LastOrDefault(compiler => compiler is not null);

    partial void RegisterDebugCommands()
    {
        Register("pcb_spawn", "pcb_spawn: spawn a Programmable Circuit Box next to the submarine", _ => Spawn());
        Register("pcb_fpgas", "pcb_fpgas <count>: set the number of FPGA circuits in the box", OnBox(SetFpgas));
        Register("pcb_compile", "pcb_compile <file>: compile a Baro program into the box", OnBox(Compile));
        Register("pcb_signal", "pcb_signal <pin>=<value>...: send signals into pins of the box", OnBox(SendSignals));
        Register("pcb_dump", "pcb_dump <file>: write the state of the box to a file", OnBox(Dump));
        Register("pcb_set", "pcb_set <property> <value>: set a property of the box or of its compiler", OnBox(Set));
        RegisterPlatformDebugCommands();
    }

    partial void RegisterPlatformDebugCommands();

    private static void Register(string command, string help, Action<string[]> run) =>
        GameConsole.RegisterCommand(command, help, CommandFlags.None, args => run(args));

    private static Action<string[]> OnBox(Action<BaroCompiler, string[]> run) =>
        args =>
        {
            if (Box is { } box) run(box, args);
            else GameConsole.ThrowError("There is no Programmable Circuit Box; spawn one with pcb_spawn");
        };

    private static void Spawn() =>
        Entity.Spawner.AddItemToSpawnQueue(
            ItemPrefab.Prefabs["programmablecircuitbox"], Submarine.MainSub.WorldPosition,
            onSpawned: item => GameConsole.NewMessage($"Spawned Programmable Circuit Box {item.ID}")
        );

    private static void SetFpgas(BaroCompiler box, string[] args)
    {
        box.SetFpgas(int.Parse(args[0]));
        GameConsole.NewMessage($"Box will hold {args[0]} FPGA circuits");
    }

    private static void Compile(BaroCompiler box, string[] args)
    {
        box.Submit(File.ReadAllText(args[0]), user: null);
        GameConsole.NewMessage(box.Output);
    }

    private static void SendSignals(BaroCompiler box, string[] args)
    {
        foreach (var (pin, value) in args.Select(arg => arg.Split('=')).Select(parts => (parts[0], parts[1])))
            Connection.SendSignalIntoConnection(
                default(Signal) with { value = value }, box.Item.Connections.First(connection => connection.Name == pin)
            );
    }

    private static void Set(BaroCompiler box, string[] args)
    {
        var name = args[0].ToIdentifier();
        ISerializableEntity owner = box.SerializableProperties.ContainsKey(name) ? box : box.Box;
        owner.SerializableProperties[name].TrySetValue(owner, args[1]);
        GameConsole.NewMessage($"{args[0]} is {owner.SerializableProperties[name].GetValue(owner)}");
    }

    private static void Dump(BaroCompiler box, string[] args)
    {
        var contained = box.Box.Components.Select(component => component.Item)
            .Concat(box.Box.Wires.SelectMany(wire => wire.BackingWire.TryUnwrap(out var item) ? new[] { item } : []));
        var dump = new XElement("Dump",
            new XAttribute("installedfpgas", box.InstalledFpgas),
            new XAttribute("requiredfpgas", box.RequiredFpgas),
            new XAttribute("starved", box.IsStarved),
            new XAttribute("compilationlocked", box.CompilationLocked),
            new XAttribute("editingblocked", box.Box.IsLocked()),
            new XAttribute("boxes", Item.ItemList.Count(item => item.Prefab == box.Item.Prefab)),
            box.Item.Connections.Where(connection => connection.IsOutput).Select(connection =>
                new XElement("Output",
                    new XAttribute("pin", connection.Name),
                    new XAttribute("lastsent", connection.LastSentSignal.value ?? "")
                )
            )
        );
        box.Item.Save(dump);
        foreach (var item in contained) item.Save(dump);
        File.WriteAllText(args[0], dump.ToString());
        GameConsole.NewMessage($"Wrote the box state to {args[0]}");
    }
}
