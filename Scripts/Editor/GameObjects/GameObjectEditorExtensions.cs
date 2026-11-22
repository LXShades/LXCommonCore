using UnityEngine;

namespace LX.Common.Core.Editor
{
    public static class GameObjectEditorExtensions
    {
        public static T GetComponentInChildrenInEditor<T>(this GameObject go, bool includeSelf = true) where T : Component
        {
            if (includeSelf)
            {
                T comp = go.GetComponent<T>();
                if (comp)
                    return comp;
            }

            foreach (Transform transform in go.transform)
            {
                T component = transform.gameObject.GetComponentInChildrenInEditor<T>();
                if (component)
                    return component;
            }
            return null;
        }
    }
}
