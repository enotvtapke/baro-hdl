using System.Xml.Linq;
using Barotrauma;
using Barotrauma.Plugins;

namespace ProgrammableCircuitBox.Conversion;

public static class VanillaExport
{
    private const string Command = "converttovanilla";
    private const string ExportSuffix = " Vanilla";

    public static void Register() =>
        GameConsole.RegisterCommand(
            Command,
            $"{Command} [submarine name]: save a copy of the submarine, by default the one being edited, in which " +
            "every Programmable Circuit Box is an ordinary circuit box, so the copy does not need the mod",
            CommandFlags.DoNotRelayToServer,
            args => Export(string.Join(' ', args))
        );

    private static void Export(string name)
    {
        var submarine = name.Length == 0
            ? Submarine.MainSub?.Info
            : SubmarineInfo.SavedSubmarines.FirstOrDefault(saved => saved.Name == name);
        if (submarine is not { FilePath.Length: > 0 } || SubmarineInfo.OpenFile(submarine.FilePath)?.Root is not { } content)
        {
            GameConsole.ThrowError(
                name.Length == 0 ? "There is no saved submarine to convert" : $"Cannot open submarine '{name}'"
            );
            return;
        }

        var converted = VanillaBoxes.ReplaceProgrammableBoxes(content);
        if (converted == 0)
        {
            GameConsole.NewMessage($"'{submarine.Name}' has no Programmable Circuit Boxes to convert");
            return;
        }

        var exportName = submarine.Name + ExportSuffix;
        var folder = Path.Combine(ContentPackage.LocalModsDir, exportName);
        content.SetAttributeValue("name", exportName);
        Directory.CreateDirectory(folder);
        SaveUtil.CompressStringToFile(Path.Combine(folder, $"{exportName}.sub"), content.ToString());
        Package(exportName, FileType(submarine)).Save(Path.Combine(folder, ContentPackage.FileListFileName));
        GameConsole.NewMessage(
            $"Saved '{exportName}' in {folder} with {converted} Programmable Circuit Boxes turned into circuit boxes. " +
            "Enable it in the Mods menu to open it."
        );
    }

    private static XDocument Package(string name, string fileType) =>
        new(new XElement("contentpackage",
            new XAttribute("name", name),
            new XAttribute("modversion", "1.0.0"),
            new XAttribute("corepackage", "False"),
            new XAttribute("gameversion", GameMain.Version),
            new XElement(fileType, new XAttribute("file", $"{ContentPath.ModDirStr}/{name}.sub"))
        ));

    private static string FileType(SubmarineInfo submarine)
    {
        var file = ContentPackageManager.EnabledPackages.All
            .SelectMany(package => package.GetFiles<BaseSubFile>())
            .FirstOrDefault(file => Path.GetFullPath(file.Path.Value) == Path.GetFullPath(submarine.FilePath));
        return (file?.GetType() ?? typeof(SubmarineFile)).Name[..^"File".Length];
    }
}
