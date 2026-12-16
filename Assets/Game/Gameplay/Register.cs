using UnityEngine;

namespace Nightline.Gameplay
{
    static class Register
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            Prompts.Reset();
            Factory.Player = (p, r) => Spawn<PlayerController>("Player", p, r);
            Factory.Thug = (p, r) => Spawn<Thug>("Thug", p, r);
            Factory.Captive = (p, r) => Spawn<Captive>("Captive", p, r);
        }

        static GameObject Spawn<T>(string name, Vector3 position, Quaternion rotation) where T : Actor
        {
            var go = new GameObject(name);
            // Place before adding components: a CharacterController ignores later transform writes until synced.
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
            go.AddComponent<T>();
            return go;
        }
    }
}
