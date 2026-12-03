using UnityEditor;
using UnityEngine;
using WordQuest.Meadow;

namespace WordQuest.Editor
{
    public static class ArticlePrefabs
    {
        private const string Folder = "Assets/_Game/Prefabs";
        public const string TargetPath = Folder + "/ArticleWordTarget.prefab";
        public const string APath = Folder + "/ArticleProjectileA.prefab";
        public const string AnPath = Folder + "/ArticleProjectileAn.prefab";

        public static void Create()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/_Game", "Prefabs");

            EnsurePrefab(TargetPath, null);
            EnsurePrefab(APath, Article.A);
            EnsurePrefab(AnPath, Article.An);
        }

        private static void EnsurePrefab(string path, Article? article)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
            var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            try
            {
                if (article.HasValue)
                    root.AddComponent<ArticleProjectile>().Payload = article.Value;
                else
                    root.AddComponent<ArticleWordTarget>();

                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                if (!saved) throw new System.InvalidOperationException("Could not create " + path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
