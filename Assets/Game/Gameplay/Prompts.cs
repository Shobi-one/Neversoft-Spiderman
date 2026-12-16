using System.Collections.Generic;

namespace Nightline.Gameplay
{
    /// <summary>Lets several gameplay objects share the single on-screen prompt; the newest one wins.</summary>
    static class Prompts
    {
        static readonly List<(object owner, string text)> Active = new List<(object, string)>();
        static string current = "";

        public static void Show(object owner, string text)
        {
            int i = Active.FindIndex(e => ReferenceEquals(e.owner, owner));
            if (i < 0) Active.Add((owner, text));
            else Active[i] = (owner, text);
            Publish();
        }

        public static void Hide(object owner)
        {
            if (Active.RemoveAll(e => ReferenceEquals(e.owner, owner)) > 0) Publish();
        }

        public static void Reset()
        {
            Active.Clear();
            current = "";
        }

        static void Publish()
        {
            string next = Active.Count > 0 ? Active[Active.Count - 1].text : "";
            if (next == current) return;
            current = next;
            GameEvents.Prompt(next);
        }
    }
}
