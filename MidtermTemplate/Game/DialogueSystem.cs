using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MidtermTemplate
{
    public class DialogueSystem
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly TextBox textBox;
        private readonly HashSet<string> storyFlags = new(StringComparer.OrdinalIgnoreCase);
        private DialogueScript currentScript;
        private DialogueNode currentNode;
        private string currentDialogueId = "";
        private List<DialogueChoice> availableChoices = new();
        private int selectedChoice;

        public bool IsOpen => currentNode != null;
        public string CurrentMission { get; private set; } = "Inspect your body";

        public DialogueSystem()
        {
            Services.DialogueSystem = this;
            textBox = new TextBox(new Vector2(24, Game1.ScreenSize.Y - 144));
        }

        public void StartDialogue(string dialogueId)
        {
            if (IsOpen || string.IsNullOrWhiteSpace(dialogueId))
                return;

            string fileName = Path.GetFileName(dialogueId) + ".json";
            currentDialogueId = Path.GetFileNameWithoutExtension(dialogueId) ?? "";
            string path = Path.Combine(AppContext.BaseDirectory, "Data", "Dialogues", fileName);
            if (!File.Exists(path))
                path = Path.Combine(Directory.GetCurrentDirectory(), "Data", "Dialogues", fileName);

            if (!File.Exists(path))
            {
                OpenErrorDialogue($"Dialogue file '{fileName}' was not found.");
                return;
            }

            try
            {
                currentScript = JsonSerializer.Deserialize<DialogueScript>(
                    File.ReadAllText(path), JsonOptions);
                if (currentScript == null || string.IsNullOrWhiteSpace(currentScript.StartNode))
                {
                    OpenErrorDialogue($"Dialogue file '{fileName}' has no startNode.");
                    return;
                }

                GoToNode(currentScript.StartNode);
            }
            catch (Exception exception) when (exception is IOException ||
                                               exception is JsonException ||
                                               exception is UnauthorizedAccessException)
            {
                OpenErrorDialogue($"Could not read '{fileName}': {exception.Message}");
            }
        }

        public bool HasFlag(string flag)
        {
            return storyFlags.Contains(flag);
        }

        public void RemoveFlag(string flag)
        {
            storyFlags.Remove(flag);
        }

        public void AddFlag(string flag)
        {
            if (!string.IsNullOrWhiteSpace(flag))
                storyFlags.Add(flag);
        }

        public List<string> GetStoryFlags() => new(storyFlags);

        public void SetStoryFlags(IEnumerable<string> flags)
        {
            storyFlags.Clear();
            foreach (string flag in flags)
            {
                if (!string.IsNullOrWhiteSpace(flag))
                    storyFlags.Add(flag);
            }
        }

        public void SetMission(string mission)
        {
            if (!string.IsNullOrWhiteSpace(mission))
                CurrentMission = mission;
        }

        public void Update(GameTime gameTime)
        {
            if (!IsOpen)
                return;

            if (availableChoices.Count == 0)
            {
                if (Input.IsKeyPressed(InputEvent.Enter) || Input.IsKeyPressed(InputEvent.Space))
                {
                    ApplyNodeFlags(currentNode);
                    if (!string.IsNullOrWhiteSpace(currentNode.Next))
                        GoToNode(currentNode.Next);
                    else
                        Close();
                }
                return;
            }

            if (Input.IsKeyPressed(InputEvent.Up))
            {
                selectedChoice = (selectedChoice + availableChoices.Count - 1) % availableChoices.Count;
                RefreshText();
            }
            else if (Input.IsKeyPressed(InputEvent.Down))
            {
                selectedChoice = (selectedChoice + 1) % availableChoices.Count;
                RefreshText();
            }

            if (Input.IsMouseButtonPressed(MouseButton.Left))
            {
                int clickedIndex = textBox.GetChoiceIndexAt(Input.MousePosition);
                if (clickedIndex >= 0 && clickedIndex < availableChoices.Count)
                {
                    selectedChoice = clickedIndex;
                    ChooseCurrentOption();
                    return;
                }
            }

            if (Input.IsKeyPressed(InputEvent.Enter) || Input.IsKeyPressed(InputEvent.Space))
                ChooseCurrentOption();
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            if (IsOpen)
                textBox.Draw(spriteBatch);
        }

        private void GoToNode(string nodeId)
        {
            if (currentScript.Nodes == null || currentScript.Nodes.Count == 0)
            {
                OpenErrorDialogue($"Dialogue node '{nodeId}' does not exist.");
                return;
            }

            // Follow matching automatic branches before displaying a node.
            for (int branchCount = 0; branchCount <= currentScript.Nodes.Count; branchCount++)
            {
                if (!currentScript.Nodes.TryGetValue(nodeId, out currentNode))
                {
                    OpenErrorDialogue($"Dialogue node '{nodeId}' does not exist.");
                    return;
                }

                DialogueBranch branch = currentNode.Branches.FirstOrDefault(IsBranchAvailable);
                if (branch == null)
                    break;

                nodeId = branch.Next;
                if (string.IsNullOrWhiteSpace(nodeId))
                {
                    OpenErrorDialogue("A dialogue branch is missing its next node.");
                    return;
                }

                if (branchCount == currentScript.Nodes.Count)
                {
                    OpenErrorDialogue("Dialogue branches contain a loop.");
                    return;
                }
            }

            availableChoices = currentNode.Choices
                .Where(IsChoiceAvailable)
                .ToList();
            selectedChoice = 0;
            RefreshText();
        }

        private bool IsChoiceAvailable(DialogueChoice choice)
        {
            return choice.RequiresFlags.All(storyFlags.Contains) &&
                   !choice.ForbiddenFlags.Any(storyFlags.Contains);
        }

        private bool IsBranchAvailable(DialogueBranch branch)
        {
            return branch.RequiresFlags.All(storyFlags.Contains) &&
                   !branch.ForbiddenFlags.Any(storyFlags.Contains);
        }

        private void ApplyNodeFlags(DialogueNode node)
        {
            if (node?.SetFlags == null)
                return;

            foreach (string flag in node.SetFlags)
            {
                AddFlag(flag);
            }
        }

        private void ChooseCurrentOption()
        {
            DialogueChoice choice = availableChoices[selectedChoice];
            ApplyNodeFlags(currentNode);
            foreach (string flag in choice.SetFlags)
                storyFlags.Add(flag);
            SetMission(choice.SetMission);

            if (string.IsNullOrWhiteSpace(choice.Next))
            {
                Close();
                return;
            }

            GoToNode(choice.Next);
        }

        private void RefreshText()
        {
            string speaker = GetDisplaySpeaker(currentNode.Speaker);
            string portrait = ResolvePortraitTexture();
            List<string> optionLabels = availableChoices.Select(c => c.Text).ToList();
            string footer = availableChoices.Count > 0
                ? "[W/S] Select   [Enter/Space/Click] Choose"
                : "[Enter/Space] Continue";

            textBox.SetDialogue(
                speaker,
                currentNode.Text,
                optionLabels,
                selectedChoice,
                footer,
                portrait);
        }

        private string ResolvePortraitTexture()
        {
            string portrait = MapNpcIdToPortrait(currentNode?.Speaker);
            if (!string.IsNullOrEmpty(portrait))
                return portrait;

            return MapNpcIdToPortrait(currentDialogueId);
        }

        private static string MapNpcIdToPortrait(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return null;

            return id.Trim().ToUpperInvariant() switch
            {
                "N1" => "Young_boy_NB",
                "N3" => "YoungWoman_NB",
                "N4" => "Host_NB",
                "N5" or "N5HOME" => "OldMan_2_NB",
                _ => null
            };
        }

        private static string GetDisplaySpeaker(string rawSpeaker)
        {
            if (string.IsNullOrWhiteSpace(rawSpeaker))
                return "";

            return rawSpeaker.Trim().ToUpperInvariant() switch
            {
                "N1" => "YOUNG BOY",
                "N2" => "VILLAGER",
                "N3" => "YOUNG WOMAN",
                "N4" => "HOST",
                "N5" => "PRIEST",
                "PLAYER" => "YOU",
                "SYSTEM" => "SYSTEM",
                _ => rawSpeaker.Trim()
            };
        }

        private void OpenErrorDialogue(string message)
        {
            currentDialogueId = "";
            currentScript = new DialogueScript
            {
                StartNode = "error",
                Nodes = new Dictionary<string, DialogueNode>
                {
                    ["error"] = new DialogueNode { Speaker = "System", Text = message }
                }
            };
            currentNode = currentScript.Nodes["error"];
            availableChoices = new List<DialogueChoice>();
            textBox.SetDialogue("SYSTEM", message, Array.Empty<string>(), 0, "[Enter/Space] Close", null);
        }

        private void Close()
        {
            currentScript = null;
            currentNode = null;
            currentDialogueId = "";
            availableChoices.Clear();
            textBox.SetText("");
        }
    }

    public class DialogueScript
    {
        public string StartNode { get; set; } = "";
        public Dictionary<string, DialogueNode> Nodes { get; set; } = new();
    }

    public class DialogueNode
    {
        public string Speaker { get; set; } = "";
        public string Text { get; set; } = "";
        public string Next { get; set; } = "";
        public List<string> SetFlags { get; set; } = new();
        public List<DialogueBranch> Branches { get; set; } = new();
        public List<DialogueChoice> Choices { get; set; } = new();
    }

    public class DialogueBranch
    {
        public string Next { get; set; } = "";
        public List<string> RequiresFlags { get; set; } = new();
        public List<string> ForbiddenFlags { get; set; } = new();
    }

    public class DialogueChoice
    {
        public string Text { get; set; } = "";
        public string Next { get; set; } = "";
        public List<string> SetFlags { get; set; } = new();
        public List<string> RequiresFlags { get; set; } = new();
        public List<string> ForbiddenFlags { get; set; } = new();
        public string SetMission { get; set; } = "";
    }
}
