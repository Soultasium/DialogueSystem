# AnimaForge Dialogues

A dialogue graph editor, a runtime that plays the graphs, and mod files that can replace them. It shows nothing by
itself: add `com.animaforge.dialogues.ugui`, or implement `IDialogueView`.

Needs Unity 6000.3 or newer and the new Input System (**Project Settings > Player > Active Input Handling**).

## Write a dialogue

Open **Tools > Dialogue System > Dialogue Graph**. Graphs are saved under `Assets/DialogueSystem/`.

## Play it

With the uGUI package, put a view prefab in the scene, add a `DialogueBootstrap` and assign the view, a view config
(**Create > Dialogue System > View Config**) and, for keyboard shortcuts, the input config in `Runtime/Input`.

```csharp
bootstrap.Dialogues.Play(graph);

bootstrap.Dialogues.EventRaised += e => { /* e.Id is the id of the Event node */ };
bootstrap.Dialogues.EventReverted += e => { /* rewound, for events marked "Undo on rewind" */ };
bootstrap.Dialogues.Ended += () => { };
```

## Customise it

| To change | Do this |
|---|---|
| Typing, sound, skip, rewind | Edit the view config |
| Keys | Copy the input config and its actions into your project and edit them |
| Speakers, colours, portraits | **Create > Dialogue System > Speaker Database** |
| Start-up, services | Subclass `DialogueBootstrap`, override `CreateSystem` |
| Where settings are saved, how sound plays, where input comes from | Implement `IDialoguePreferences`, `IDialogueAudio` or `IDialogueInput` |
| A new presentation | Implement `IDialogueView` |
| A new node type | See below |

## Add a node type

In an Editor assembly. The node then appears in the search window of the graph.

```csharp
[DialogueNode("Note", "Custom/Note")]
public class NoteNode : NodeBase
{
    private string _note = string.Empty;

    protected override void BuildPorts()
    {
        AddFlowEnter();
        AddFlowExit();
    }

    protected override void BuildBody()
    {
        var field = new TextField("Note") { value = _note };
        field.RegisterValueChangedCallback(change => { _note = change.newValue; NotifyModified(); });
        extensionContainer.Add(field);
    }

    public override NodeData ToData()
    {
        NodeData data = base.ToData();
        data.SetText(_note);
        return data;
    }

    public override void ApplyData(NodeData data)
    {
        base.ApplyData(data);
        _note = data.Text;
    }
}
```

If the game needs the node's data, add a compiler in a runtime assembly and pass it to the
`DialogueGraphCompiler` in your `CreateSystem` override. Like a Text node, a custom node waits for the player.

```csharp
public class NoteCompiler : IDialogueNodeCompiler
{
    public string TypeId => "Note";

    public void Compile(NodeData node, DialogueNodeEntry entry) => entry.Text = node.Text;
}
```

## Mods

See [Runtime/Mods/MODDING.md](Runtime/Mods/MODDING.md).

## License

Free to use and change, not to sell. See [LICENSE.md](LICENSE.md).
