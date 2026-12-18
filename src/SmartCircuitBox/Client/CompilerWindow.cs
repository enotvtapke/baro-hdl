using Barotrauma;
using Microsoft.Xna.Framework;

namespace SmartCircuitBox;

public sealed class CompilerWindow
{
    private readonly GUIListBox _editorScroll;
    private readonly GUITextBox _editor;
    private readonly GUIListBox _terminal;
    private readonly GUITextBlock _fpgas;

    private string _syncedSource = "";
    private (int Installed, int Required) _shownFpgas = (-1, -1);

    public CompilerWindow(GUIFrame frame, Action<string> compile, Action showCircuit)
    {
        var content = new GUILayoutGroup(
            new RectTransform(frame.Rect.Size - GUIStyle.ItemFrameMargin, frame.RectTransform, Anchor.Center)
            {
                AbsoluteOffset = GUIStyle.ItemFrameOffset
            }
        )
        {
            RelativeSpacing = 0.02f,
            Stretch = true
        };

        _editorScroll = new GUIListBox(new RectTransform(new Vector2(1f, 0.6f), content.RectTransform));
        _editor = new GUITextBox(
            new RectTransform(Vector2.One, _editorScroll.Content.RectTransform), font: GUIStyle.MonospacedFont,
            textAlignment: Alignment.TopLeft, wrap: true, style: "GUITextBoxNoBorder"
        )
        {
            OnEnterPressed = InsertNewline
        };
        _editor.OnTextChanged += FitEditorToText;

        _terminal = new GUIListBox(new RectTransform(new Vector2(1f, 0.25f), content.RectTransform));

        var controls = new GUILayoutGroup(
            new RectTransform(new Vector2(1f, 0.11f), content.RectTransform), isHorizontal: true, Anchor.CenterLeft
        )
        {
            RelativeSpacing = 0.02f,
            Stretch = true
        };
        FpgaSlots = new GUIFrame(new RectTransform(new Vector2(0.16f, 1f), controls.RectTransform), style: null).RectTransform;
        _fpgas = new GUITextBlock(new RectTransform(new Vector2(0.44f, 1f), controls.RectTransform), "", wrap: true);
        Button(controls, "smartcircuitbox.showcircuit", showCircuit);
        Button(controls, "smartcircuitbox.compile", () => compile(_editor.Text));
    }

    public RectTransform FpgaSlots { get; }

    public void Show(string source, string output)
    {
        if (_editor.Text == _syncedSource) _editor.Text = source;
        _syncedSource = source;

        _terminal.Content.ClearChildren();
        _ = new GUITextBlock(
            new RectTransform(new Vector2(1f, 0f), _terminal.Content.RectTransform, Anchor.TopCenter), output,
            font: GUIStyle.MonospacedFont, wrap: true
        )
        {
            CanBeFocused = false
        };
        _terminal.RecalculateChildren();
        _terminal.UpdateScrollBarSize();
    }

    public void ShowFpgas(int installed, int required)
    {
        if (_shownFpgas == (installed, required)) return;

        _shownFpgas = (installed, required);
        _fpgas.Text = TextManager.GetWithVariables(
            "smartcircuitbox.fpgas", ("[installed]", installed.ToString()), ("[required]", required.ToString())
        );
        _fpgas.TextColor = installed < required ? GUIStyle.Red : GUIStyle.TextColorNormal;
    }

    private static void Button(GUILayoutGroup parent, string label, Action click) =>
        _ = new GUIButton(new RectTransform(new Vector2(0.18f, 0.8f), parent.RectTransform), TextManager.Get(label))
        {
            OnClicked = (_, _) =>
            {
                click();
                return true;
            }
        };

    private static bool InsertNewline(GUITextBox editor, string text)
    {
        var caret = editor.CaretIndex;
        editor.Text = $"{text[..caret]}\n{text[caret..]}";
        editor.CaretIndex = caret + 1;
        return true;
    }

    private bool FitEditorToText(GUITextBox editor, string text)
    {
        if (text.Length > BaroCompiler.MaxSourceLength)
        {
            editor.Text = text[..BaroCompiler.MaxSourceLength];
            return true;
        }

        var textHeight = (int)editor.Font.MeasureString(editor.WrappedText).Y + GUI.IntScale(10);
        editor.RectTransform.NonScaledSize = new Point(
            editor.RectTransform.NonScaledSize.X, Math.Max(_editorScroll.Content.Rect.Height, textHeight)
        );
        _editorScroll.UpdateScrollBarSize();
        return true;
    }
}
