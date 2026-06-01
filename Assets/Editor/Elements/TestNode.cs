using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

public class TestNode : Node
{
    public void Initialize(Vector2 position)
    {
        SetPosition(new Rect(position, new Vector2(300, 400)));
        style.width = 300;
        style.height = 400;
    }

    public void Draw()
    {
        var textField = new TextField { multiline = true };
        textField.style.flexGrow = 1;
        extensionContainer.Add(textField);

        RefreshExpandedState();

        RegisterCallback<GeometryChangedEvent>(OnFirstLayout);
    }

    private void OnFirstLayout(GeometryChangedEvent evt)
    {
        UnregisterCallback<GeometryChangedEvent>(OnFirstLayout);

        var nodeBorder = this.Q("node-border");
        var current = nodeBorder;
        while (current != null && current != this)
        {
            current.style.flexGrow = 1;
            current.style.flexDirection = FlexDirection.Column;
            current = current.parent;
        }

        nodeBorder.style.flexGrow = 1;
        nodeBorder.style.flexDirection = FlexDirection.Column;
        this.Q("title").style.flexShrink = 0;
        this.Q("contents").style.flexGrow = 1;
        this.Q("contents").style.flexDirection = FlexDirection.Column;
        extensionContainer.parent.style.flexGrow = 1;
        extensionContainer.parent.style.flexDirection = FlexDirection.Column;
        extensionContainer.style.flexGrow = 1;
        extensionContainer.style.flexDirection = FlexDirection.Column;

        var textField = extensionContainer.Q<TextField>();
        textField.style.flexGrow = 1;
        textField.style.flexDirection = FlexDirection.Column;
        var input = textField.Q(className: "unity-base-text-field__input");
        input.style.flexGrow = 1;
        input.style.whiteSpace = WhiteSpace.Normal;
    }
}