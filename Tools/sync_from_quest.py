#!/usr/bin/env python3
"""
PicoFPV <- QuestFPV: copies the game code from the Quest project (read-only there) into
Assets/FPVSim of this project and adapts it for Unity 2022.3 + PICO 4.
QuestFPV itself is never changed. Pico-only code lives in Assets/PicoPort (not touched here).

  python3 Tools/sync_from_quest.py [path to QuestFPV]

- Left out: the Quest editor tools, the live depth scan (the PICO 4 has no depth sensor: DepthFeed /
  DepthCollision are stubs in PicoPort, MRRoom is PicoPort's own with PICO passthrough), Meta's hand meshes,
  the Quest URP settings and scene. The voxel room itself (VoxelField) comes over: loaded rooms (saved
  tracks, a Quest host's room in multiplayer) work, only scanning does not.
- Unity 6 -> 2022 API names (linearVelocity -> velocity ...).
- PICO hooks: passthrough goes through PICO's video seethrough (PicoPassthrough).
Every patch must apply exactly once, otherwise the script stops and names it (the Quest code changed).
"""
import os, re, shutil, sys

HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
QUEST = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(HERE), "QuestFPV")
SRC = os.path.join(QUEST, "Assets", "FPVSim")
DST = os.path.join(HERE, "Assets", "FPVSim")

EXCLUDE_DIRS = ["Editor", "Resources/QuestHands", "Settings", "Scenes"]
EXCLUDE_FILES = ["Resources/FPV/DepthGrid.compute", "Runtime/MR/MRRoom.cs", "Runtime/MR/DepthFeed.cs", "Runtime/MR/DepthCollision.cs"]

# whole-word API renames (Unity 6 -> 2022.3)
RENAMES = [
    (r"\.linearVelocity\b", ".velocity"),
    (r"\.linearDamping\b", ".drag"),
    (r"\.angularDamping\b", ".angularDrag"),
    (r"\bPhysicsMaterialCombine\b", "PhysicMaterialCombine"),
    (r"\bPhysicsMaterial\b", "PhysicMaterial"),
    (r"\.textWrappingMode = TextWrappingModes\.NoWrap", ".enableWordWrapping = false"),
    (r"\.textWrappingMode = TextWrappingModes\.Normal", ".enableWordWrapping = true"),
]

