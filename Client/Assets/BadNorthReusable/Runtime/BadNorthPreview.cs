using UnityEngine;

namespace BadNorthReusable
{
    public sealed class BadNorthPreview : MonoBehaviour
    {
        public GameObject[] prefabs;
        GameObject instance;
        int selected;
        Vector2 scroll;
        void Start() { Show(0); }
        void Show(int index)
        {
            if (prefabs == null || prefabs.Length == 0) return;
            selected = (index + prefabs.Length) % prefabs.Length;
            if (instance) Destroy(instance);
            instance = Instantiate(prefabs[selected]);
            var renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0 && Camera.main)
            {
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                var cam = Camera.main;
                cam.transform.position = bounds.center + new Vector3(0, 1.8f, -6f);
                cam.transform.LookAt(bounds.center);
                cam.orthographicSize = Mathf.Max(.4f, bounds.size.y * .9f);
            }
        }
        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(12, 12, 280, Screen.height - 24), GUI.skin.box);
            GUILayout.Label("Bad North reusable visual assets");
            if (prefabs != null && prefabs.Length > 0)
            {
                GUILayout.Label(prefabs[selected].name);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Previous")) Show(selected - 1);
                if (GUILayout.Button("Next")) Show(selected + 1);
                GUILayout.EndHorizontal();
                var character = instance ? instance.GetComponent<BadNorthCharacter>() : null;
                if (character)
                {
                    var attack = instance.GetComponent<BadNorthAttackPreview>();
                    if (attack)
                    {
                        GUILayout.Label("Portable attack preview");
                        if (GUILayout.Button(attack.busy ? "Attacking..." : "Normal attack sequence") && !attack.busy) attack.Attack();
                        if (System.Array.IndexOf(character.actions, "Spearman_Attack") >= 0)
                        {
                            GUILayout.BeginHorizontal();
                            if (GUILayout.Button("Spear forward")) attack.SetSpearRaised(false);
                            if (GUILayout.Button("Spear raised")) attack.SetSpearRaised(true);
                            GUILayout.EndHorizontal();
                        }
                        GUILayout.Label("Extracted individual clips");
                    }
                    scroll = GUILayout.BeginScrollView(scroll);
                    foreach (string action in character.actions)
                        if (GUILayout.Button(action))
                        {
                            if (attack && (action == "Archer_Shoot_Shoot" || action == "Spearman_Attack")) attack.Attack();
                            else { if (attack) attack.Cancel(); character.Play(action); }
                        }
                    GUILayout.EndScrollView();
                }
            }
            GUILayout.EndArea();
        }
    }
}
