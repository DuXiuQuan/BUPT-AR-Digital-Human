using System.Collections.Generic;
using UnityEngine;

public class AvatarController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;

    [Header("Animator Parameters")]
    [SerializeField] private string waveTriggerName = "Wave";
    [SerializeField] private string talkingBoolName = "IsTalking";

    private int waveTriggerHash;
    private int talkingBoolHash;
    private bool hasWaveTrigger;
    private bool hasTalkingBool;
    private bool parametersCached;

    private readonly HashSet<string> warningKeys = new HashSet<string>();

    private void Awake()
    {
        ResolveAnimator();
        CacheAnimatorParameters();
    }

    private void OnValidate()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>(true);
        }
    }

    public void PlayWave()
    {
        if (!EnsureReady())
        {
            return;
        }

        if (!hasWaveTrigger)
        {
            WarnMissingParameter(waveTriggerName, AnimatorControllerParameterType.Trigger);
            return;
        }

        animator.ResetTrigger(waveTriggerHash);
        animator.SetTrigger(waveTriggerHash);
        Debug.Log("AvatarController: PlayWave triggered.");
    }

    public void StartTalking()
    {
        if (!EnsureReady())
        {
            return;
        }

        if (!hasTalkingBool)
        {
            WarnMissingParameter(talkingBoolName, AnimatorControllerParameterType.Bool);
            return;
        }

        animator.SetBool(talkingBoolHash, true);
        Debug.Log("AvatarController: StartTalking, IsTalking = true.");
    }

    public void StopTalking()
    {
        if (!EnsureReady())
        {
            return;
        }

        if (!hasTalkingBool)
        {
            WarnMissingParameter(talkingBoolName, AnimatorControllerParameterType.Bool);
            return;
        }

        animator.SetBool(talkingBoolHash, false);
        Debug.Log("AvatarController: StopTalking, IsTalking = false.");
    }

    public void ResetToIdle()
    {
        if (!EnsureReady())
        {
            return;
        }

        if (hasTalkingBool)
        {
            animator.SetBool(talkingBoolHash, false);
        }
        else
        {
            WarnMissingParameter(talkingBoolName, AnimatorControllerParameterType.Bool);
        }

        if (hasWaveTrigger)
        {
            animator.ResetTrigger(waveTriggerHash);
        }
        else
        {
            WarnMissingParameter(waveTriggerName, AnimatorControllerParameterType.Trigger);
        }

        Debug.Log("AvatarController: ResetToIdle requested.");
    }

    private bool EnsureReady()
    {
        ResolveAnimator();

        if (animator == null)
        {
            WarnOnce("missing_animator", "AvatarController: Animator is missing. Please bind an Animator in Inspector or add one under AvatarPrefab.");
            return false;
        }

        if (animator.runtimeAnimatorController == null)
        {
            WarnOnce("missing_controller", "AvatarController: Animator has no RuntimeAnimatorController.");
            return false;
        }

        CacheAnimatorParameters();
        return true;
    }

    private void ResolveAnimator()
    {
        if (animator != null)
        {
            return;
        }

        animator = GetComponentInChildren<Animator>(true);

        if (animator != null)
        {
            Debug.Log($"AvatarController: Animator auto-found on {animator.gameObject.name}.");
        }
    }

    private void CacheAnimatorParameters()
    {
        if (parametersCached || animator == null || animator.runtimeAnimatorController == null)
        {
            return;
        }

        waveTriggerHash = Animator.StringToHash(waveTriggerName);
        talkingBoolHash = Animator.StringToHash(talkingBoolName);

        hasWaveTrigger = HasParameter(waveTriggerName, AnimatorControllerParameterType.Trigger);
        hasTalkingBool = HasParameter(talkingBoolName, AnimatorControllerParameterType.Bool);
        parametersCached = true;

        Debug.Log($"AvatarController: Parameters cached. Wave={hasWaveTrigger}, IsTalking={hasTalkingBool}.");
    }

    private bool HasParameter(string parameterName, AnimatorControllerParameterType expectedType)
    {
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == parameterName && parameter.type == expectedType)
            {
                return true;
            }
        }

        return false;
    }

    private void WarnMissingParameter(string parameterName, AnimatorControllerParameterType expectedType)
    {
        WarnOnce(
            $"missing_parameter_{parameterName}_{expectedType}",
            $"AvatarController: Animator parameter missing or wrong type. Name={parameterName}, ExpectedType={expectedType}.");
    }

    private void WarnOnce(string key, string message)
    {
        if (warningKeys.Add(key))
        {
            Debug.LogWarning(message);
        }
    }
}
