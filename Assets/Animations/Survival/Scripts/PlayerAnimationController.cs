using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public sealed class PlayerAnimationController : MonoBehaviour
{
    private const string ToolLayer = "Tool Actions";
    private const string PickupLayer = "Pickup Actions";
    private const float BlendRate = 12f;
    private const float RecoveryEnd = .94f;

    private static readonly int AxeChop = Animator.StringToHash(ToolLayer + ".Axe Chop");
    private static readonly int PickaxeSwing = Animator.StringToHash(ToolLayer + ".Pickaxe Swing");
    private static readonly int ShovelDig = Animator.StringToHash(ToolLayer + ".Shovel Dig");
    private static readonly int HoeWork = Animator.StringToHash(ToolLayer + ".Hoe Work");
    private static readonly int GroundPickup = Animator.StringToHash(PickupLayer + ".Ground Pickup");
    private static readonly int StandingPickup = Animator.StringToHash(PickupLayer + ".Standing Pickup");

    private Animator animator;
    private PlayerMovement movement;
    private PlayerToolController tools;
    private Transform rightHandSocket;
    private Quaternion handRestRotation;
    private Transform miningTool;
    private Quaternion miningToolRestRotation;
    private static readonly Quaternion MiningGrip =
        Quaternion.LookRotation(new Vector3(.6f, -.8f, 0f), Vector3.forward);
    private int toolLayer;
    private int pickupLayer;
    private int activeLayer = -1;
    private int stateHash;
    private int queuedPickup;
    private float impactPhase;
    private float stateDeadline;
    private bool ending;
    private Action impact;

    public bool IsActionPlaying => activeLayer >= 0;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        movement = GetComponent<PlayerMovement>();
        tools = GetComponent<PlayerToolController>();
        rightHandSocket = tools != null ? tools.RightHandSocket : null;
        if (rightHandSocket != null)
            handRestRotation = rightHandSocket.localRotation;
        toolLayer = animator.GetLayerIndex(ToolLayer);
        pickupLayer = animator.GetLayerIndex(PickupLayer);
    }

    public bool TryPlayToolUse(ToolType tool, Action onImpact)
    {
        int state;
        float contact;
        switch (tool)
        {
            case ToolType.Axe: state = AxeChop; contact = .66f; break;
            case ToolType.Pickaxe: state = PickaxeSwing; contact = .68f; break;
            case ToolType.Shovel: state = ShovelDig; contact = .5f; break;
            case ToolType.Hoe: state = HoeWork; contact = .5f; break;
            default: return false;
        }

        if (!HasState(toolLayer, state))
            return false;
        if (activeLayer >= 0)
            return true;

        StartAction(toolLayer, state, contact, onImpact);
        return true;
    }

    public void PlayPickup(bool standing)
    {
        int state = standing && HasState(pickupLayer, StandingPickup) ? StandingPickup : GroundPickup;
        if (!HasState(pickupLayer, state))
            return;
        if (activeLayer >= 0)
        {
            queuedPickup = state;
            return;
        }

        StartAction(pickupLayer, state, 0f, null);
    }

    private bool HasState(int layer, int state)
    {
        return isActiveAndEnabled && animator != null && animator.isActiveAndEnabled &&
            animator.runtimeAnimatorController != null && layer >= 0 && animator.HasState(layer, state);
    }

    private void StartAction(int layer, int state, float contact, Action onImpact)
    {
        activeLayer = layer;
        stateHash = state;
        impactPhase = contact;
        impact = onImpact;
        ending = false;
        stateDeadline = Time.time + 1f;
        if (state == PickaxeSwing)
        {
            miningTool = tools != null ? tools.CurrentToolTransform : null;
            if (miningTool != null)
                miningToolRestRotation = miningTool.localRotation;
        }
        movement?.StopForAction();
        animator.Play(state, layer, 0f);
    }

    private void LateUpdate()
    {
        if (activeLayer < 0)
            return;
        if (!HasState(activeLayer, stateHash))
        {
            ClearAction();
            return;
        }

        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(activeLayer);
        if (!ending && state.fullPathHash == stateHash)
        {
            if (impact != null && state.normalizedTime >= impactPhase)
            {
                Action applyImpact = impact;
                impact = null;
                applyImpact();
            }

            ending = state.normalizedTime >= RecoveryEnd;
        }
        else if (!ending && Time.time >= stateDeadline)
        {
            ending = true;
        }

        float weight = Mathf.MoveTowards(animator.GetLayerWeight(activeLayer), ending ? 0f : 1f,
            Time.deltaTime * BlendRate);
        animator.SetLayerWeight(activeLayer, weight);
        UpdateToolGrip(weight);
        if (!ending || weight > 0f)
            return;

        int nextPickup = queuedPickup;
        ClearAction();
        if (nextPickup != 0 && HasState(pickupLayer, nextPickup))
            StartAction(pickupLayer, nextPickup, 0f, null);
    }

    private void OnDisable() => ClearAction();

    private void UpdateToolGrip(float weight)
    {
        if (activeLayer != toolLayer || rightHandSocket == null)
            return;

        bool mining = stateHash == PickaxeSwing && tools.CurrentTool == ToolType.Pickaxe;
        bool chopping = stateHash == AxeChop && tools.CurrentTool == ToolType.Axe;
        if (stateHash == PickaxeSwing)
        {
            // A fixed grip in hand space follows the corrected wrist without world-axis roll.
            if (mining && miningTool != null && miningTool.parent == rightHandSocket &&
                tools.CurrentToolTransform == miningTool)
                miningTool.localRotation = Quaternion.Slerp(miningToolRestRotation, MiningGrip, weight);
            return;
        }
        if (!mining && !chopping)
        {
            rightHandSocket.localRotation = handRestRotation;
            return;
        }

        Quaternion rest = rightHandSocket.parent.rotation * handRestRotation;
        Quaternion tilt = chopping ? Quaternion.Euler(-18f, 0f, 0f) : Quaternion.identity;
        Vector3 shaft = (rest * tilt) * Vector3.forward;
        // The model's +Z is the shaft and +X is the main cutting edge.
        Vector3 blade = mining ? Vector3.Cross(shaft, transform.right) : Vector3.Cross(transform.right, shaft);
        if (blade.sqrMagnitude < .01f)
        {
            rightHandSocket.rotation = rest;
            return;
        }

        Quaternion grip = Quaternion.LookRotation(shaft, Vector3.Cross(shaft, blade));
        rightHandSocket.rotation = Quaternion.Slerp(rest, grip, weight);
    }

    private void OnAnimatorIK(int layerIndex)
    {
        if (layerIndex != toolLayer)
            return;

        bool supporting = activeLayer == toolLayer && stateHash == PickaxeSwing &&
            tools != null && tools.CurrentTool == ToolType.Pickaxe &&
            miningTool != null && miningTool.parent == rightHandSocket && tools.CurrentToolTransform == miningTool;
        float weight = supporting ? animator.GetLayerWeight(toolLayer) : 0f;
        animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, weight);
        if (weight <= 0f)
            return;

        Quaternion grip = Quaternion.Slerp(miningToolRestRotation, MiningGrip, weight);
        Vector3 localSupport = grip * Vector3.Scale(new Vector3(-.04f, 0f, .85f), miningTool.localScale);
        animator.SetIKPosition(AvatarIKGoal.LeftHand, rightHandSocket.TransformPoint(miningTool.localPosition + localSupport));
    }

    private void ClearAction()
    {
        if (animator != null && activeLayer >= 0 && activeLayer < animator.layerCount)
            animator.SetLayerWeight(activeLayer, 0f);
        if (activeLayer == toolLayer && stateHash != PickaxeSwing && rightHandSocket != null)
            rightHandSocket.localRotation = handRestRotation;
        if (miningTool != null && rightHandSocket != null && miningTool.parent == rightHandSocket)
            miningTool.localRotation = miningToolRestRotation;
        miningTool = null;
        activeLayer = -1;
        stateHash = 0;
        queuedPickup = 0;
        impact = null;
    }
}
