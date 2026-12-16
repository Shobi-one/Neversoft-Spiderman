using UnityEngine;

namespace Nightline.Gameplay
{
    /// <summary>A tied radio engineer. Deactivating the GameObject is what the level counts as a rescue.</summary>
    public sealed class Captive : Actor
    {
        float leaveAt = -1f;
        bool prompting;

        void Awake()
        {
            var body = gameObject.AddComponent<CapsuleCollider>();
            body.center = Vector3.up * 0.7f;
            body.height = 1.4f;
            body.radius = 0.35f;
            BuildRig(CharacterKind.Captive);
        }

        void Start() => Rig.SetState(AnimState.Tied);

        void Update()
        {
            if (Time.timeScale <= 0f) return;
            var player = PlayerController.Current;

            if (leaveAt >= 0f)
            {
                // Short reaction: stand up, turn to the rescuer, hop.
                float left = leaveAt - Time.time;
                Rig.SetState(left > Tuning.FreedReaction * 0.5f ? AnimState.Idle : AnimState.Jump);
                if (player != null) Face(player.transform.position - transform.position, 360f);
                if (left <= 0f) gameObject.SetActive(false);
                return;
            }

            bool near = false;
            if (player != null && player.IsAlive)
            {
                Vector3 to = player.transform.position - transform.position;
                near = Mathf.Abs(to.y) < 1.5f && new Vector2(to.x, to.z).magnitude <= Tuning.InteractRange
                    && WorldQuery.LineOfSight(Chest, player.Chest);
            }

            if (near && GameInput.InteractPressed)
            {
                SetPrompt(false);
                leaveAt = Time.time + Tuning.FreedReaction;
                Rig.SetState(AnimState.Idle);
            }
            else SetPrompt(near);
        }

        void SetPrompt(bool show)
        {
            if (show == prompting) return;
            prompting = show;
            if (show) Prompts.Show(this, "Press E / Y to free the engineer");
            else Prompts.Hide(this);
        }

        void OnDisable() => SetPrompt(false);
    }
}
