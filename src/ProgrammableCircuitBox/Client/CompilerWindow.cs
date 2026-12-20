using Barotrauma;
using Microsoft.Xna.Framework;

namespace ProgrammableCircuitBox;

public readonly record struct CornerPlacement(Point Size, Point OffsetFromBottomRight)
{
    public static CornerPlacement Of(GUIComponent component, GUIComponent container) =>
        new(
            component.Rect.Size,
            new Point(container.Rect.Right - component.Rect.Right, container.Rect.Bottom - component.Rect.Bottom)
        );

    public RectTransform In(GUIComponent container) =>
        new(Size, container.RectTransform, Anchor.BottomRight) { AbsoluteOffset = OffsetFromBottomRight };
}

public sealed class CompilerWindow
{
    private const float Spacing = 0.02f;
    private const float HeaderHeight = 0.03f;
    private const float ConsoleHeight = 0.29f;
    private const float ControlsHeight = 0.07f;
    private const float BottomGap = 0.014f;
    private const float ProgramHeight = 1f - ConsoleHeight - ControlsHeight - BottomGap - 2 * Spacing;

    // Proportions Inventory.CreateSlots uses to fit a slot into the area it is given.
    private const float SlotSize = 60;
    private const float SlotMargin = 5;
    private const float StackIndicatorHeight = 15;

    private static Color LockedTextColor => (Color)GUIStyle.TextColorNormal * 0.8f;

    private readonly GUIListBox _editorScroll;
    private readonly GUITextBox _editor;
    private readonly GUIListBox _console;
    private readonly GUITextBlock _requiredFpgas;
    private readonly GUIButton _compileButton;
    private readonly GUIFrame _lockedNotice;

    private string _syncedSource = "";
    private (int Required, bool Missing) _shownFpgas = (-1, false);

    public CompilerWindow(GUIFrame frame, Action<string> compile, Action showCircuit)
    {
        var content = new GUILayoutGroup(
            new RectTransform(frame.Rect.Size - GUIStyle.ItemFrameMargin, frame.RectTransform, Anchor.Center)
            {
                AbsoluteOffset = GUIStyle.ItemFrameOffset
            }
        )
        {
            RelativeSpacing = Spacing
        };
        _editorScroll = new GUIListBox(Section(content, ProgramHeight, "programmablecircuitbox.program"));
        _editor = Editor(_editorScroll);
        _console = new GUIListBox(Section(content, ConsoleHeight, "programmablecircuitbox.console"));

        var controls = new GUIFrame(new RectTransform(new Vector2(1f, ControlsHeight), content.RectTransform), style: null);
        var slotSize = controls.Rect.Height;
        FpgaSlots = AreaForSlot(controls.RectTransform, slotSize);
        _requiredFpgas = new GUITextBlock(
            new RectTransform(new Vector2(0.5f, 1f), controls.RectTransform, Anchor.CenterLeft)
            {
                AbsoluteOffset = new Point(slotSize * 5 / 4, 0)
            },
            ""
        );
        var buttons = new GUILayoutGroup(
            new RectTransform(new Vector2(0.38f, 1f), controls.RectTransform, Anchor.CenterRight),
            isHorizontal: true, Anchor.CenterLeft
        )
        {
            RelativeSpacing = 0.05f,
            Stretch = true
        };
        _compileButton = Button(Half(buttons), "programmablecircuitbox.compile", () => compile(_editor.Text));
        var circuitButton = Button(Half(buttons), "programmablecircuitbox.showcircuit", showCircuit);

        _lockedNotice = LockedNotice(frame);

        content.Recalculate();
        buttons.Recalculate();
        CircuitButtonPlacement = CornerPlacement.Of(circuitButton, frame);
    }

    public RectTransform FpgaSlots { get; }

    public CornerPlacement CircuitButtonPlacement { get; }

    public static GUIButton Button(RectTransform area, string label, Action click) =>
        new GUIButton(area, TextManager.Get(label))
        {
            OnClicked = (_, _) =>
            {
                click();
                return true;
            }
        };

