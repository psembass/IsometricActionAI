using UnityEngine;

// Key poses of the plunge, after the user's reference sheet: Windup (sword cocked over the right
// shoulder), Apex (both hands overhead, sword back behind the head, legs tucked), Swing (sword
// overhead, coming forward), Dive (hands at the hips, sword forward-down at about -30 degrees,
// knees bent below), Impact (deep lunge, sword still at -30 degrees with its tip on the ground).
// Each starts from Idle_Sword frame 0. Model space: +x right, +y up, +z forward.
public static class PlungePoses
{
    static float footY, pelvisY;
    public const float SwordPitch = 30f;

    public static void Base()
    {
        PoseLab.Sample(PoseLab.Clip("Idle_Sword"), 0f);
        var root = PoseLab.modelRoot;
        footY = root.InverseTransformPoint(PoseLab.bones["foot_l"].position).y;
        pelvisY = root.InverseTransformPoint(PoseLab.bones["pelvis"].position).y;
    }

    static Vector3 Local(string bone) => PoseLab.modelRoot.InverseTransformPoint(PoseLab.bones[bone].position);

    static Vector3 Forward(float pitchDown, float x = 0.06f)
    {
        float r = pitchDown * Mathf.Deg2Rad;
        return new Vector3(x, -Mathf.Sin(r), Mathf.Cos(r));
    }

    static void LeftHandOnGrip()
    {
        var h = PoseLab.bones["hand_r"];
        Vector3 sword = h.TransformDirection(PoseLab.swordLocal);
        Vector3 grip = h.position - sword * 0.11f;
        PoseLab.IK("upperarm_l", "lowerarm_l", "hand_l", grip, PoseLab.D(-1f, -0.2f, -0.2f));
        PoseLab.bones["hand_l"].rotation = Quaternion.LookRotation(sword, PoseLab.D(-1, 0, 0));
    }

    static void RightHand(Vector3 handLocal, Vector3 swordDir, Vector3 elbowPole)
    {
        PoseLab.IK("upperarm_r", "lowerarm_r", "hand_r", PoseLab.P(handLocal.x, handLocal.y, handLocal.z), elbowPole);
        PoseLab.AimSword(swordDir);
    }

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
        RightHand(sh + new Vector3(-0.08f, 0.2f, 0.12f), PoseLab.D(0.25f, 0.55f, -1f), PoseLab.D(1f, -0.3f, -0.2f));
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
        RightHand(sh + new Vector3(-0.14f, 0.55f, 0.02f), PoseLab.D(0.05f, 0.75f, -1f), PoseLab.D(1f, 0.2f, -0.2f));
        LeftHandOnGrip();
        TuckLegs(1f);
    }

    public static void Swing()
    {
        Base();
        PoseLab.Rot("spine_02", "x", 4f);
        Vector3 sh = Local("upperarm_r");
        RightHand(sh + new Vector3(-0.14f, 0.38f, 0.3f), PoseLab.D(0.05f, 1f, 0.45f), PoseLab.D(1f, 0f, -0.3f));
        LeftHandOnGrip();
        TuckLegs(0.8f);
    }

    // Between Swing and Dive: arms out in front, sword level, so the swing stays a vertical arc.
    public static void Strike()
    {
        Base();
        PoseLab.Rot("spine_02", "x", 6f);
        Vector3 sh = Local("upperarm_r");
        RightHand(sh + new Vector3(-0.16f, -0.12f, 0.42f), PoseLab.modelRoot.TransformDirection(Forward(0f).normalized), PoseLab.D(1f, -0.4f, -0.4f));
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
        RightHand(sh + new Vector3(-0.16f, -0.42f, 0.3f), PoseLab.modelRoot.TransformDirection(Forward(SwordPitch).normalized), PoseLab.D(1f, -0.2f, -0.6f));
        LeftHandOnGrip();
        Vector3 pv = Local("pelvis");
        PoseLab.IK("thigh_l", "calf_l", "foot_l", PoseLab.P(pv.x - 0.12f, pv.y - 0.62f, pv.z - 0.12f), PoseLab.D(0, 0, 1));
        PoseLab.IK("thigh_r", "calf_r", "foot_r", PoseLab.P(pv.x + 0.13f, pv.y - 0.55f, pv.z - 0.3f), PoseLab.D(0, 0, 1));
    }

    public static void Impact(float crouch = 1f)
    {
        Base();
        var pelvis = PoseLab.bones["pelvis"];
        pelvis.position += PoseLab.modelRoot.TransformDirection(new Vector3(0f, -0.38f * crouch, 0.04f * crouch));
        PoseLab.Rot("pelvis", "x", 14f * crouch);
        PoseLab.Rot("spine_02", "x", 16f * crouch);
        PoseLab.Rot("head", "x", -16f * crouch);
        Vector3 dirLocal = Forward(SwordPitch).normalized;
        Vector3 tip = new Vector3(0.2f, 0.03f, 1.38f);
        Vector3 hand = tip - dirLocal * PoseLab.swordLength;
        RightHand(hand, PoseLab.modelRoot.TransformDirection(dirLocal), PoseLab.D(1f, -0.4f, -0.4f));
        LeftHandOnGrip();
        PoseLab.IK("thigh_r", "calf_r", "foot_r", PoseLab.P(0.17f, footY, 0.42f), PoseLab.D(0, 0, 1));
        PoseLab.IK("thigh_l", "calf_l", "foot_l", PoseLab.P(-0.17f, footY + 0.04f, -0.55f), PoseLab.D(0, -0.5f, 1f));
    }
}
