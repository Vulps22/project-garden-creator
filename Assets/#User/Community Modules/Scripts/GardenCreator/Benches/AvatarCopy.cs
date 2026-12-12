using System.Collections.Generic;
using SomniumSpace.Bridge.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Vulps.GardenCreator.Benches
{
    /// <summary>A second draw of one player's avatar: new renderers on the avatar's own mesh and bones, so Somnium's pose drives it, moved and scaled by the AvatarCopy shader's placement matrix. Nothing runs per frame.</summary>
    public sealed class AvatarCopy
    {
        private const string AvatarPrefix = "Avatar for Player [";
        private const string CopySuffix = " (bench copy)";

        private static readonly int PlacementId = Shader.PropertyToID("_Placement");
        private static readonly int HipUpId = Shader.PropertyToID("_HipUp");
        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private static readonly int FadeTopId = Shader.PropertyToID("_FadeTop");
        private static readonly int FadeBottomId = Shader.PropertyToID("_FadeBottom");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int CutoffId = Shader.PropertyToID("_Cutoff");
        private static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 5000f);
        private static readonly Dictionary<Material, Material> Materials = new Dictionary<Material, Material>();
        private static readonly Dictionary<Animator, (AnimatorCullingMode Mode, int Users)> Animators = new Dictionary<Animator, (AnimatorCullingMode, int)>();
        private static readonly List<GameObject> Roots = new List<GameObject>();
        private static readonly List<Material> Stale = new List<Material>();

        private readonly List<GameObject> _objects = new List<GameObject>();
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private Animator _animator;

        private AvatarCopy() { }

        /// <summary>Copies a player's avatar as it is now, placed by a world-to-world matrix; with fade, the legs fade out below the hips. Null while the avatar is not in the scene.</summary>
        public static AvatarCopy Make(ISomniumPlayer player, Material template, Matrix4x4 placement, bool fade, float fadeTop, float fadeBottom)
        {
            GameObject avatar = FindAvatar(player.Properties.NickName);
            if (avatar == null) return null;
            DropStaleMaterials();
            AvatarCopy copy = new AvatarCopy();
            Animator animator = avatar.GetComponentInChildren<Animator>(true);
            bool human = animator != null && animator.isHuman;
            Transform hips = human ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            Transform spine = human ? animator.GetBoneTransform(HumanBodyBones.Spine) : null;
            Vector3 hipUp = hips != null && spine != null ? hips.InverseTransformDirection(spine.position - hips.position).normalized : Vector3.zero;
            bool fades = fade && hipUp != Vector3.zero;
            foreach (Renderer source in Sources(avatar))
            {
                if (source is SkinnedMeshRenderer skinned) copy.CopySkinned(skinned, hips, template, fades, hipUp, fadeTop, fadeBottom);
                else if (source is MeshRenderer rigid && !(fades && Below(rigid, hips, hipUp, fadeBottom))) copy.CopyRigid(rigid, template);
            }
            copy.Hold(animator);
            copy.Place(placement);
            Logger.Info($"Make() '{avatar.name}' — {copy._renderers.Count} renderers, fade {fades}");
            return copy;
        }

        /// <summary>Moves the copy by a new world-to-world matrix, as when the island moves.</summary>
        public void Place(Matrix4x4 placement)
        {
            foreach (Renderer renderer in _renderers)
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(_block);
                _block.SetMatrix(PlacementId, placement);
                renderer.SetPropertyBlock(_block);
            }
        }

        public void Destroy()
        {
            foreach (GameObject made in _objects) if (made != null) Object.Destroy(made);
            _objects.Clear();
            _renderers.Clear();
            Release();
        }

        private void CopySkinned(SkinnedMeshRenderer source, Transform hips, Material template, bool fades, Vector3 hipUp, float fadeTop, float fadeBottom)
        {
            if (source.sharedMesh == null) return;
            Transform anchor = hips != null ? hips : source.rootBone != null ? source.rootBone : source.transform;
            SkinnedMeshRenderer copy = Create<SkinnedMeshRenderer>(source, anchor);
            copy.sharedMesh = source.sharedMesh;
            copy.bones = source.bones;
            copy.rootBone = anchor;
            copy.quality = source.quality;
            copy.updateWhenOffscreen = false;
            copy.localBounds = Everywhere;
            Finish(source, copy, template);
            _block.Clear();
            _block.SetVector(HipUpId, hipUp);
            _block.SetFloat(FadeId, fades ? 1f : 0f);
            _block.SetFloat(FadeTopId, fadeTop);
            _block.SetFloat(FadeBottomId, fadeBottom);
            copy.SetPropertyBlock(_block);
        }

        private void CopyRigid(MeshRenderer source, Material template)
        {
            MeshFilter filter = source.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return;
            MeshRenderer copy = Create<MeshRenderer>(source, source.transform);
            copy.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            copy.localBounds = Everywhere;
            Finish(source, copy, template);
        }

        private T Create<T>(Renderer source, Transform parent) where T : Renderer
        {
            GameObject made = new GameObject(source.name + CopySuffix);
            made.transform.SetParent(parent, false);
            _objects.Add(made);
            return made.AddComponent<T>();
        }

        private void Finish(Renderer source, Renderer copy, Material template)
        {
            Material[] materials = source.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = Convert(materials[i], template);
            copy.sharedMaterials = materials;
            copy.shadowCastingMode = ShadowCastingMode.Off;
            copy.receiveShadows = false;
            copy.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            _renderers.Add(copy);
        }

        private void Hold(Animator animator)
        {
            if (animator == null) return;
            _animator = animator;
            Animators[animator] = Animators.TryGetValue(animator, out var held) ? (held.Mode, held.Users + 1) : (animator.cullingMode, 1);
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        private void Release()
        {
            if (_animator == null || !Animators.TryGetValue(_animator, out var held)) return;
            if (held.Users > 1) Animators[_animator] = (held.Mode, held.Users - 1);
            else
            {
                Animators.Remove(_animator);
                _animator.cullingMode = held.Mode;
            }
            _animator = null;
        }

        private static bool Below(Renderer rigid, Transform hips, Vector3 hipUp, float fadeBottom) =>
            Vector3.Dot(rigid.bounds.center - hips.position, hips.TransformDirection(hipUp)) < fadeBottom;

        private static List<Renderer> Sources(GameObject avatar)
        {
            HashSet<Renderer> lower = new HashSet<Renderer>();
            foreach (LODGroup group in avatar.GetComponentsInChildren<LODGroup>(true))
            {
                LOD[] lods = group.GetLODs();
                for (int i = 1; i < lods.Length; i++) lower.UnionWith(lods[i].renderers);
            }
            List<Renderer> sources = new List<Renderer>();
            foreach (Renderer renderer in avatar.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || lower.Contains(renderer) || renderer.name.EndsWith(CopySuffix)) continue;
                if (renderer is SkinnedMeshRenderer || renderer is MeshRenderer) sources.Add(renderer);
            }
            return sources;
        }

        private static Material Convert(Material source, Material template)
        {
            if (source == null) return template;
            if (Materials.TryGetValue(source, out Material made)) return made;
            made = new Material(template) { name = source.name + CopySuffix };
            string map = source.HasTexture("_BaseMap") ? "_BaseMap" : source.HasTexture("_MainTex") ? "_MainTex" : null;
            if (map != null)
            {
                made.SetTexture(BaseMapId, source.GetTexture(map));
                made.SetTextureScale(BaseMapId, source.GetTextureScale(map));
                made.SetTextureOffset(BaseMapId, source.GetTextureOffset(map));
            }
            string tint = source.HasColor("_BaseColor") ? "_BaseColor" : source.HasColor("_Color") ? "_Color" : null;
            if (tint != null) made.SetColor(BaseColorId, source.GetColor(tint));
            bool cut = source.IsKeywordEnabled("_ALPHATEST_ON") || source.renderQueue >= (int)RenderQueue.AlphaTest;
            made.SetFloat(CutoffId, cut ? (source.HasFloat("_Cutoff") ? source.GetFloat("_Cutoff") : 0.5f) : -1f);
            Materials[source] = made;
            return made;
        }

        private static void DropStaleMaterials()
        {
            Stale.Clear();
            foreach (Material source in Materials.Keys) if (source == null) Stale.Add(source);
            foreach (Material source in Stale)
            {
                Object.Destroy(Materials[source]);
                Materials.Remove(source);
            }
        }

        private static GameObject FindAvatar(string nickName)
        {
            string start = AvatarPrefix + nickName + "] [";
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                scene.GetRootGameObjects(Roots);
                foreach (GameObject root in Roots) if (root != null && root.name.StartsWith(start, System.StringComparison.Ordinal)) return root;
            }
            return null;
        }
    }
}