    public void Show(string source, string output)
    {
        if (_editor.Text == _syncedSource) _editor.Text = source;
        _syncedSource = source;

        _console.Content.ClearChildren();
        _ = new GUITextBlock(
            new RectTransform(new Vector2(1f, 0f), _console.Content.RectTransform, Anchor.TopCenter), output,
            font: GUIStyle.MonospacedFont, wrap: true
        )
        {
            CanBeFocused = false
        };
        _console.RecalculateChildren();
        _console.UpdateScrollBarSize();
    }

    public void ShowRequiredFpgas(int required, bool missing)
    {
        if (_shownFpgas == (required, missing)) return;

        _shownFpgas = (required, missing);
        _requiredFpgas.Text = TextManager.GetWithVariable(
            "programmablecircuitbox.requiredfpgas", "[required]", required.ToString()
        );
        _requiredFpgas.TextColor = missing ? GUIStyle.Red : GUIStyle.TextColorNormal;
    }

    public void ShowLocked(bool locked)
    {
        _editor.Readonly = locked;
        _editor.TextColor = locked ? LockedTextColor : GUIStyle.TextColorNormal;
        _compileButton.Enabled = !locked;
        _lockedNotice.Visible = locked;
    }

    private static GUIFrame LockedNotice(GUIFrame window)
    {
        var text = TextManager.Get("CircuitBoxLocked")
            .Fallback(TextManager.Get("ConnectionLocked"), useDefaultLanguageIfFound: false);
        var size = GUIStyle.LargeFont.MeasureString(text).ToPoint() + new Point(2 * GUI.IntScale(8));
        var notice = new GUIFrame(
            new RectTransform(size, window.RectTransform, Anchor.TopCenter) { RelativeOffset = new Vector2(0f, 0.1f) },
            style: null, color: Color.Black
        )
        {
            CanBeFocused = false,
            Visible = false
        };
        _ = new GUITextBlock(
            new RectTransform(Vector2.One, notice.RectTransform), text, textColor: Color.Red,
            font: GUIStyle.LargeFont, textAlignment: Alignment.Center
        )
        {
            CanBeFocused = false
        };
        return notice;
    }

    private static RectTransform Section(GUILayoutGroup parent, float height, string header)
    {
        var section = new GUILayoutGroup(new RectTransform(new Vector2(1f, height), parent.RectTransform))
        {
            Stretch = true
        };
        var headerHeight = HeaderHeight / height;
        _ = new GUITextBlock(
            new RectTransform(new Vector2(1f, headerHeight), section.RectTransform), TextManager.Get(header),
            font: GUIStyle.SubHeadingFont
        );
        return new RectTransform(new Vector2(1f, 1f - headerHeight), section.RectTransform);
    }

    private static RectTransform AreaForSlot(RectTransform parent, int slotSize)
    {
        var unit = slotSize / SlotSize;
        var left = (int)(SlotMargin * unit);
        var top = (int)((SlotMargin + StackIndicatorHeight) * unit);
        var area = new RectTransform(new Point(slotSize + 2 * left, slotSize + top + (int)(SlotMargin * unit)), parent)
        {
            AbsoluteOffset = new Point(-left, -top)
        };
        return new GUIFrame(area, style: null).RectTransform;
    }

    private static RectTransform Half(GUILayoutGroup row) => new(new Vector2(0.5f, 1f), row.RectTransform);

    private GUITextBox Editor(GUIListBox scroll)
    {
        var editor = new GUITextBox(
            new RectTransform(Vector2.One, scroll.Content.RectTransform), font: GUIStyle.MonospacedFont,
            textAlignment: Alignment.TopLeft, wrap: true, style: "GUITextBoxNoBorder"
        )
        {
            OnEnterPressed = InsertNewline
        };
        editor.OnTextChanged += FitEditorToText;
        return editor;
    }

    private static bool InsertNewline(GUITextBox editor, string text)
    {
        if (editor.Readonly) return true;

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