# (file, old, new): exact text, must occur exactly once
PATCHES = [
    ("Runtime/MR/VoxelField.cs", "public EntityId id;", "public int id;"),
    ("Runtime/MR/VoxelField.cs", "m.GetEntityId()", "m.GetInstanceID()"),
    ("Runtime/XRRig.cs", "            PassthroughWanted = on;\n", "            PassthroughWanted = on;\n            PicoPassthrough.Set(on);   // PICO: video seethrough\n"),
    # PICO runs on the PXR loader, not OpenXR. The OpenXR DLL does not exist on the headset, so the
    # Quest call aborts Start() with DllNotFoundException (everything after XRRig.Create stays null).
    ("Runtime/XRRig.cs",
     "            // Floor = OpenXR STAGE by default, which Horizon OS re-derives after the system menu (the floor\n"
     "            // suddenly sits higher). With recentering allowed Unity uses LOCAL_FLOOR: floor height stays,\n"
     "            // a system recenter moves the origin under the head.\n"
     "            UnityEngine.XR.OpenXR.OpenXRSettings.SetAllowRecentering(true);\n",
     "            // PICO: the PXR loader supplies the floor itself (no OpenXR recentering call - the OpenXR\n"
     "            // runtime library does not exist on the headset).\n"),
    # The PICO runtime does not report <XRController>/isTracked reliably (it reads false or flickers while the
    # controllers are in the hands): everything that waits for "tracked" - the menu button, the menu lasers, the
    # controller models - then works only now and then. On the PICO a controller counts as tracked by its pose.
    ("Runtime/XRRig.cs",
     "            Left.Tracked = Left.LocalPos != Vector3.zero && (Left.tracked == null || Left.tracked.controls.Count == 0 || Left.tracked.IsPressed());\n"
     "            Right.Tracked = Right.LocalPos != Vector3.zero && (Right.tracked == null || Right.tracked.controls.Count == 0 || Right.tracked.IsPressed());\n",
     "            // PICO port: isTracked is unreliable here - the pose decides\n"
     "            Left.Tracked = Left.LocalPos != Vector3.zero;\n"
     "            Right.Tracked = Right.LocalPos != Vector3.zero;\n"),
    # Quit: the left menu button is sometimes swallowed by the PICO system UI, so the right B
    # button (a short tap already means "view") also quits when held for two seconds.
    ("Runtime/Input/PilotInputs.cs",
     "            QuitProgress = Mathf.Clamp01(menuHold / QuitHold);\n",
     "            // PICO port: B (tap = view) also quits on a 2 s hold.\n"
     "            QuitProgress = Mathf.Clamp01(Mathf.Max(menuHold, bHold) / QuitHold);\n"),
    ("Runtime/Input/PilotInputs.cs",
     "        public string Name => \"Quest-Controller (Neigung)\";\n",
     "        public string Name => \"PICO-Controller (Neigung)\";\n"),
    ("Runtime/Input/PilotInputs.cs",
     "        public string Name => \"Quest-Controller (Sticks)\";\n",
     "        public string Name => \"PICO-Controller (Sticks)\";\n"),
    ("Runtime/UI/VRMenu.cs",
     "            Buttons(Src(\"Quest-Controller\", InputSource.QuestSticks), Src(\"Quest-Neigung\", InputSource.MotionControllers), Src(\"Hand-Tracking\", InputSource.Hands));\n",
     "            Buttons(Src(\"PICO-Controller\", InputSource.QuestSticks), Src(\"PICO-Neigung\", InputSource.MotionControllers), Src(\"Hand-Tracking\", InputSource.Hands));\n"),
    # The Quest controller prefabs were never shipped with QuestFPV. Load the PICO 4 models that
    # live in the PICO SDK's Resources folder instead (they bring their own animator + battery).
    ("Runtime/Views/HandsAndControllers.cs",
     "                var prefab = Resources.Load<GameObject>(left ? \"QuestControllers/LeftControllerModel\" : \"QuestControllers/RightControllerModel\");\n"
     "                if (prefab != null)\n"
     "                {\n"
     "                    var inst = Instantiate(prefab, model, false);\n"
     "                    foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Destroy(c);\n"
     "                    foreach (var r in inst.GetComponentsInChildren<Renderer>(true))\n"
     "                    {\n"
     "                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;\n"
     "                        DrawAboveMenu(r);\n"
     "                    }\n"
     "                    BuildCallouts(i, root, inst.transform, left);\n"
     "                }\n",
     "                // PICO port: the QuestSaber controller prefabs were never part of QuestFPV's\n"
     "                // Resources. The PICO SDK ships complete PICO 4 models (animator + battery);\n"
     "                // they are aligned to the controller tracking pose, so no QuestSaber offset.\n"
     "                var prefab = Resources.Load<GameObject>(left ? \"QuestControllers/LeftControllerModel\" : \"QuestControllers/RightControllerModel\");\n"
     "                if (prefab == null)\n"
     "                {\n"
     "                    prefab = Resources.Load<GameObject>(left ? \"Controller/PICO 4 L\" : \"Controller/PICO 4 R\");\n"
     "                    if (prefab != null)\n"
     "                    {\n"
     "                        model.localPosition = Vector3.zero;\n"
     "                        model.localRotation = Quaternion.identity;\n"
     "                        model.localScale = Vector3.one;\n"
     "                    }\n"
     "                }\n"
     "                if (prefab != null)\n"
     "                {\n"
     "                    var inst = Instantiate(prefab, model, false);\n"
     "                    foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Destroy(c);\n"
     "                    foreach (var r in inst.GetComponentsInChildren<Renderer>(true))\n"
     "                    {\n"
     "                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;\n"
     "                        DrawAboveMenu(r);\n"
     "                    }\n"
     "                    BuildCallouts(i, root, inst.transform, left);\n"
     "                }\n"),
    # The PICO 4 FBX names its animated button bones SkinL*/SkinR*.
    ("Runtime/Views/HandsAndControllers.cs",
     "            var nodes = left\n"
     "                ? new[] { (\"b_button_y\", \"Y\"), (\"b_button_x\", \"X\"), (p + \"b_button_oculus\", \"MENU\"), (p + \"b_thumbstick\", \"STICK\"), (p + \"b_trigger_front\", \"TRIGGER\"), (p + \"b_trigger_grip\", \"GRIP\") }\n"
     "                : new[] { (\"b_button_b\", \"B\"), (\"b_button_a\", \"A\"), (p + \"b_thumbstick\", \"STICK\"), (p + \"b_trigger_front\", \"TRIGGER\"), (p + \"b_trigger_grip\", \"GRIP\") };\n",
     "            var nodes = left\n"
     "                ? new[] { (\"b_button_y\", \"Y\"), (\"b_button_x\", \"X\"), (p + \"b_button_oculus\", \"MENU\"), (p + \"b_thumbstick\", \"STICK\"), (p + \"b_trigger_front\", \"TRIGGER\"), (p + \"b_trigger_grip\", \"GRIP\") }\n"
     "                : new[] { (\"b_button_b\", \"B\"), (\"b_button_a\", \"A\"), (p + \"b_thumbstick\", \"STICK\"), (p + \"b_trigger_front\", \"TRIGGER\"), (p + \"b_trigger_grip\", \"GRIP\") };\n"
     "            // PICO port: the SDK model uses SkinL*/SkinR* button bones.\n"
     "            if (FindDeep(model, left ? \"SkinLJoystick\" : \"SkinRJoystick\") != null)\n"
     "                nodes = left\n"
     "                    ? new[] { (\"SkinLY\", \"Y\"), (\"SkinLX\", \"X\"), (\"SkinLMenu\", \"MENU\"), (\"SkinLJoystick\", \"STICK\"), (\"SkinLTrigger\", \"TRIGGER\"), (\"SkinLGrip\", \"GRIP\") }\n"
     "                    : new[] { (\"SkinRY\", \"B\"), (\"SkinRX\", \"A\"), (\"SkinRJoystick\", \"STICK\"), (\"SkinRTrigger\", \"TRIGGER\"), (\"SkinRGrip\", \"GRIP\") };\n"),
    ("Runtime/FpvGame.cs",
     "                    QuestLog.Mark(\"Beenden per Menütaste halten\");\n",
     "                    QuestLog.Mark(\"Beenden per Taste halten\");\n"),
    # The PICO runtime mirrors the controllers into pvr-virtual-input-* gamepads. Those must not
    # win over the XR controller input (that would leave the game on the mirrored virtual pad).
    ("Runtime/Input/PilotInputs.cs",
     "        public static bool SureBluetoothPad(Gamepad g)\n"
     "        {\n"
     "            string n = g.description.product ?? \"\";\n"
     "            return n.Length > 0 && n.IndexOf(\"Device\", System.StringComparison.OrdinalIgnoreCase) < 0;\n"
     "        }\n",
     "        public static bool SureBluetoothPad(Gamepad g)\n"
     "        {\n"
     "            string n = g.description.product ?? \"\";\n"
     "            if (n.Length == 0 || n.IndexOf(\"Device\", System.StringComparison.OrdinalIgnoreCase) >= 0) return false;\n"
     "            // PICO port: pvr-virtual-input-* is the runtime's mirror of the XR controllers.\n"
     "            return !n.StartsWith(\"pvr-virtual-input\", System.StringComparison.OrdinalIgnoreCase);\n"
     "        }\n"),
    # A virtual pad mirror must not drive menu navigation while the XR sticks are the active input.
    ("Runtime/UI/VRMenu.cs",
     "            var gp = Gamepad.current;\n"
     "            if (gp != null)\n"
     "            {\n"
     "                dir += gp.rightStick.ReadValue() + gp.dpad.ReadValue();\n"
     "                side += gp.leftStick.ReadValue().x;\n"
     "            }\n",
     "            var gp = game.input.Active == game.input.Pad ? Gamepad.current : null;   // PICO port: skip the mirrored pad\n"
     "            if (gp != null)\n"
     "            {\n"
     "                dir += gp.rightStick.ReadValue() + gp.dpad.ReadValue();\n"
     "                side += gp.leftStick.ReadValue().x;\n"
     "            }\n"),
]

