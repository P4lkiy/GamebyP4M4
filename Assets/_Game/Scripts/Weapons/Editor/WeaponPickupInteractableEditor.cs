using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(WeaponPickupInteractable))]
public class WeaponPickupInteractableEditor : Editor
{
    private const string PendingPoseKeyPrefix = "WeaponPickupInteractableEditor.PendingPose.";

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawDefaultInspector();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Pose Tools", EditorStyles.boldLabel);

        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Use these while the weapon is already placed in the hand/socket the way you want.");

            if (Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Capture works in Play Mode too. The pose will be restored after you stop Play Mode.", MessageType.Info);
            }

            if (GUILayout.Button("Capture Current Transform As Equipped Pose"))
            {
                CaptureCurrentTransform();
            }

            if (GUILayout.Button("Apply Equipped Pose To Current Transform"))
            {
                ApplyEquippedPose();
            }
        }

        serializedObject.ApplyModifiedProperties();
    }

    private void CaptureCurrentTransform()
    {
        WeaponPickupInteractable weapon = (WeaponPickupInteractable)target;
        Transform weaponTransform = weapon.transform;

        WeaponPoseSnapshot snapshot = new WeaponPoseSnapshot
        {
            equippedLocalPosition = weaponTransform.localPosition,
            equippedLocalEulerAngles = weaponTransform.localEulerAngles,
            preserveInitialScale = false,
            equippedLocalScale = weaponTransform.localScale
        };

        if (Application.isPlaying)
        {
            PlayModePosePersistence.StorePendingPose(weapon, snapshot);
        }

        Undo.RecordObject(weapon, "Capture Equipped Pose");

        ApplySnapshotToSerializedProperties(snapshot);

        serializedObject.ApplyModifiedProperties();
        EditorUtility.SetDirty(weapon);
        PrefabUtility.RecordPrefabInstancePropertyModifications(weapon);
    }

    private void ApplyEquippedPose()
    {
        WeaponPickupInteractable weapon = (WeaponPickupInteractable)target;
        Transform weaponTransform = weapon.transform;

        Undo.RecordObject(weaponTransform, "Apply Equipped Pose");

        weaponTransform.localPosition = GetVector3("equippedLocalPosition");
        weaponTransform.localRotation = Quaternion.Euler(GetVector3("equippedLocalEulerAngles"));

        if (!GetBool("preserveInitialScale"))
        {
            weaponTransform.localScale = GetVector3("equippedLocalScale");
        }

        EditorUtility.SetDirty(weaponTransform);
    }

    private void SetVector3(string propertyName, Vector3 value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        property.vector3Value = value;
    }

    private Vector3 GetVector3(string propertyName)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        return property.vector3Value;
    }

    private void SetBool(string propertyName, bool value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        property.boolValue = value;
    }

    private bool GetBool(string propertyName)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        return property.boolValue;
    }

    private void ApplySnapshotToSerializedProperties(WeaponPoseSnapshot snapshot)
    {
        SetVector3("equippedLocalPosition", snapshot.equippedLocalPosition);
        SetVector3("equippedLocalEulerAngles", snapshot.equippedLocalEulerAngles);
        SetBool("preserveInitialScale", snapshot.preserveInitialScale);
        SetVector3("equippedLocalScale", snapshot.equippedLocalScale);
    }

    [System.Serializable]
    private struct WeaponPoseSnapshot
    {
        public Vector3 equippedLocalPosition;
        public Vector3 equippedLocalEulerAngles;
        public bool preserveInitialScale;
        public Vector3 equippedLocalScale;
    }

    [InitializeOnLoad]
    private static class PlayModePosePersistence
    {
        static PlayModePosePersistence()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        public static void StorePendingPose(WeaponPickupInteractable weapon, WeaponPoseSnapshot snapshot)
        {
            if (weapon == null)
            {
                return;
            }

            string objectId = GlobalObjectId.GetGlobalObjectIdSlow(weapon).ToString();
            string json = JsonUtility.ToJson(snapshot);
            SessionState.SetString(PendingPoseKeyPrefix + objectId, json);
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode)
            {
                return;
            }

            WeaponPickupInteractable[] weapons = Object.FindObjectsByType<WeaponPickupInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            for (int i = 0; i < weapons.Length; i++)
            {
                WeaponPickupInteractable weapon = weapons[i];
                string objectId = GlobalObjectId.GetGlobalObjectIdSlow(weapon).ToString();
                string key = PendingPoseKeyPrefix + objectId;
                string json = SessionState.GetString(key, string.Empty);

                if (string.IsNullOrEmpty(json))
                {
                    continue;
                }

                WeaponPoseSnapshot snapshot = JsonUtility.FromJson<WeaponPoseSnapshot>(json);
                SerializedObject serializedWeapon = new SerializedObject(weapon);
                serializedWeapon.FindProperty("equippedLocalPosition").vector3Value = snapshot.equippedLocalPosition;
                serializedWeapon.FindProperty("equippedLocalEulerAngles").vector3Value = snapshot.equippedLocalEulerAngles;
                serializedWeapon.FindProperty("preserveInitialScale").boolValue = snapshot.preserveInitialScale;
                serializedWeapon.FindProperty("equippedLocalScale").vector3Value = snapshot.equippedLocalScale;
                serializedWeapon.ApplyModifiedPropertiesWithoutUndo();

                EditorUtility.SetDirty(weapon);
                PrefabUtility.RecordPrefabInstancePropertyModifications(weapon);
                SessionState.EraseString(key);
            }

            AssetDatabase.SaveAssets();
        }
    }
}
