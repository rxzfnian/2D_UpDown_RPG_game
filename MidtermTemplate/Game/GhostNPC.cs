using Microsoft.Xna.Framework;

namespace MidtermTemplate
{
    public class GhostNPC : NPC
    {
        public bool IsAdditionalGhost { get; }
        public Vector2 PopulationAnchor { get; }

        public GhostNPC(Vector2 position, string textureName, string dialogueId,
            bool isAdditionalGhost = false, Vector2? populationAnchor = null)
            : base(position, textureName, dialogueId)
        {
            IsAdditionalGhost = isAdditionalGhost;
            PopulationAnchor = populationAnchor ?? position;
        }
    }
}