def skip(rel):
    r = rel.replace(os.sep, "/")
    for d in EXCLUDE_DIRS:
        if r == d or r == d + ".meta" or r.startswith(d + "/"): return True
    for f in EXCLUDE_FILES:
        if r == f or r == f + ".meta": return True
    return False

def main():
    if not os.path.isdir(SRC): sys.exit("QuestFPV nicht gefunden: " + SRC)
    wanted = set()
    for root, dirs, files in os.walk(SRC):
        for name in files:
            full = os.path.join(root, name)
            rel = os.path.relpath(full, SRC)
            if skip(rel): continue
            wanted.add(rel)
            out = os.path.join(DST, rel)
            os.makedirs(os.path.dirname(out), exist_ok=True)
            if name.endswith(".cs"):
                text = open(full, encoding="utf-8-sig").read()
                for a, b in RENAMES: text = re.sub(a, b, text)
                new = text
            else:
                shutil.copyfile(full, out); continue
            old = open(out, encoding="utf-8").read() if os.path.exists(out) else None
            if old != new: open(out, "w", encoding="utf-8").write(new)
    # files that no longer exist in QuestFPV go away here too
    for root, dirs, files in os.walk(DST):
        for name in files:
            rel = os.path.relpath(os.path.join(root, name), DST)
            if rel in wanted or skip(rel): continue   # excluded parts are PicoFPV's own (scene, settings)
            if name.endswith(".meta") and os.path.exists(os.path.join(root, name[:-5])): continue   # Unity's own meta
            try: os.remove(os.path.join(root, name))
            except OSError as e: print("WARN: nicht gelöscht:", rel, e)
    for path, a, b in PATCHES:
        f = os.path.join(DST, path)
        text = open(f, encoding="utf-8").read()
        n = text.count(a)
        if n != 1: sys.exit("PATCH passt nicht (%dx): %s :: %s" % (n, path, a[:60]))
        open(f, "w", encoding="utf-8").write(text.replace(a, b))
    # the Quest's version: PicoFPV is named after the QuestFPV state it was synced from
    ps = open(os.path.join(QUEST, "ProjectSettings", "ProjectSettings.asset"), encoding="utf-8").read()
    ver = re.search(r"^\s*bundleVersion: (\S+)", ps, re.M).group(1)
    code = re.search(r"^\s*AndroidBundleVersionCode: (\d+)", ps, re.M).group(1)
    open(os.path.join(HERE, "Tools", "quest_version.txt"), "w").write(ver + " " + code + "\n")
    print("ok: %d Dateien aus %s, Stand %s" % (len(wanted), SRC, ver))

main()
