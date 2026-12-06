using UnityEngine;

namespace FPVSim
{
    /// <summary>
    /// PICO version of QuestFPV's MRRoom (same surface): passthrough (PICO video seethrough), a flat floor
    /// (solid slab) and the voxel room - without the live scan, the PICO 4 has no depth sensor. Voxels come from
    /// a loaded track or from a Quest host in multiplayer. In FPV the room is drawn as a blueprint.
    /// </summary>
    public class MRRoom : MonoBehaviour
    {
        public XRRig rig;
        public bool Active { get; private set; }
        /// <summary>Message for the pilot (FpvGame shows it in the OSD).</summary>
        public System.Action<string> Notify;
        public bool CollisionOn = true;
        public VoxelField Voxels { get; private set; }
        /// <summary>The depth image (null until permitted, or if the device / setup does not provide it).</summary>
        public DepthFeed Feed { get; private set; }

        bool virtualLook;
        /// <summary>FPV in the room: no passthrough, the blueprint room instead.</summary>
        public bool VirtualLook
        {
            get => virtualLook;
            set { if (virtualLook == value) return; virtualLook = value; ApplyLook(); }
        }

        bool depthStarted;
        GameObject floor;
        BoxCollider slab;
        Renderer floorOccluder, floorBlueprint;

        public void Init(XRRig r)
        {
            rig = r;

            // floor: 50 cm slab collider (a fast quad can not slip through), passthrough occluder for the
            // headset, blueprint grid for the drone camera
            // in RoomSpace: the real room stays put in FPV, where the rig itself follows the drone
            rig.SyncRoomSpace();
            floor = new GameObject("Floor");
            floor.transform.SetParent(rig.RoomSpace, false);
            slab = floor.AddComponent<BoxCollider>();
            slab.size = new Vector3(4000f, 4f, 4000f);   // no edge: you can never fly below the floor
            slab.center = new Vector3(0f, -2f, 0f);
            floorOccluder = Prims.Make(PrimitiveType.Plane, floor.transform, new Vector3(0, -0.002f, 0), new Vector3(2, 1, 2), MaterialLib.MRSurface, false, "Occluder").GetComponent<Renderer>();
            floorOccluder.receiveShadows = true;
            floorOccluder.gameObject.layer = Layers.UI;
            floorBlueprint = Prims.Make(PrimitiveType.Plane, floor.transform, new Vector3(0, -0.002f, 0), new Vector3(400, 1, 400), MaterialLib.Blueprint, false, "Blueprint").GetComponent<Renderer>();
            floorBlueprint.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            floorBlueprint.gameObject.layer = Layers.FpvOnly;
            // light blue floor with white lines, reaching the horizon: the void below is covered when no room is scanned
            var bpm = new Material(MaterialLib.Blueprint) { name = "FloorBlueprint" };
            bpm.SetColor("_BaseColor", new Color(0.2f, 0.38f, 0.62f, 1f));
            bpm.SetColor("_LineColor", new Color(0.62f, 0.8f, 1f, 1f));
            floorBlueprint.sharedMaterial = bpm;
            floor.SetActive(false);
        }

        /// <summary>
        /// The floor slab exists only while there are no voxels: as soon as the room has voxels they are the floor
        /// (a gap in them leads into the void). No voxels (scan off, or everything reset) - the slab is back.
        /// Its blueprint look only shows while no room is scanned.
        /// </summary>
        void Update()
        {
            if (slab == null) return;
            bool hasVoxels = CollisionOn && Voxels != null && Voxels.Occupied > 0;
            if (slab.enabled == hasVoxels) slab.enabled = !hasVoxels;
            bool scanning = false;
            bool voxRoom = CollisionOn && Voxels != null && Voxels.Occupied > 0;   // a loaded voxel map, even without scan permission
            if (floorBlueprint != null) floorBlueprint.enabled = !(scanning || voxRoom);
        }

        void ApplyLook()
        {
            if (floorOccluder) floorOccluder.enabled = !virtualLook;
        }

        public void SetActive(bool on)
        {
            Active = on;
            floor.SetActive(on);
            if (Voxels != null) Voxels.gameObject.SetActive(on && CollisionOn);   // not in the virtual worlds
            if (on && CollisionOn) StartDepthCollision();
            ApplyLook();
        }

        /// <summary>The voxel room (no sensor on the PICO 4: it holds what was loaded).</summary>
        public void StartDepthCollision()
        {
            if (depthStarted) return;
            depthStarted = true;
            Voxels = VoxelField.Create(rig.RoomSpace);
            Voxels.Import(TrackStore.LoadVoxels("room", ""));   // the working room, as it was last time
            Voxels.gameObject.SetActive(Active);
        }

        /// <summary>Multiplayer / track loading may need the voxels before the room was ever shown.</summary>
        void Start() { if (Voxels == null) { StartDepthCollision(); Voxels.gameObject.SetActive(Active && CollisionOn); } }

        /// <summary>A host's room as a virtual world: voxels and blueprint floor in every view (else only the quad's camera).</summary>
        public void ShowEverywhere(bool on)
        {
            int layer = on ? Layers.World : Layers.FpvOnly;
            floorBlueprint.gameObject.layer = layer;
            if (Voxels != null) Voxels.RenderLayer = layer;
        }

        public void SetCollision(bool on)
        {
            CollisionOn = on;
            if (on && Active) StartDepthCollision();
            if (Voxels != null) Voxels.gameObject.SetActive(on && Active);
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && Active) rig.SetPassthrough(!virtualLook);
        }
    }
}
