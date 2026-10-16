using UnityEngine;

namespace BadNorthReusable
{
    public sealed class BadNorthPreview : MonoBehaviour
    {
        public GameObject[] prefabs;
        GameObject instance;
        int selected;
        Vector2 scroll;
        public bool fixedScale;
        public float fixedOrthographicSize = 1.2f;
        void Start() { Show(0); }
        void Show(int index)
        {
            if (prefabs == null || prefabs.Length == 0) return;
            selected = (index + prefabs.Length) % prefabs.Length;
            if (instance) Destroy(instance);
            instance = Instantiate(prefabs[selected]);
            Frame();
        }
        void Frame()
        {
            if (!instance) return;
            if (fixedScale && Camera.main)
            {
                Camera.main.orthographic = true;
                Camera.main.orthographicSize = Mathf.Max(.1f, fixedOrthographicSize);
                Camera.main.transform.SetPositionAndRotation(new Vector3(0, .5f, -6), Quaternion.identity);
                return;
            }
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
            bool nextFixed = GUILayout.Toggle(fixedScale, "固定倍率与世界标尺");
            if (nextFixed != fixedScale) { fixedScale = nextFixed; Frame(); }
            if (fixedScale)
            {
                GUILayout.Label("所有角色保持同一相机倍率");
                float nextSize = GUILayout.HorizontalSlider(fixedOrthographicSize, .4f, 2.5f);
                if (Mathf.Abs(nextSize - fixedOrthographicSize) > .0001f) { fixedOrthographicSize = nextSize; Frame(); }
            }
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
            if (fixedScale && Camera.main)
            {
                for (int i=0;i<=20;i++)
                {
                    float height=i*.1f;
                    Vector3 point=Camera.main.WorldToScreenPoint(new Vector3(0,height,0));
                    float y=Screen.height-point.y;
                    if (y<10 || y>Screen.height-20) continue;
                    GUI.Box(new Rect(Screen.width-100,y,i%5==0?24:12,1),GUIContent.none);
                    if(i%5==0)GUI.Label(new Rect(Screen.width-72,y-9,70,20),height.ToString("0.0")+" u");
                }
            }
        }
    }
}
