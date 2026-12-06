using UnityEngine;

namespace FPVSim
{
    // PICO 4: no depth sensor, so no live room scan. These stand in for QuestFPV's DepthFeed / DepthCollision
    // with the same surface, so the shared game code compiles unchanged. The voxel room itself (VoxelField)
    // is the real one: rooms loaded from a track or from a Quest host in multiplayer work.

    public class DepthFeed : MonoBehaviour
    {
        public void SetRunning(bool on) { }
    }

    public class DepthCollision : MonoBehaviour
    {
        public FpvGame game;
        public MRRoom room;
    }
}
