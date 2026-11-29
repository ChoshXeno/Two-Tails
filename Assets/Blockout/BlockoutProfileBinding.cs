#if UNITY_EDITOR
using UnityEngine;

namespace TwoTails.Blockout
{
    public sealed class BlockoutProfileBinding : MonoBehaviour
    {
        public LevelBlockoutProfile profile;
        public string sceneId;
        public int[] highWater = new int[System.Enum.GetValues(typeof(MarkerType)).Length];
    }
}
#endif
