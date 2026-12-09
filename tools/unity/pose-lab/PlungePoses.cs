using UnityEngine;

// Key poses of the plunge, after the user's reference sheet: Windup (sword cocked over the right
// shoulder), Apex (both hands overhead, sword back behind the head, legs tucked), Swing (sword
// overhead, coming forward), Dive (hands at the hips, sword forward-down at about -30 degrees,
// knees bent below), Impact (deep lunge, sword still at -30 degrees with its tip on the ground).
// Each starts from Idle_Sword frame 0. Model space: +x right, +y up, +z forward.
public static class PlungePoses
{
    static float footY, pelvisY;
    static Quaternion restHandR, restHandL;
    public const float SwordPitch = 30f;
    public const float HandSpacing = 0.12f;
    public const float MaxReach = 0.92f;

    public static void Base()
    {
        PoseLab.Sample(PoseLab.Clip("Idle_Sword"), 0f);
        var root = PoseLab.modelRoot;
        footY = root.InverseTransformPoint(PoseLab.bones["foot_l"].position).y;
        pelvisY = root.InverseTransformPoint(PoseLab.bones["pelvis"].position).y;
        restHandR = PoseLab.bones["hand_r"].localRotation;
        restHandL = PoseLab.bones["hand_l"].localRotation;
    }

    static Vector3 Local(string bone) => PoseLab.modelRoot.InverseTransformPoint(PoseLab.bones[bone].position);

    static Vector3 Forward(float pitchDown, float x = 0.06f)
    {
        float r = pitchDown * Mathf.Deg2Rad;
        return new Vector3(x, -Mathf.Sin(r), Mathf.Cos(r));
    }

    static Vector3 Reflect(Vector3 v, Vector3 n) => v - 2f * Vector3.Dot(v, n) * n;

    static Quaternion Frame(Vector3 f, Vector3 t) => Quaternion.LookRotation(f, t);

    // Left hand below the right on the grip, as the right hand's mirror image across the blade
    // plane (the plane of the sword axis and its edge), since the hand rigs are mirrored.
    public static void LeftHandOnGrip()
    {
        var b = PoseLab.bones;
        var hr = b["hand_r"]; var hl = b["hand_l"];
        Vector3 axis = hr.TransformDirection(PoseLab.swordLocal);
        Vector3 edge = hr.TransformDirection(PoseLab.edgeLocal);
        Vector3 n = Vector3.Cross(axis, edge).normalized;
        Vector3 grip = hr.position - axis * HandSpacing;
        Vector3 elbowPole = Reflect(b["lowerarm_r"].position - hr.position, n);
        PoseLab.IK("upperarm_l", "lowerarm_l", "hand_l", grip, elbowPole.normalized);
        Vector3 fr = b["middle_01_r"].position - hr.position, tr = b["thumb_01_r"].position - hr.position;
        Vector3 fl = b["middle_01_l"].position - hl.position, tl = b["thumb_01_l"].position - hl.position;
        Quaternion want = Frame(Reflect(fr, n), Reflect(tr, n));
        hl.rotation = want * Quaternion.Inverse(Frame(fl, tl)) * hl.rotation;
        PoseLab.UntwistWrist("lowerarm_l", "hand_l", restHandL);
        CurlLeftFingers();
    }

