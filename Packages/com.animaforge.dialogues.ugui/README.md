# AnimaForge Dialogues - uGUI

Three views for `com.animaforge.dialogues`, as prefabs in `Runtime/Prefabs`:

| Prefab | Looks like |
|---|---|
| `StaticPanelView` | A JRPG panel with a name box and portraits |
| `BubbleChatView` | A messenger chat |
| `OnScreenTextView` | Text at the bottom of the screen, choices in the middle |

`DialogueSettings` is a button and panel for the player's text speed.

## Install

Add `com.animaforge.dialogues` first, then this package. Import **TMP Essential Resources**
(**Window > TextMeshPro**). The scene needs an EventSystem.

The demo is under **Samples** in the Package Manager. Its scenes were made with URP: without URP, the camera
reports a missing script, which can be removed.

## Customise a view

Start with a **prefab variant**: colours, fonts, sizes and art need no code. A variant keeps receiving updates of
the package.

To change behaviour, subclass the view, override its `virtual` methods and swap the component in your variant:

| Base class | Gives you |
|---|---|
| `DialogueViewBase` | Opening and closing, clicks, choices |
| `TextDialogueView` | The above, plus one scrollable line at a time |
| `StaticPanelView`, `BubbleChatView`, `OnScreenTextView` | A finished view to adjust |

```csharp
public class MyPanelView : StaticPanelView
{
    protected override void ShowPortrait(SpeakerDefinition speaker)
    {
        base.ShowPortrait(speaker);
        // animate the portrait
    }
}
```

The opening and closing animation is a `DialogueTransition` component; write your own to replace the CRT effect.

## License

Free to use and change, not to sell. See [LICENSE.md](LICENSE.md).
