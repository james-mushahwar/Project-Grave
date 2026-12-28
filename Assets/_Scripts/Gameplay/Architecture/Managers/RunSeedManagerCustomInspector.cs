#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace _Scripts.Gameplay.Architecture.Managers
{
    [CustomEditor(typeof(RunSeedManager))]
    public class RunSeedManagerCustomInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                if (GUILayout.Button("Generate Seed"))
                {
                    serializedObject.Update();
                    SerializedProperty master = serializedObject.FindProperty("_master");
                    if (master == null)
                    {
                        Debug.LogError("Cannot generate a seed: the master seed field was not found.", target);
                        return;
                    }

                    master.intValue = RunSeedManager.GenerateRandomSeed();
                    serializedObject.ApplyModifiedProperties();
                }
            }
        }
    }
}
#endif
