using UnityEngine;

namespace Nightline.Gameplay
{
    /// <summary>Third-person orbit camera with collision avoidance; also owns the cursor lock.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        PlayerController target;
        float pitch = 15f, distance = Tuning.CameraDistance;
        bool levelDone;

        public float Yaw { get; private set; }

        /// <summary>Reuses the main camera if there is one, otherwise creates it.</summary>
        public static CameraRig Attach(PlayerController player)
        {
            var camera = Camera.main;
            if (camera == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                camera = go.AddComponent<Camera>();
            }
            if (FindAnyObjectByType<AudioListener>() == null) camera.gameObject.AddComponent<AudioListener>();
            camera.nearClipPlane = 0.1f;

            var rig = camera.GetComponent<CameraRig>();
            if (rig == null) rig = camera.gameObject.AddComponent<CameraRig>();
            rig.target = player;
            rig.Yaw = player.transform.eulerAngles.y;
            rig.Place(true);
            return rig;
        }

        void OnEnable() => GameEvents.LevelCompleted += OnCompleted;

        void OnDisable()
        {
            GameEvents.LevelCompleted -= OnCompleted;
            Lock(false);
        }

        void OnCompleted() => levelDone = true;

        static void Lock(bool locked)
        {
            var wanted = locked ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState != wanted) Cursor.lockState = wanted;
            Cursor.visible = !locked;
        }

        // Cursor state is handled in Update because it must also change while time is stopped.
        void Update() => Lock(Time.timeScale > 0f && !levelDone && target != null && target.IsAlive);

        void LateUpdate()
        {
            if (target == null || Time.timeScale <= 0f) return;
            Vector2 look = GameInput.LookDelta;
            Yaw = Mathf.Repeat(Yaw + look.x, 360f);
            pitch = Mathf.Clamp(pitch - look.y, Tuning.PitchMin, Tuning.PitchMax);
            Place(false);
        }

        void Place(bool snap)
        {
            // After a fatal fall, stay above the drop and watch.
            if (!target.IsAlive && target.transform.position.y < Tuning.KillHeight)
            {
                transform.LookAt(target.transform.position);
                return;
            }
            Quaternion rotation = Quaternion.Euler(pitch, Yaw, 0f);
            Vector3 pivot = target.transform.position + Vector3.up * Tuning.CameraHeight;
            Vector3 offset = rotation * new Vector3(Tuning.CameraShoulder, 0f, -Tuning.CameraDistance);
            float length = offset.magnitude;
            float clear = WorldQuery.Sphere(pivot, Tuning.CameraRadius, offset, length, out var hit) ? hit.distance : length;
            // Pull in immediately, ease back out.
            distance = snap || clear < distance ? clear : Mathf.MoveTowards(distance, clear, 8f * Time.deltaTime);
            transform.SetPositionAndRotation(pivot + offset / length * distance, rotation);
        }
    }
}
