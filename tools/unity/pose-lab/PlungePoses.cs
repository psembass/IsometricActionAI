using UnityEngine;

// The three key poses of the plunge (helm breaker): Raise (airborne, sword overhead in both
// hands), Dive (pitched forward, sword leading down, legs trailing), Impact (crouch, sword
// driven into the ground in front). Each starts from Idle_Sword frame 0.
public static class PlungePoses
{
    static float footY, pelvisY;

    public static void Base()
    {
        PoseLab.Sample(PoseLab.Clip("Idle_Sword"), 0f);
        var root = PoseLab.modelRoot;
        footY = root.InverseTransformPoint(PoseLab.bones["foot_l"].position).y;
        pelvisY = root.InverseTransformPoint(PoseLab.bones["pelvis"].position).y;
    }

    static Vector3 Local(string bone) => PoseLab.modelRoot.InverseTransformPoint(PoseLab.bones[bone].position);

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

    public static void Raise(float s = 1f)
    {
        Base();
        PoseLab.Rot("spine_01", "x", -6f * s);
        PoseLab.Rot("spine_02", "x", -10f * s);
        PoseLab.Rot("spine_03", "x", -8f * s);
        PoseLab.Rot("head", "x", 10f * s);
        Vector3 sh = Local("upperarm_r");
        RightHand(sh + new Vector3(-0.12f, 0.5f, -0.02f), PoseLab.D(0.05f, 0.7f, -1f), PoseLab.D(1f, 0.2f, -0.2f));
        LeftHandOnGrip();
        float py = pelvisY;
        PoseLab.IK("thigh_l", "calf_l", "foot_l", PoseLab.P(-0.12f, py - 0.5f, 0.22f), PoseLab.D(0, 0, 1));
        PoseLab.IK("thigh_r", "calf_r", "foot_r", PoseLab.P(0.12f, py - 0.66f, -0.18f), PoseLab.D(0, 0.2f, 1));
    }

    public static void Dive()
    {
        Base();
        PoseLab.Rot("pelvis", "x", 22f);
        PoseLab.Rot("spine_02", "x", 8f);
        PoseLab.Rot("head", "x", -25f);
        Vector3 sh = Local("upperarm_r");
        RightHand(sh + new Vector3(-0.1f, -0.38f, 0.42f), PoseLab.D(0.05f, -0.6f, 1f), PoseLab.D(1f, 0.3f, -0.3f));
        LeftHandOnGrip();
        Vector3 pv = Local("pelvis");
        PoseLab.IK("thigh_l", "calf_l", "foot_l", PoseLab.P(pv.x - 0.12f, pv.y - 0.45f, pv.z - 0.6f), PoseLab.D(0, -1f, 0.4f));
        PoseLab.IK("thigh_r", "calf_r", "foot_r", PoseLab.P(pv.x + 0.13f, pv.y - 0.25f, pv.z - 0.8f), PoseLab.D(0, -1f, 0.2f));
    }

    public static void Impact(float crouch = 1f)
    {
        Base();
        var pelvis = PoseLab.bones["pelvis"];
        pelvis.position += PoseLab.modelRoot.TransformDirection(new Vector3(0f, -0.36f * crouch, 0.05f * crouch));
        PoseLab.Rot("pelvis", "x", 18f * crouch);
        PoseLab.Rot("spine_02", "x", 14f * crouch);
        PoseLab.Rot("head", "x", -12f * crouch);
        Vector3 swordDir = PoseLab.D(0.05f, -1f, 0.5f);
        Vector3 tip = new Vector3(0.12f, 0.02f, 0.95f);
        Vector3 hand = tip - PoseLab.modelRoot.InverseTransformDirection(swordDir) * PoseLab.swordLength;
        RightHand(hand, swordDir, PoseLab.D(1f, -0.2f, -0.5f));
        LeftHandOnGrip();
        PoseLab.IK("thigh_r", "calf_r", "foot_r", PoseLab.P(0.16f, footY, 0.38f), PoseLab.D(0, 0, 1));
        PoseLab.IK("thigh_l", "calf_l", "foot_l", PoseLab.P(-0.16f, footY + 0.05f, -0.42f), PoseLab.D(0, -0.6f, 1f));
    }
}
