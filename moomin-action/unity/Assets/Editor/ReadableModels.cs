using UnityEditor;

namespace MoominAction.EditorTools
{
    /// <summary>
    /// 맵 · 지역 모델은 실행 중 NavMesh 굽기(NavMeshBaker)와 MeshCollider 가 메시를 읽으므로 "읽기 가능"으로 가져옴.
    /// 메뉴(1. FBX 임포트 설정)를 다시 돌리지 않아도 적용되게 임포트 단계에서 직접 켬 — GetVersion 을 올리면 해당 모델이 자동으로 다시 임포트됨.
    /// (안 켜면 "Source mesh Smithy_Collision does not allow read access" 오류 — 빌드에서는 NavMesh 가 비게 됨)
    /// </summary>
    public class ReadableModels : AssetPostprocessor
    {
        public override uint GetVersion() => 1;
        void OnPreprocessModel()
        {
            if (!(assetPath.StartsWith("Assets/Resources/World/") || assetPath.StartsWith("Assets/City/"))) return;
            if (assetImporter is ModelImporter mi && !mi.isReadable) mi.isReadable = true;
        }
    }
}