    // The idle left hand is open; give it the right hand's grip (the finger rigs are mirrored).
    static void CurlLeftFingers()
    {
        foreach (var t in PoseLab.bones["hand_r"].GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.EndsWith("_r") || t.name == "hand_r") continue;
            if (PoseLab.bones.TryGetValue(t.name.Substring(0, t.name.Length - 2) + "_l", out var l))
                l.localRotation = t.localRotation;
        }
    }

    static void RightHand(Vector3 handLocal, Vector3 swordDir, Vector3 edgeDir, Vector3 elbowPole)
    {
        // Keep the elbow a little bent: never reach further than MaxReach of the full arm.
        Vector3 sh = PoseLab.bones["upperarm_r"].position;
        Vector3 to = PoseLab.P(handLocal.x, handLocal.y, handLocal.z) - sh;
        float arm = (PoseLab.bones["lowerarm_r"].position - sh).magnitude + (PoseLab.bones["hand_r"].position - PoseLab.bones["lowerarm_r"].position).magnitude;
        to = Vector3.ClampMagnitude(to, arm * MaxReach);
        PoseLab.IK("upperarm_r", "lowerarm_r", "hand_r", sh + to, elbowPole);
        PoseLab.AimSword(swordDir, edgeDir);
        PoseLab.UntwistWrist("lowerarm_r", "hand_r", restHandR);
    }

    public static string Twists() =>
        "R " + PoseLab.WristTwist("hand_r", restHandR).ToString("F0") + " L " + PoseLab.WristTwist("hand_l", restHandL).ToString("F0");

    static void TuckLegs(float s)
    {
        Vector3 pv = Local("pelvis");
        PoseLab.IK("thigh_l", "calf_l", "foot_l", PoseLab.P(pv.x - 0.12f, pv.y - Mathf.Lerp(0.8f, 0.5f, s), pv.z + 0.18f * s), PoseLab.D(0, 0.1f, 1));
        PoseLab.IK("thigh_r", "calf_r", "foot_r", PoseLab.P(pv.x + 0.12f, pv.y - Mathf.Lerp(0.8f, 0.62f, s), pv.z - 0.25f * s), PoseLab.D(0, 0.2f, 1));
    }

    public static void Windup()
    {
        Base();
        PoseLab.Rot("spine_01", "y", -10f);
        PoseLab.Rot("spine_02", "y", -12f);
        PoseLab.Rot("spine_02", "x", -4f);
        Vector3 sh = Local("upperarm_r");
        RightHand(sh + new Vector3(-0.08f, 0.2f, 0.12f), PoseLab.D(0.25f, 0.55f, -1f), PoseLab.D(0, 1, 0), PoseLab.D(1f, -0.3f, -0.2f));
        LeftHandOnGrip();
        TuckLegs(0.5f);
    }

    public static void Apex()
    {
        Base();
        PoseLab.Rot("spine_01", "x", -6f);
        PoseLab.Rot("spine_02", "x", -10f);
        PoseLab.Rot("spine_03", "x", -8f);
        PoseLab.Rot("head", "x", 10f);
        Vector3 sh = Local("upperarm_r");
        RightHand(sh + new Vector3(-0.14f, 0.55f, 0.02f), PoseLab.D(0.05f, 0.75f, -1f), PoseLab.D(0, 1, 0), PoseLab.D(1f, 0.2f, -0.2f));
        LeftHandOnGrip();
        TuckLegs(1f);
    }

    public static void Swing()
    {
        Base();
        PoseLab.Rot("spine_02", "x", 4f);
        Vector3 sh = Local("upperarm_r");
        RightHand(sh + new Vector3(-0.14f, 0.38f, 0.3f), PoseLab.D(0.05f, 1f, 0.45f), PoseLab.D(0, 0, 1), PoseLab.D(1f, 0f, -0.3f));
        LeftHandOnGrip();
        TuckLegs(0.8f);
    }

    // Between Swing and Dive: arms out in front, sword level, so the swing stays a vertical arc.
    public static void Strike()
    {
        Base();
        PoseLab.Rot("spine_02", "x", 6f);
        Vector3 sh = Local("upperarm_r");
        RightHand(sh + new Vector3(-0.16f, -0.12f, 0.42f), PoseLab.modelRoot.TransformDirection(Forward(0f).normalized), PoseLab.D(0, -1, 0), PoseLab.D(1f, -0.4f, -0.4f));
        LeftHandOnGrip();
        TuckLegs(0.6f);
    }

    public static void Dive()
    {
        Base();
        PoseLab.Rot("pelvis", "x", 8f);
        PoseLab.Rot("spine_02", "x", 8f);
        PoseLab.Rot("head", "x", -8f);
        Vector3 sh = Local("upperarm_r");
        RightHand(sh + new Vector3(-0.12f, -0.36f, 0.48f), PoseLab.modelRoot.TransformDirection(Forward(SwordPitch).normalized), PoseLab.D(0, -1, 0), PoseLab.D(1f, -0.2f, -0.6f));
        LeftHandOnGrip();
        Vector3 pv = Local("pelvis");
        PoseLab.IK("thigh_l", "calf_l", "foot_l", PoseLab.P(pv.x - 0.12f, pv.y - 0.62f, pv.z - 0.12f), PoseLab.D(0, 0, 1));
        PoseLab.IK("thigh_r", "calf_r", "foot_r", PoseLab.P(pv.x + 0.13f, pv.y - 0.55f, pv.z - 0.3f), PoseLab.D(0, 0, 1));
    }

    // Deep lunge; the forward lean is searched so the sword tip (at -30 degrees, arms reaching
    // down and forward) touches the ground.
    public static void Impact(float crouch = 1f)
    {
        float best = 0f, bestErr = float.MaxValue;
        for (float lean = 0f; lean <= 40f; lean += 2f)
        {
            ImpactAt(crouch, lean);
            float err = Mathf.Abs(PoseLab.modelRoot.InverseTransformPoint(PoseLab.SwordTip()).y - 0.03f);
            if (err < bestErr) { bestErr = err; best = lean; }
        }
        ImpactAt(crouch, best);
        ImpactLean = best;
    }

    public static float ImpactLean;

    static void ImpactAt(float crouch, float lean)
    {
        Base();
        var pelvis = PoseLab.bones["pelvis"];
        pelvis.position += PoseLab.modelRoot.TransformDirection(new Vector3(0f, -0.38f * crouch, 0.04f * crouch));
        PoseLab.Rot("pelvis", "x", 14f * crouch);
        PoseLab.Rot("spine_02", "x", (10f + lean) * crouch);
        PoseLab.Rot("head", "x", -(10f + lean) * crouch);
        Vector3 sh = Local("upperarm_r");
        RightHand(sh + new Vector3(-0.12f, -0.6f, 0.45f), PoseLab.modelRoot.TransformDirection(Forward(SwordPitch).normalized), PoseLab.D(0, -1, 0), PoseLab.D(1f, -0.4f, -0.4f));
        LeftHandOnGrip();
        PoseLab.IK("thigh_r", "calf_r", "foot_r", PoseLab.P(0.17f, footY, 0.42f), PoseLab.D(0, 0, 1));
        PoseLab.IK("thigh_l", "calf_l", "foot_l", PoseLab.P(-0.17f, footY + 0.04f, -0.55f), PoseLab.D(0, -0.5f, 1f));
    }
}
