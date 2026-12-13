using UnityEngine;

namespace Vulps22.Test.GardenCreator.Islands
{
    /// <summary>An island's category, as Grow a Garden's island table stores it. Values are appended, never reused.</summary>
    public enum IslandCategory
    {
        Outcrop = 0,
        Island = 1,
        Landmark = 2,
    }

    /// <summary>The box each category must fit, width × height × depth in metres.</summary>
    public static class IslandBoxes
    {
        public static Vector3 Size(IslandCategory category) => category switch
        {
            IslandCategory.Outcrop => new Vector3(35f, 60f, 35f),
            IslandCategory.Island => new Vector3(90f, 100f, 90f),
            _ => new Vector3(250f, 180f, 250f),
        };
    }
}
