# Dialogue mods

A mod is a `*.dialogue.json` file. It adds a new dialogue, or **replaces a whole dialogue** of the game that has
the same `name` (case is ignored).

## Where files go

`<Application.persistentDataPath>/Mods/Dialogues/`, sub-folders included. In the Unity editor,
**Tools > Dialogue System > Open Mods Folder** opens it.

Files load in the order of their paths. When two have the same `name`, the later one wins and the log says so.

To start from the game's own dialogues, use **Tools > Dialogue System > Export Mod Files**. It exports the
selected graphs, or all of them, plus `speakers.json` with the game's speakers.

## Format

```json
{
  "formatVersion": 1,
  "name": "MyQuest",
  "speakers": [
    { "id": "Mira", "name": "Mira", "color": "#4FC3F7", "side": "Left" }
  ],
  "nodes": [
    { "id": "Hello", "type": "Text", "speaker": "Mira", "text": "Need a hand?" },
    { "id": "Ask", "type": "Choice", "choices": [ { "id": "yes", "text": "Yes." }, { "id": "no", "text": "No." } ] },
    { "id": "Thanks", "type": "Text", "speaker": "Mira", "text": "Thank you!" },
    { "id": "Give_Reward", "type": "Event" }
  ],
  "connections": [
    { "from": "Hello", "to": "Ask" },
    { "from": "Ask", "port": "choice:yes", "to": "Thanks" },
    { "from": "Thanks", "port": "onEnd", "to": "Give_Reward" }
  ]
}
```

The dialogue starts at the node that no connection leads to. If there are several, the one with the lowest `x`,
then `y`, then the first in the file.

### Nodes

| Key | Meaning |
|---|---|
| `id` | Unique in the file. For an Event node it is the event the game hears. |
| `type` | `Text`, `Choice`, `Event`, `Condition`, `Bridge`, or a custom type of the game. |
| `speaker`, `text` | Text nodes. No speaker means narration. |
| `choices` | Choice nodes, 1 to 50 of them: `id` (default: its number, "1", "2"...) and `text`. |
| `undoOnRewind` | Event nodes. True: rewinding takes the event back. |
| `group`, `x`, `y` | Optional, as in the graph editor. |

### Connections

`from` and `to` are node ids. `port` says where the connection leaves `from`:

| `port` | Leads to |
|---|---|
| `exit` (default) | the next node |
| `choice:<choice id>` | the node after that choice |
| `fallback` | the fallback node of a choice |
| `onStart`, `onEnd` | an Event node, raised when `from` is entered or left |
| `condition:<choice id>` | a Condition node of that choice |

### Speakers

A speaker entry changes a speaker **only in this dialogue**, or adds a new one. Keys that are left out keep the
game's value: `id` (the text in a node's `speaker`), `name`, `color`, `side` (`Left` or `Right`), `isPlayer`.

## Events

A mod can only raise events by id; the game decides what they do. A mod that replaces a dialogue should keep its
events, or a quest may never continue. The log lists the ones that are missing.

## Limits

1 MB per file, 2000 nodes, 10000 connections, 10000 characters per text. A file that breaks a rule is skipped
and the log says why.
